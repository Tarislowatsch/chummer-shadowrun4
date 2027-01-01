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
			return TakeCarried(objGear, 1, null);
		}

		/// <summary>
		/// Use up one piece of Gear in a Vehicle.
		/// </summary>
		/// <returns>What went with the last piece, null if some are left.</returns>
		public EquipmentRemoval ReduceInVehicle(Gear objGear)
		{
			return Take(objGear, 1, _objRemover.RemoveVehicle);
		}

		/// <summary>
		/// Put some pieces of a stack the character carries into a stack of their own.
		/// </summary>
		/// <returns>The new stack.</returns>
		public Gear Split(Gear objGear, int intQuantity)
		{
			return SplitWithin(_objCharacter.Gear, objGear, intQuantity);
		}

		internal static Gear SplitWithin(ICollection<Gear> lstGear, Gear objGear, int intQuantity)
		{
			Gear objNew = CopyOf(objGear, intQuantity);
			objGear.Quantity -= intQuantity;
			lstGear.Add(objNew);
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
			HandOverLast(objGear, intQuantity, null);
			return Move(objGear, objVehicle.Gear, intQuantity, _objCharacter.Weapons, objVehicle.Weapons, _objRemover.RemoveGear);
		}

		/// <summary>
		/// Move some pieces of Gear out of a Vehicle. The character gets their bonuses.
		/// </summary>
		public GearMove MoveToInventory(Gear objGear, int intQuantity)
		{
			_objFunctions.FindVehicleGear(objGear.InternalId, _objCharacter.Vehicles, out Vehicle objVehicle);
			GearMove objMove = Move(objGear, _objCharacter.Gear, intQuantity, objVehicle.Weapons, _objCharacter.Weapons, _objRemover.RemoveVehicle);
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
		/// <returns>The Weapons that Gear brought along, now in the Vehicle as well.</returns>
		public IReadOnlyList<Weapon> MoveToVehicle(Weapon objWeapon, VehicleMod objMount)
		{
			Vehicle objVehicle = _objCharacter.Vehicles.First(objHolder => objHolder.Mods.Contains(objMount));
			_objCharacter.Weapons.Remove(objWeapon);
			objMount.Weapons.Add(objWeapon);
			return Settle(objWeapon, _objCharacter.Weapons, objVehicle.Weapons);
		}

		/// <summary>
		/// Take a Weapon off its mount. The Gear in its accessories gives its bonuses again.
		/// </summary>
		/// <param name="lstBrought">The Weapons that Gear brought along, now with the character as well.</param>
		/// <returns>Why it stays in the Vehicle, None if it was moved.</returns>
		public RemovalRefusal MoveToInventory(Weapon objWeapon, out IReadOnlyList<Weapon> lstBrought)
		{
			lstBrought = new Weapon[0];
			RemovalRefusal enmRefusal = _objRemover.RefusalFor(objWeapon.InternalId);
			if (enmRefusal != RemovalRefusal.None)
				return enmRefusal;

			Vehicle objVehicle = _objCharacter.Vehicles.First(objHolder => CommonFunctions.WeaponsOf(objHolder).Contains(objWeapon));
			foreach (VehicleMod objMount in objVehicle.Mods)
				objMount.Weapons.Remove(objWeapon);
			_objCharacter.Weapons.Add(objWeapon);
			lstBrought = Settle(objWeapon, objVehicle.Weapons, _objCharacter.Weapons);
			return RemovalRefusal.None;
		}

		private GearMove Move(Gear objGear, List<Gear> lstTarget, int intQuantity, List<Weapon> lstFrom, List<Weapon> lstTo,
			Func<string, EquipmentRemoval> funcRemove)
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
			// Some left behind keep the weapons.
			IReadOnlyList<Weapon> lstMoved = IsUsedUp(objGear, intQuantity) ? MoveWeapons(objGear, objItem, lstFrom, lstTo) : new List<Weapon>();
			return new GearMove(objItem, objStack != null, lstMoved, Take(objGear, intQuantity, funcRemove));
		}

		// - gear inside a moved weapon stays the same, so both items can be one
		// - gear bought for a vehicle refers to a weapon that is nowhere
		private List<Weapon> MoveWeapons(Gear objGear, Gear objItem, List<Weapon> lstFrom, List<Weapon> lstTo)
		{
			List<Weapon> lstMoved = new List<Weapon>();
			Weapon objWeapon = lstFrom.Find(objBrought => objBrought.InternalId == objGear.WeaponID);
			if (objWeapon != null && lstTo.All(objOther => objOther.InternalId != objItem.WeaponID))
			{
				objGear.WeaponID = Guid.Empty.ToString();
				objItem.WeaponID = objWeapon.InternalId;
				lstFrom.Remove(objWeapon);
				lstTo.Add(objWeapon);
				lstMoved.Add(objWeapon);
				lstMoved.AddRange(Settle(objWeapon, lstFrom, lstTo));
			}
			foreach (Tuple<Gear, Gear> objPair in PartsOfBoth(objGear, objItem))
				lstMoved.AddRange(MoveWeapons(objPair.Item1, objPair.Item2, lstFrom, lstTo));
			return lstMoved;
		}

		// Adapt a weapon and the gear in it to the new place. Returns the weapons that gear brought along.
		private List<Weapon> Settle(Weapon objWeapon, List<Weapon> lstFrom, List<Weapon> lstTo)
		{
			List<Weapon> lstMoved = new List<Weapon>();
			objWeapon.VehicleMounted = lstTo != _objCharacter.Weapons;
			objWeapon.Location = "";
			foreach (Gear objGear in CommonFunctions.GearOf(new[] { objWeapon }))
			{
				lstMoved.AddRange(MoveWeapons(objGear, objGear, lstFrom, lstTo));
				if (objWeapon.VehicleMounted)
					_objFunctions.DeleteGear(objGear, _objImprovementManager);
				else
					AddBonuses(objGear);
			}
			return lstMoved;
		}

		private static IEnumerable<Tuple<Gear, Gear>> PartsOfBoth(Gear objGear, Gear objOther)
		{
			return objGear.Children.Zip(objOther.Children, Tuple.Create);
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

		private EquipmentRemoval TakeCarried(Gear objGear, int intQuantity, Gear objFirstHeir)
		{
			HandOverLast(objGear, intQuantity, objFirstHeir);
			return Take(objGear, intQuantity, _objRemover.RemoveGear);
		}

		private static bool IsUsedUp(Gear objGear, int intQuantity)
		{
			return objGear.Quantity <= intQuantity;
		}

		// The other carried stacks inherit from one that is used up.
		private void HandOverLast(Gear objGear, int intQuantity, Gear objFirstHeir)
		{
			if (!IsUsedUp(objGear, intQuantity))
				return;
			foreach (Gear objStack in StacksFor(objGear).OrderByDescending(objOther => objOther == objFirstHeir))
				HandOver(objGear, objStack, true);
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
			foreach (Tuple<Gear, Gear> objPair in PartsOfBoth(objGear, objRest))
				HandOver(objPair.Item1, objPair.Item2, blnEquipped);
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
