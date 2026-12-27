using System;
using System.Xml;

namespace Chummer
{
	public enum NuyenExpenseType
	{
		AddCyberware = 0,
		IncreaseLifestyle = 1,
		AddArmor = 2,
		AddArmorMod = 3,
		AddWeapon = 4,
		AddWeaponMod = 5,
		AddWeaponAccessory = 6,
		AddGear = 7,
		AddVehicle = 8,
		AddVehicleMod = 9,
		AddVehicleGear = 10,
		AddVehicleWeapon = 11,
		AddVehicleWeaponMod = 12,
		AddVehicleWeaponAccessory = 13,
		ManualAdd = 14,
		ManualSubtract = 15,
		AddArmorGear = 16,
		AddVehicleModCyberware = 17,
		AddCyberwareGear = 18,
		AddWeaponGear = 19,
		// The object id lists every piece, separated by commas.
		AddCyberwareSuite = 20,
	}
}