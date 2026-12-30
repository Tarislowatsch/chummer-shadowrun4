using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Changes the quantity of Gear and moves equipment between the character and their Vehicles.
	/// </summary>
	public sealed class EquipmentMover
	{
		private readonly Character _objCharacter;
		private readonly ImprovementManager _objImprovementManager;
		private readonly EquipmentRemover _objRemover;
		private readonly CommonFunctions _objFunctions;

		public EquipmentMover(Character objCharacter, ImprovementManager objImprovementManager, EquipmentRemover objRemover)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = objImprovementManager;
			_objRemover = objRemover;
			_objFunctions = new CommonFunctions(objCharacter);
		}

		/// <summary>
		/// Use up one piece of Gear the character carries.
		/// </summary>
		/// <returns>What went with the last piece, null if some are left.</returns>
		public EquipmentRemoval Reduce(Gear objGear)
		{
			return TakeCarried(objGear, 1);
		}

		/// <summary>
		/// Use up one piece of Gear in a Vehicle.
		/// </summary>
		/// <returns>What went with the last piece, null if some are left.</returns>
		public EquipmentRemoval ReduceInVehicle(Gear objGear)
		{
			return TakeStowed(objGear, 1);
		}

		/// <summary>
		/// Put some pieces of a stack the character carries into a stack of their own.
		/// </summary>
		/// <returns>The new stack.</returns>
		public Gear Split(Gear objGear, int intQuantity)
		{
			Gear objNew = CopyOf(objGear, intQuantity);
			objGear.Quantity -= intQuantity;
			_objCharacter.Gear.Add(objNew);
			return objNew;
		}

		/// <summary>
		/// The other stacks the character carries that this one can be merged into.
		/// </summary>
		public IReadOnlyList<Gear> StacksFor(Gear objGear)
		{
			return _objCharacter.Gear.Where(objStack => objStack != objGear && objStack.IsSameStack(objGear)).ToList();
		}

		/// <summary>
		/// Move some pieces of a stack into another one of the same kind.
		/// </summary>
		/// <returns>What went with the last piece, null if some are left.</returns>
		public EquipmentRemoval Merge(Gear objGear, Gear objStack, int intQuantity)
		{
			objStack.Quantity += intQuantity;
			return TakeCarried(objGear, intQuantity, objStack);
		}

		/// <summary>
		/// Move some pieces of Gear the character carries into a Vehicle.
		/// </summary>
		public GearMove MoveToVehicle(Gear objGear, Vehicle objVehicle, int intQuantity)
		{
			return Move(objGear, objVehicle.Gear, intQuantity, TakeCarried);
		}

		/// <summary>
		/// Move some pieces of Gear out of a Vehicle. The character gets their bonuses.
		/// </summary>
		public GearMove MoveToInventory(Gear objGear, int intQuantity)
		{
			GearMove objMove = Move(objGear, _objCharacter.Gear, intQuantity, TakeStowed);
			if (!objMove.JoinedStack)
				AddBonuses(objMove.Item);
			return objMove;
		}

		/// <summary>
		/// The Vehicles with a Weapon Mount or a Mechanical Arm.
		/// </summary>
		public IReadOnlyList<Vehicle> VehiclesForWeapons()
		{
			return _objCharacter.Vehicles.Where(objVehicle => MountsOf(objVehicle).Any()).ToList();
		}

		/// <summary>
		/// The Vehicle Mods that take a Weapon.
		/// </summary>
		public static IReadOnlyList<VehicleMod> MountsOf(Vehicle objVehicle)
		{
			return objVehicle.Mods.Where(objMod => objMod.AllowWeapons).ToList();
		}

		/// <summary>
		/// Mount a Weapon the character carries. The Gear in its accessories gives no more bonuses.
		/// </summary>
		/// <returns>InternalIds of the Weapons that Gear brought along.</returns>
		public IReadOnlyList<string> MoveToVehicle(Weapon objWeapon, VehicleMod objMount)
		{
			_objCharacter.Weapons.Remove(objWeapon);
			objMount.Weapons.Add(objWeapon);
			objWeapon.VehicleMounted = true;
			objWeapon.Location = "";
			return GearIn(objWeapon).SelectMany(objGear => _objFunctions.DeleteGear(objGear, _objImprovementManager)).ToList();
		}

		/// <summary>
		/// Take a Weapon off its mount. The Gear in its accessories gives its bonuses again.
		/// </summary>
		/// <returns>Why it stays in the Vehicle, None if it was moved.</returns>
		public RemovalRefusal MoveToInventory(Weapon objWeapon)
		{
			RemovalRefusal enmRefusal = _objRemover.RefusalFor(objWeapon.InternalId);
			if (enmRefusal != RemovalRefusal.None)
				return enmRefusal;

			foreach (VehicleMod objMount in _objCharacter.Vehicles.SelectMany(objVehicle => objVehicle.Mods))
				objMount.Weapons.Remove(objWeapon);
			_objCharacter.Weapons.Add(objWeapon);
			objWeapon.VehicleMounted = false;
			foreach (Gear objGear in GearIn(objWeapon))
				AddBonuses(objGear);
			return RemovalRefusal.None;
		}

		private GearMove Move(Gear objGear, List<Gear> lstTarget, int intQuantity, Func<Gear, int, EquipmentRemoval> funcTake)
		{
			Gear objStack = lstTarget.LastOrDefault(objOther => objOther.IsSameStack(objGear) && objOther.GearName == objGear.GearName
				&& objOther.Notes == objGear.Notes);
			Gear objItem = objStack ?? CopyOf(objGear, intQuantity);
			if (objStack != null)
				objStack.Quantity += intQuantity;
			else
			{
				// The target has other locations.
				objItem.Location = "";
				lstTarget.Add(objItem);
			}
			return new GearMove(objItem, objStack != null, funcTake(objGear, intQuantity));
		}

		// Only the original is bonded and keeps the weapons it brought.
		private static Gear CopyOf(Gear objGear, int intQuantity)
		{
			Gear objCopy = objGear.Copy();
			objCopy.Quantity = intQuantity;
			objCopy.Bonded = false;
			ForgetWeapons(objCopy);
			return objCopy;
		}

		private static void ForgetWeapons(Gear objGear)
		{
			objGear.WeaponID = Guid.Empty.ToString();
			foreach (Gear objChild in objGear.Children)
				ForgetWeapons(objChild);
		}

		private EquipmentRemoval TakeCarried(Gear objGear, int intQuantity)
		{
			return TakeCarried(objGear, intQuantity, null);
		}

		private EquipmentRemoval TakeCarried(Gear objGear, int intQuantity, Gear objFirstHeir)
		{
			if (objGear.Quantity <= intQuantity)
			{
				foreach (Gear objStack in StacksFor(objGear).OrderByDescending(objOther => objOther == objFirstHeir))
					HandOver(objGear, objStack, true);
			}
			return Take(objGear, intQuantity, _objRemover.RemoveGear);
		}

		private EquipmentRemoval TakeStowed(Gear objGear, int intQuantity)
		{
			return Take(objGear, intQuantity, _objRemover.RemoveVehicle);
		}

		// - a stack split off has no weapons and bonuses of its own
		// - older saves have both stacks refer to the same weapon
		// - the bond of a Focus ends with it
		private void HandOver(Gear objGear, Gear objRest, bool blnHolderEquipped)
		{
			bool blnEquipped = blnHolderEquipped && objRest.Equipped;
			if (objRest.WeaponID == Guid.Empty.ToString() || objRest.WeaponID == objGear.WeaponID)
			{
				objRest.WeaponID = objGear.WeaponID;
				objGear.WeaponID = Guid.Empty.ToString();
			}
			if (blnEquipped && !objGear.Bonded && !BonusesOf(objRest).Any())
			{
				foreach (Improvement objImprovement in BonusesOf(objGear))
					objImprovement.SourceName = objRest.InternalId;
			}
			foreach (var objPair in objGear.Children.Zip(objRest.Children, (objChild, objOther) => new { objChild, objOther }))
				HandOver(objPair.objChild, objPair.objOther, blnEquipped);
		}

		private List<Improvement> BonusesOf(Gear objGear)
		{
			return _objCharacter.Improvements.Where(objImprovement => objImprovement.ImproveSource == Improvement.ImprovementSource.Gear
				&& objImprovement.SourceName == objGear.InternalId).ToList();
		}

		private static EquipmentRemoval Take(Gear objGear, int intQuantity, Func<string, EquipmentRemoval> funcRemove)
		{
			objGear.Quantity -= intQuantity;
			return objGear.Quantity > 0 ? null : funcRemove(objGear.InternalId);
		}

		private static IEnumerable<Gear> GearIn(Weapon objWeapon)
		{
			return CommonFunctions.GearOf(new[] { objWeapon });
		}

		// Gear that is not equipped gives no bonus, nor do the plugins in it.
		private void AddBonuses(Gear objGear)
		{
			if (!objGear.Equipped)
				return;
			_objFunctions.AddGearBonus(objGear, _objImprovementManager);
			foreach (Gear objChild in objGear.Children)
				AddBonuses(objChild);
		}
	}
}
