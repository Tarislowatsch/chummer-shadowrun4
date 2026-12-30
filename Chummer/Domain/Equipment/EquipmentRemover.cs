using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Removes equipment from a character by its InternalId, together with the Weapons and bonuses it brought.
	/// </summary>
	public sealed class EquipmentRemover
	{
		private readonly Character _objCharacter;
		private readonly ImprovementManager _objImprovementManager;
		private readonly CommonFunctions _objFunctions;
		private readonly bool _blnRefuses;

		/// <param name="blnRefuses">Whether items that belong to another one stay.</param>
		public EquipmentRemover(Character objCharacter, ImprovementManager objImprovementManager, bool blnRefuses = true)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = objImprovementManager;
			_objFunctions = new CommonFunctions(objCharacter);
			_blnRefuses = blnRefuses;
		}

		/// <summary>
		/// Why the item cannot be removed on its own, None if it can.
		/// </summary>
		public RemovalRefusal RefusalFor(string strId)
		{
			if (!_blnRefuses)
				return RemovalRefusal.None;

			Cyberware objCyberware = _objFunctions.FindCyberware(strId, _objCharacter.Cyberware);
			if (objCyberware != null)
				return IsFixed(objCyberware) ? RemovalRefusal.BuiltInCyberware : RemovalRefusal.None;
			if (_objCharacter.Vehicles.Any(objVehicle => objVehicle.Weapons.Any(objWeapon => objWeapon.InternalId == strId)))
				return RemovalRefusal.VehicleGearWeapon;

			Weapon objCarried = _objCharacter.Weapons.Find(objWeapon => objWeapon.InternalId == strId);
			if (objCarried == null)
				return RemovalRefusal.None;
			if (objCarried.IsCyberweapon)
				return RemovalRefusal.Cyberweapon;
			if (objCarried.Category.StartsWith("Quality"))
				return RemovalRefusal.QualityWeapon;
			return objCarried.Category == "Gear" ? RemovalRefusal.GearWeapon : RemovalRefusal.None;
		}

		/// <summary>
		/// Remove a piece of Cyberware or Bioware, or Gear inside one.
		/// </summary>
		public EquipmentRemoval RemoveCyberware(string strId)
		{
			return Remove(strId, () =>
			{
				Cyberware objCyberware = _objFunctions.FindCyberware(strId, _objCharacter.Cyberware);
				if (objCyberware == null)
				{
					Gear objGear = _objFunctions.FindCyberwareGear(strId, _objCharacter.Cyberware, out objCyberware);
					return RemoveGear(objGear, objCyberware?.Gear);
				}

				(objCyberware.Parent == null ? _objCharacter.Cyberware : objCyberware.Parent.Children).Remove(objCyberware);
				RemoveBonuses(objCyberware);
				return Empty(objCyberware, _objCharacter.Weapons, Delete);
			});
		}

		/// <summary>
		/// Remove the bonuses of a piece of Cyberware and its parts. The character does not need to have it.
		/// </summary>
		internal void RemoveBonuses(Cyberware objCyberware)
		{
			foreach (Cyberware objPart in WithParts(objCyberware))
				_objImprovementManager.RemoveImprovements(objCyberware.SourceType, objPart.InternalId);
		}

		/// <summary>
		/// Remove a piece of Armor, one of its mods, or Gear inside it.
		/// </summary>
		public EquipmentRemoval RemoveArmor(string strId)
		{
			return Remove(strId, () =>
			{
				Armor objArmor = _objFunctions.FindArmor(strId, _objCharacter.Armor);
				if (objArmor != null)
				{
					_objCharacter.Armor.Remove(objArmor);
					_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Armor, objArmor.InternalId);
					return objArmor.ArmorMods.SelectMany(Delete).ToList().Concat(DeleteAll(objArmor.Gear));
				}

				ArmorMod objMod = _objFunctions.FindArmorMod(strId, _objCharacter.Armor);
				if (objMod != null)
				{
					objMod.Parent.ArmorMods.Remove(objMod);
					return Delete(objMod);
				}

				Gear objGear = _objFunctions.FindArmorGear(strId, _objCharacter.Armor, out objArmor);
				return RemoveGear(objGear, objArmor?.Gear);
			});
		}

		/// <summary>
		/// Remove a Weapon the character carries, one of its parts, or Gear inside an accessory.
		/// </summary>
		public EquipmentRemoval RemoveWeapon(string strId)
		{
			return Remove(strId, () =>
			{
				Weapon objCarried = _objCharacter.Weapons.Find(objWeapon => objWeapon.InternalId == strId);
				if (objCarried != null)
				{
					_objCharacter.Weapons.Remove(objCarried);
					return DeleteAll(CommonFunctions.GearOf(new[] { objCarried }));
				}

				IEnumerable<Gear> lstInside = TakeWeaponPart(strId, _objCharacter.Weapons);
				if (lstInside != null)
					return DeleteAll(lstInside);

				WeaponAccessory objAccessory;
				Gear objGear = _objFunctions.FindWeaponGear(strId, _objCharacter.Weapons, out objAccessory);
				return RemoveGear(objGear, objAccessory?.Gear);
			});
		}

		/// <summary>
		/// Remove Gear the character carries, or Gear inside it.
		/// </summary>
		public EquipmentRemoval RemoveGear(string strId)
		{
			return Remove(strId, () => RemoveGear(_objFunctions.FindGear(strId, _objCharacter.Gear), _objCharacter.Gear));
		}

		/// <summary>
		/// Remove a Vehicle or anything inside it.
		/// </summary>
		public EquipmentRemoval RemoveVehicle(string strId)
		{
			Vehicle objVehicle;
			VehicleMod objRemoved = _objFunctions.FindVehicleMod(strId, _objCharacter.Vehicles, out objVehicle);
			Gear objSensor = objRemoved == null || RefusalFor(strId) != RemovalRefusal.None ? null : VehicleSensor.TakeBack(objRemoved, objVehicle, _objCharacter);
			return Remove(strId, () =>
			{
				objVehicle = _objFunctions.FindVehicle(strId, _objCharacter.Vehicles);
				if (objVehicle != null)
				{
					_objCharacter.Vehicles.Remove(objVehicle);
					return objVehicle.Gear.Concat(CommonFunctions.GearOf(CommonFunctions.WeaponsOf(objVehicle))).ToList()
						.SelectMany(objPart => _objFunctions.DeleteVehicleGear(objPart, objVehicle, _objImprovementManager));
				}

				Gear objGear = _objFunctions.FindVehicleGear(strId, _objCharacter.Vehicles, out objVehicle);
				if (objGear != null)
				{
					_objFunctions.TakeOutOfVehicle(objGear, objVehicle);
					return _objFunctions.DeleteVehicleGear(objGear, objVehicle, _objImprovementManager);
				}

				return _objCharacter.Vehicles.SelectMany(objHolder => RemoveVehiclePart(strId, objHolder)).ToList();
			}, objSensor);
		}

		/// <summary>
		/// Remove a location for Armor. What was in it stays with the character.
		/// </summary>
		public void RemoveArmorLocation(string strLocation)
		{
			foreach (Armor objArmor in _objCharacter.Armor.Where(objArmor => objArmor.Location == strLocation))
				objArmor.Location = "";
			_objCharacter.ArmorBundles.Remove(strLocation);
		}

		/// <summary>
		/// Remove a location for Weapons. What was in it stays with the character.
		/// </summary>
		public void RemoveWeaponLocation(string strLocation)
		{
			foreach (Weapon objWeapon in _objCharacter.Weapons.Where(objWeapon => objWeapon.Location == strLocation))
				objWeapon.Location = "";
			_objCharacter.WeaponLocations.Remove(strLocation);
		}

		/// <summary>
		/// Remove a location for Gear. What was in it stays with the character.
		/// </summary>
		public void RemoveGearLocation(string strLocation)
		{
			RemoveGearLocation(strLocation, _objCharacter.Gear, _objCharacter.Locations);
		}

		/// <summary>
		/// Remove a location of a Vehicle. What was in it stays in the Vehicle.
		/// </summary>
		public void RemoveVehicleLocation(string strLocation, Vehicle objVehicle)
		{
			RemoveGearLocation(strLocation, objVehicle.Gear, objVehicle.Locations);
		}

		private static void RemoveGearLocation(string strLocation, IEnumerable<Gear> lstGear, ICollection<string> lstLocations)
		{
			foreach (Gear objGear in lstGear.Where(objGear => objGear.Location == strLocation))
				objGear.Location = "";
			lstLocations.Remove(strLocation);
		}

		private IEnumerable<string> RemoveVehiclePart(string strId, Vehicle objVehicle)
		{
			Func<Gear, IEnumerable<string>> funcDelete = objGear => _objFunctions.DeleteVehicleGear(objGear, objVehicle, _objImprovementManager);
			VehicleMod objRemoved = objVehicle.Mods.Find(objMod => objMod.InternalId == strId);
			if (objVehicle.Mods.Remove(objRemoved))
				return CommonFunctions.GearOf(objRemoved.Weapons).SelectMany(funcDelete)
					.Concat(objRemoved.Cyberware.SelectMany(objPart => Empty(objPart, objVehicle.Weapons, funcDelete)));

			IEnumerable<Gear> lstInside = TakeWeaponPart(strId, CommonFunctions.WeaponsOf(objVehicle));
			if (lstInside != null)
				return lstInside.SelectMany(funcDelete);

			foreach (VehicleMod objMod in objVehicle.Mods)
			{
				Weapon objWeapon = objMod.Weapons.Find(objPart => objPart.InternalId == strId);
				if (objMod.Weapons.Remove(objWeapon))
					return CommonFunctions.GearOf(new[] { objWeapon }).SelectMany(funcDelete);
				Cyberware objCyberware = objMod.Cyberware.Find(objPart => objPart.InternalId == strId);
				if (objMod.Cyberware.Remove(objCyberware))
					return Empty(objCyberware, objVehicle.Weapons, funcDelete);
			}
			return new string[0];
		}

		/// <summary>
		/// Take an accessory, a mod or an underbarrel Weapon off the Weapon that has it.
		/// </summary>
		/// <returns>The Gear inside the part, null if no Weapon has it.</returns>
		private static IEnumerable<Gear> TakeWeaponPart(string strId, IEnumerable<Weapon> lstWeapons)
		{
			foreach (Weapon objWeapon in CommonFunctions.WithUnderbarrels(lstWeapons))
			{
				WeaponAccessory objAccessory = objWeapon.WeaponAccessories.Find(objPart => objPart.InternalId == strId);
				if (objWeapon.WeaponAccessories.Remove(objAccessory))
					return objAccessory.Gear;
				Weapon objUnderbarrel = objWeapon.UnderbarrelWeapons.Find(objPart => objPart.InternalId == strId);
				if (objWeapon.UnderbarrelWeapons.Remove(objUnderbarrel))
					return CommonFunctions.GearOf(new[] { objUnderbarrel });
				if (objWeapon.WeaponMods.RemoveAll(objPart => objPart.InternalId == strId) > 0)
					return new Gear[0];
			}
			return null;
		}

		/// <summary>
		/// Delete the Gear and the Weapons that a piece of Cyberware and its parts brought.
		/// </summary>
		private static IEnumerable<string> Empty(Cyberware objCyberware, List<Weapon> lstWeapons, Func<Gear, IEnumerable<string>> funcDeleteGear)
		{
			return WithParts(objCyberware).SelectMany(objPart => objPart.Gear.SelectMany(funcDeleteGear)
				.Concat(objPart.WeaponIDs.SelectMany(strWeaponId => CommonFunctions.RemoveBroughtWeapon(strWeaponId, lstWeapons, funcDeleteGear))));
		}

		private static IEnumerable<Cyberware> WithParts(Cyberware objCyberware)
		{
			return new[] { objCyberware }.Concat(objCyberware.Children.SelectMany(WithParts));
		}

		private EquipmentRemoval Remove(string strId, Func<IEnumerable<string>> funcRemove, Gear objChangedSensor = null)
		{
			RemovalRefusal enmRefusal = RefusalFor(strId);
			List<string> lstWeaponIds = enmRefusal == RemovalRefusal.None ? funcRemove().ToList() : new List<string>();
			// Older saves have split stacks refer to the same Weapon, even from different Vehicles.
			HashSet<string> lstLeft = new HashSet<string>(_objCharacter.Vehicles.SelectMany(CommonFunctions.WeaponsOf)
				.Concat(_objCharacter.Weapons).Select(objWeapon => objWeapon.InternalId));
			return new EquipmentRemoval(enmRefusal, lstWeaponIds.Where(strWeaponId => !lstLeft.Contains(strWeaponId)).ToList(), objChangedSensor);
		}

		/// <summary>
		/// Remove Gear from its holder, with its bonuses. The character does not need to have it.
		/// </summary>
		internal IEnumerable<string> RemoveGear(Gear objGear, List<Gear> lstHolder)
		{
			if (objGear == null)
				return new string[0];

			(objGear.Parent == null ? lstHolder : objGear.Parent.Children).Remove(objGear);
			return Delete(objGear);
		}

		private IEnumerable<string> Delete(Gear objGear)
		{
			return _objFunctions.DeleteGear(objGear, _objImprovementManager);
		}

		private IEnumerable<string> Delete(ArmorMod objMod)
		{
			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.ArmorMod, objMod.InternalId);
			return CommonFunctions.RemoveBroughtWeapon(objMod.WeaponID, _objCharacter.Weapons, Delete);
		}

		private List<string> DeleteAll(IEnumerable<Gear> lstGear)
		{
			return lstGear.SelectMany(Delete).ToList();
		}

		// - in creation an ignored rule set lets it go, in career it never did
		private bool IsFixed(Cyberware objCyberware)
		{
			return objCyberware.IsBuiltIn && objCyberware.Parent.Parent == null
				&& (_objCharacter.Created || !_objCharacter.IgnoreRules);
		}
	}
}
