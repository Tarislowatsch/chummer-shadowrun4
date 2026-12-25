using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Everything a character owns, each item before what is built into it.
	/// </summary>
	// - the one place that knows where equipment sits
	// - deeper levels are left out, as they always were
	public static class EquipmentWalk
	{
		private const int GearLevels = 3;
		private const int CyberwareLevels = 2;

		public static IEnumerable<EquipmentPlace> All(Character objCharacter)
		{
			return AllGear(objCharacter.Gear, null)
				.Concat(AllCyberware(objCharacter.Cyberware, null))
				.Concat(objCharacter.Armor.SelectMany(OfArmor))
				.Concat(AllWeapons(objCharacter.Weapons, null))
				.Concat(objCharacter.Vehicles.SelectMany(OfVehicle));
		}

		private static IEnumerable<EquipmentPlace> AllGear(IEnumerable<Gear> lstGear, EquipmentPlace objHolder, int intLevels = GearLevels)
		{
			if (intLevels == 0)
				yield break;
			foreach (Gear objGear in lstGear)
			{
				EquipmentPlace objPlace = new EquipmentPlace(objGear, objHolder, () => objGear.DisplayNameShort, () => objGear.TotalAvail(true));
				yield return objPlace;
				foreach (EquipmentPlace objPart in AllGear(objGear.Children, objPlace, intLevels - 1))
					yield return objPart;
			}
		}

		private static IEnumerable<EquipmentPlace> AllCyberware(IEnumerable<Cyberware> lstCyberware, EquipmentPlace objHolder, int intLevels = CyberwareLevels)
		{
			if (intLevels == 0)
				yield break;
			foreach (Cyberware objCyberware in lstCyberware)
			{
				EquipmentPlace objPlace = new EquipmentPlace(objCyberware, objHolder, () => objCyberware.DisplayNameShort, () => objCyberware.TotalAvail);
				yield return objPlace;
				foreach (EquipmentPlace objPart in AllCyberware(objCyberware.Children, objPlace, intLevels - 1).Concat(AllGear(objCyberware.Gear, objPlace)))
					yield return objPart;
			}
		}

		private static IEnumerable<EquipmentPlace> OfArmor(Armor objArmor)
		{
			EquipmentPlace objPlace = new EquipmentPlace(objArmor, null, () => objArmor.DisplayNameShort, () => objArmor.TotalAvail);
			yield return objPlace;
			// Built-in armor mods are not marked: their availability counts.
			foreach (ArmorMod objMod in objArmor.ArmorMods)
				yield return new EquipmentPlace(objMod, objPlace, () => objMod.DisplayNameShort, () => objMod.TotalAvail);
			foreach (EquipmentPlace objPart in AllGear(objArmor.Gear, objPlace))
				yield return objPart;
		}

		private static IEnumerable<EquipmentPlace> AllWeapons(IEnumerable<Weapon> lstWeapons, EquipmentPlace objHolder)
		{
			foreach (Weapon objWeapon in lstWeapons)
			{
				EquipmentPlace objPlace = new EquipmentPlace(objWeapon, objHolder, () => objWeapon.DisplayNameShort, () => objWeapon.TotalAvail, objWeapon.IncludedInWeapon);
				yield return objPlace;
				foreach (WeaponMod objMod in objWeapon.WeaponMods)
					yield return new EquipmentPlace(objMod, objPlace, () => objMod.DisplayNameShort, () => objMod.TotalAvail, objMod.IncludedInWeapon);
				foreach (WeaponAccessory objAccessory in objWeapon.WeaponAccessories)
				{
					EquipmentPlace objAccessoryPlace = new EquipmentPlace(objAccessory, objPlace, () => objAccessory.DisplayNameShort, () => objAccessory.TotalAvail, objAccessory.IncludedInWeapon);
					yield return objAccessoryPlace;
					foreach (EquipmentPlace objPart in AllGear(objAccessory.Gear, objAccessoryPlace))
						yield return objPart;
				}
				if (objHolder != null && objHolder.Item is Weapon)
					continue;
				foreach (EquipmentPlace objPart in AllWeapons(objWeapon.UnderbarrelWeapons, objPlace))
					yield return objPart;
			}
		}

		private static IEnumerable<EquipmentPlace> OfVehicle(Vehicle objVehicle)
		{
			EquipmentPlace objPlace = new EquipmentPlace(objVehicle, null, () => objVehicle.DisplayNameShort, () => objVehicle.CalculatedAvail);
			yield return objPlace;
			foreach (VehicleMod objMod in objVehicle.Mods)
			{
				EquipmentPlace objModPlace = new EquipmentPlace(objMod, objPlace, () => objMod.DisplayNameShort, () => objMod.TotalAvail, objMod.IncludedInVehicle);
				yield return objModPlace;
				foreach (EquipmentPlace objPart in AllWeapons(objMod.Weapons, objModPlace).Concat(AllCyberware(objMod.Cyberware, objModPlace)))
					yield return objPart;
			}
			foreach (EquipmentPlace objPart in AllGear(objVehicle.Gear, objPlace).Concat(AllWeapons(objVehicle.Weapons, objPlace)))
				yield return objPart;
		}
	}
}
