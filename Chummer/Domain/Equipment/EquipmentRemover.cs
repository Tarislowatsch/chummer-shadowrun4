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

		public EquipmentRemover(Character objCharacter, ImprovementManager objImprovementManager)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = objImprovementManager;
			_objFunctions = new CommonFunctions(objCharacter);
		}

		/// <summary>
		/// Why the item cannot be removed on its own, None if it can.
		/// </summary>
		public RemovalRefusal RefusalFor(string strId)
		{
			Cyberware objCyberware = _objFunctions.FindCyberware(strId, _objCharacter.Cyberware);
			if (objCyberware != null)
				return IsBuiltIn(objCyberware) ? RemovalRefusal.BuiltInCyberware : RemovalRefusal.None;
			if (_objCharacter.Vehicles.Any(objVehicle => objVehicle.Weapons.Any(objWeapon => objWeapon.InternalId == strId)))
				return RemovalRefusal.VehicleGearWeapon;

			Weapon objCarried = _objCharacter.Weapons.Find(objWeapon => objWeapon.InternalId == strId);
			if (objCarried == null)
				return RemovalRefusal.None;
			if (objCarried.Category.StartsWith("Cyberware"))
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
					return RemoveGear(objGear, objCyberware.Gear);
				}

				(objCyberware.Parent == null ? _objCharacter.Cyberware : objCyberware.Parent.Children).Remove(objCyberware);
				List<string> lstWeaponIds = new List<string>();
				foreach (Cyberware objPart in objCyberware.Children.Concat(new[] { objCyberware }))
				{
					_objImprovementManager.RemoveImprovements(objCyberware.SourceType, objPart.InternalId);
					lstWeaponIds.AddRange(CommonFunctions.RemoveBroughtWeapon(objPart.WeaponID, _objCharacter.Weapons));
				}
				return lstWeaponIds.Concat(DeleteAll(objCyberware.Gear));
			});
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
				return RemoveGear(objGear, objArmor.Gear);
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
					return DeleteAll(WithUnderbarrels(new[] { objCarried }).SelectMany(objWeapon => objWeapon.WeaponAccessories).SelectMany(objPart => objPart.Gear));
				}

				WeaponAccessory objAccessory = _objFunctions.FindWeaponAccessory(strId, _objCharacter.Weapons);
				if (RemoveWeaponPart(strId, _objCharacter.Weapons))
					return objAccessory == null ? new List<string>() : DeleteAll(objAccessory.Gear);

				Gear objGear = _objFunctions.FindWeaponGear(strId, _objCharacter.Weapons, out objAccessory);
				return RemoveGear(objGear, objAccessory.Gear);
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
			return Remove(strId, () =>
			{
				Vehicle objVehicle = _objFunctions.FindVehicle(strId, _objCharacter.Vehicles);
				if (objVehicle != null)
				{
					// Only a few pieces of Gear give a bonus from inside a Vehicle, such as an Emotitoy.
					foreach (Gear objPart in objVehicle.Gear)
						_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Gear, objPart.InternalId);
					_objCharacter.Vehicles.Remove(objVehicle);
					return new string[0];
				}

				Gear objGear = _objFunctions.FindVehicleGear(strId, _objCharacter.Vehicles, out objVehicle);
				if (objGear != null)
				{
					_objFunctions.TakeOutOfVehicle(objGear, objVehicle);
					return _objFunctions.DeleteVehicleGear(objGear, objVehicle);
				}

				return _objCharacter.Vehicles.SelectMany(objHolder => RemoveVehiclePart(strId, objHolder)).ToList();
			});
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

		private static IEnumerable<string> RemoveVehiclePart(string strId, Vehicle objVehicle)
		{
			objVehicle.Mods.RemoveAll(objMod => objMod.InternalId == strId);
			RemoveWeaponPart(strId, CommonFunctions.WeaponsOf(objVehicle));
			foreach (VehicleMod objMod in objVehicle.Mods)
			{
				objMod.Weapons.RemoveAll(objWeapon => objWeapon.InternalId == strId);
				Cyberware objCyberware = objMod.Cyberware.Find(objPart => objPart.InternalId == strId);
				if (objMod.Cyberware.Remove(objCyberware))
					return CommonFunctions.RemoveBroughtWeapon(objCyberware.WeaponID, objVehicle.Weapons);
			}
			return new string[0];
		}

		private static bool RemoveWeaponPart(string strId, IEnumerable<Weapon> lstWeapons)
		{
			return WithUnderbarrels(lstWeapons).ToList().Any(objWeapon =>
				objWeapon.WeaponAccessories.RemoveAll(objPart => objPart.InternalId == strId) > 0
				|| objWeapon.WeaponMods.RemoveAll(objPart => objPart.InternalId == strId) > 0
				|| objWeapon.UnderbarrelWeapons.RemoveAll(objPart => objPart.InternalId == strId) > 0);
		}

		private static IEnumerable<Weapon> WithUnderbarrels(IEnumerable<Weapon> lstWeapons)
		{
			return lstWeapons.SelectMany(objWeapon => new[] { objWeapon }.Concat(WithUnderbarrels(objWeapon.UnderbarrelWeapons)));
		}

		private EquipmentRemoval Remove(string strId, Func<IEnumerable<string>> funcRemove)
		{
			RemovalRefusal enmRefusal = RefusalFor(strId);
			return new EquipmentRemoval(enmRefusal, enmRefusal == RemovalRefusal.None ? funcRemove().ToList() : new List<string>());
		}

		private IEnumerable<string> RemoveGear(Gear objGear, List<Gear> lstHolder)
		{
			(objGear.Parent == null ? lstHolder : objGear.Parent.Children).Remove(objGear);
			return _objFunctions.DeleteGear(objGear, _objImprovementManager);
		}

		private IEnumerable<string> Delete(ArmorMod objMod)
		{
			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.ArmorMod, objMod.InternalId);
			return CommonFunctions.RemoveBroughtWeapon(objMod.WeaponID, _objCharacter.Weapons);
		}

		private List<string> DeleteAll(IEnumerable<Gear> lstGear)
		{
			return lstGear.SelectMany(objGear => _objFunctions.DeleteGear(objGear, _objImprovementManager)).ToList();
		}

		// - in creation an ignored rule set lets it go, in career it never did
		private bool IsBuiltIn(Cyberware objCyberware)
		{
			return objCyberware.Capacity == "[*]" && objCyberware.Parent != null && objCyberware.Parent.Parent == null
				&& (_objCharacter.Created || !_objCharacter.IgnoreRules);
		}
	}
}
