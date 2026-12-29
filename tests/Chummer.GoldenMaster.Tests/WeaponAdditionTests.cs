using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.AdditionProbe;

namespace Chummer.GoldenMaster.Tests
{
	// - adding weapons and their parts in both forms, to the character and to a vehicle
	// - what is refused, and what stays behind
	[Collection(AppHost.Collection)]
	public class WeaponAdditionTests
	{
		private const string Creation = DeleteButtonTests.MagicianInCreation;
		private const string Career = KarmaRaiseTests.Magician;
		private const string AddWeapon = "cmdAddWeapon_Click";
		private const string AddAccessory = "tsWeaponAddAccessory_Click";
		private const string AddMod = "tsWeaponAddModification_Click";
		private const string AddUnderbarrel = "tsWeaponAddUnderbarrel_Click";
		private const string MountWeapon = "tsVehicleAddWeaponWeapon_Click";
		private const string AddVehicleAccessory = "tsVehicleAddWeaponAccessory_Click";
		private const string AddVehicleMod = "tsVehicleAddWeaponModification_Click";
		private const string AddVehicleUnderbarrel = "tsVehicleAddUnderbarrelWeapon_Click";

		// - the case ends with what it changes, whether the form asks for saving, and the selected node
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"career | accessory",
				"accessory Imaging Scope at Top on Ares Predator IV, Nuyen 999700, entries 1; dirty; on "
				+ "Ares Predator IV"
			},
			{
				"career | accessory, add more",
				"accessory Periscope at Top on Ares Predator IV, accessory Periscope at Top on Ares "
				+ "Predator IV (2), Nuyen 999900, entries 2; dirty; on Ares Predator IV"
			},
			{
				"career | accessory, cyberweapon",
				"; clean; on Ares Predator IV; 'Cannot Add Accessory' [OK] [Accessories cannot be added "
				+ "to Cyberweapons.] -> OK"
			},
			{ "career | accessory, dialog cancelled", "; clean; on Ares Predator IV" },
			{
				"career | accessory, group selected",
				"; clean; on Selected Weapons; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add an Accessory to.] -> OK"
			},
			{
				"career | accessory, no Nuyen, add more",
				"; clean; on Ares Predator IV; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | accessory, not in the data",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Accessories cannot be added "
				+ "to this Weapon.] -> OK"
			},
			{
				"career | accessory, nothing selected",
				"; clean; on ; 'Select Weapon' [OK] [You must first select a Weapon to add an Accessory "
				+ "to.] -> OK"
			},
			{
				"career | accessory, part selected",
				"; clean; on Smartgun System; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add an Accessory to.] -> OK"
			},
			{
				"career | accessory, underbarrel weapon",
				"accessory Imaging Scope at Top on Ares Alpha, Nuyen 999700, entries 1; dirty; on Ares "
				+ "Alpha"
			},
			{
				"career | accessory, weapon takes none",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Accessories cannot be added "
				+ "to this Weapon.] -> OK"
			},
			{
				"career | mod",
				"mod Powered Slide Mount 3 on Ares Predator IV, Nuyen 996500, entries 1; dirty; on Ares "
				+ "Predator IV"
			},
			{
				"career | mod, add more",
				"mod Ammo Skip System 0 on Ares Predator IV, mod Ammo Skip System 0 on Ares Predator IV "
				+ "(2), Nuyen 999500, entries 2; dirty; on Ares Predator IV"
			},
			{ "career | mod, dialog cancelled", "; clean; on Ares Predator IV" },
			{
				"career | mod, fills the weapon",
				"mod Chameleon Coating 0 on Ares Predator IV, Nuyen 999000, entries 1; dirty; on Ares "
				+ "Predator IV"
			},
			{
				"career | mod, group selected",
				"; clean; on Selected Weapons; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add a Modification to.] -> OK"
			},
			{
				"career | mod, no Nuyen, add more",
				"; clean; on Ares Predator IV; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | mod, no room, add more",
				"; clean; on Ares Predator IV; 'Capacity Reached' [OK] [This item has reached its "
				+ "Capacity limit.] -> OK, 'Capacity Reached' [OK] [This item has reached its Capacity "
				+ "limit.] -> OK"
			},
			{
				"career | mod, no room, not enforced",
				"mod Chameleon Coating 0 on Ares Predator IV, Nuyen 999000, entries 1; dirty; on Ares "
				+ "Predator IV"
			},
			{
				"career | mod, not in the data",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Modifications cannot be "
				+ "added to this Weapon.] -> OK"
			},
			{
				"career | mod, nothing selected",
				"; clean; on ; 'Select Weapon' [OK] [You must first select a Weapon to add a "
				+ "Modification to.] -> OK"
			},
			{
				"career | mod, part selected",
				"; clean; on Smartgun System; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add a Modification to.] -> OK"
			},
			{
				"career | mod, weapon takes none",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Modifications cannot be "
				+ "added to this Weapon.] -> OK"
			},
			{
				"career | mounted",
				"Ares Predator IV in Weapon Mount (Normal, External, Fixed, Remote) mounted, Nuyen "
				+ "999650, entries 1; dirty; on Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"career | mounted, add more",
				"Ares Predator IV in Weapon Mount (Normal, External, Fixed, Remote) mounted, Ares "
				+ "Predator IV in Weapon Mount (Normal, External, Fixed, Remote) mounted (2), Nuyen "
				+ "999300, entries 2; dirty; on Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"career | mounted, another mod",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Cannot Add Weapon' [OK] "
				+ "[Weapons can only be added to Weapon Mounts.] -> OK"
			},
			{
				"career | mounted, dialog cancelled",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"career | mounted, mechanical arm",
				"Ares Predator IV in Mechanical Arm mounted, Nuyen 999650, entries 1; dirty; on "
				+ "Mechanical Arm"
			},
			{
				"career | mounted, no Nuyen, add more",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Not Enough Nuyen' [OK] "
				+ "[You do not have enough Nuyen for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do "
				+ "not have enough Nuyen for this expense.] -> OK"
			},
			{
				"career | mounted, not a mod",
				"; clean; on Ford LEBD-1 (Medium); 'Cannot Add Weapon' [OK] [Weapons can only be added "
				+ "to Weapon Mounts.] -> OK"
			},
			{
				"career | mounted, nothing selected",
				"; clean; on Selected Vehicles; 'Cannot Add Weapon' [OK] [Weapons can only be added to "
				+ "Weapon Mounts.] -> OK"
			},
			{
				"career | underbarrel",
				"underbarrel Colt America L36 on Ares Predator IV, Nuyen 999850, entries 1; dirty; on "
				+ "Colt America L36"
			},
			{
				"career | underbarrel, add more",
				"underbarrel Colt America L36 on Ares Predator IV, underbarrel Colt America L36 on Ares "
				+ "Predator IV (2), Nuyen 999700, entries 2; dirty; on Colt America L36"
			},
			{
				"career | underbarrel, cyberweapon",
				"; clean; on Ares Predator IV; 'Cannot Add Underbarrel Weapon' [OK] [Underbarrel Weapons "
				+ "cannot be added to Cyberweapons.] -> OK"
			},
			{ "career | underbarrel, dialog cancelled", "; clean; on Ares Predator IV" },
			{
				"career | underbarrel, gear in an accessory selected",
				"underbarrel Colt America L36 on Ares Predator IV, Nuyen 999850, entries 1; dirty; on "
				+ "Colt America L36"
			},
			{
				"career | underbarrel, group selected",
				"; clean; on Selected Weapons; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add an Underbarrel Weapon to.] -> OK"
			},
			{
				"career | underbarrel, no Nuyen, add more",
				"; clean; on Ares Predator IV; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | underbarrel, nothing selected",
				"; clean; on ; 'Select Weapon' [OK] [You must first select a Weapon to add an "
				+ "Underbarrel Weapon to.] -> OK"
			},
			{
				"career | underbarrel, part of an underbarrel weapon selected",
				"underbarrel Colt America L36 on Ares Predator IV, Nuyen 999850, entries 1; dirty; on "
				+ "Colt America L36"
			},
			{
				"career | underbarrel, part selected",
				"underbarrel Colt America L36 on Ares Predator IV, Nuyen 999850, entries 1; dirty; on "
				+ "Colt America L36"
			},
			{
				"career | vehicle accessory",
				"accessory Imaging Scope at Top on Ares Predator IV, Nuyen 999700, entries 1; dirty; on "
				+ "Ares Predator IV"
			},
			{
				"career | vehicle accessory, add more",
				"accessory Laser Sight at Top/Under on Ares Predator IV, accessory Laser Sight at "
				+ "Top/Under on Ares Predator IV (2), Nuyen 999800, entries 2; dirty; on Ares Predator IV"
			},
			{
				"career | vehicle accessory, cyberweapon",
				"accessory Imaging Scope at Top on Ares Predator IV, Nuyen 999700, entries 1; dirty; on "
				+ "Ares Predator IV"
			},
			{ "career | vehicle accessory, dialog cancelled", "; clean; on Ares Predator IV" },
			{
				"career | vehicle accessory, no Nuyen, add more",
				"; clean; on Ares Predator IV; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | vehicle accessory, not a weapon",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Cannot Add Weapon "
				+ "Accessory' [OK] [Weapon Accessories can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"career | vehicle accessory, nothing selected",
				"; clean; on Selected Vehicles; 'Cannot Add Weapon Accessory' [OK] [Weapon Accessories "
				+ "can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"career | vehicle accessory, weapon takes none",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Accessories cannot be added "
				+ "to this Weapon.] -> OK"
			},
			{
				"career | vehicle mod",
				"mod Powered Slide Mount 3 on Ares Predator IV, Nuyen 996500, entries 1; dirty; on Ares "
				+ "Predator IV"
			},
			{
				"career | vehicle mod, add more",
				"mod Ammo Skip System 0 on Ares Predator IV, mod Ammo Skip System 0 on Ares Predator IV "
				+ "(2), Nuyen 999500, entries 2; dirty; on Ares Predator IV"
			},
			{
				"career | vehicle mod, no Nuyen, add more",
				"; clean; on Ares Predator IV; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | vehicle mod, no room",
				"; clean; on Ares Predator IV; 'Capacity Reached' [OK] [This item has reached its "
				+ "Capacity limit.] -> OK"
			},
			{
				"career | vehicle mod, not a weapon",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Cannot Add Weapon "
				+ "Modification' [OK] [Weapon Modifications can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"career | vehicle mod, weapon takes none",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Modifications cannot be "
				+ "added to this Weapon.] -> OK"
			},
			{
				"career | vehicle underbarrel",
				"underbarrel Colt America L36 mounted on Ares Predator IV, Nuyen 999850, entries 1; "
				+ "dirty; on Ares Predator IV"
			},
			{
				"career | vehicle underbarrel, add more",
				"underbarrel Colt America L36 mounted on Ares Predator IV, underbarrel Colt America L36 "
				+ "mounted on Ares Predator IV (2), Nuyen 999700, entries 2; dirty; on Ares Predator IV"
			},
			{
				"career | vehicle underbarrel, cyberweapon",
				"underbarrel Colt America L36 mounted on Ares Predator IV, Nuyen 999850, entries 1; "
				+ "dirty; on Ares Predator IV"
			},
			{
				"career | vehicle underbarrel, no Nuyen, add more",
				"; clean; on Ares Predator IV; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | vehicle underbarrel, not a weapon",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Cannot Add Underbarrel "
				+ "Weapon' [OK] [Underbarrel Weapons can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"career | vehicle underbarrel, nothing selected",
				"; clean; on Selected Vehicles; 'Cannot Add Underbarrel Weapon' [OK] [Underbarrel "
				+ "Weapons can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"career | vehicle underbarrel, part selected",
				"underbarrel Colt America L36 mounted on Ares Predator IV, Nuyen 999850, entries 1; "
				+ "dirty; on Ares Predator IV"
			},
			{
				"career | vehicle underbarrel, underbarrel weapon selected",
				"underbarrel Colt America L36 mounted on Ares Predator IV, Nuyen 999850, entries 1; "
				+ "dirty; on Ares Predator IV"
			},
			{
				"career | weapon",
				"weapon Ares Predator IV, Nuyen 999650, entries 1; dirty; on Ares Predator IV"
			},
			{
				"career | weapon, add more",
				"weapon Ares Predator IV, weapon Ares Predator IV (2), Nuyen 999300, entries 2; dirty; "
				+ "on Ares Predator IV"
			},
			{ "career | weapon, dialog cancelled", "; clean; on " },
			{
				"career | weapon, no Nuyen, add more",
				"; clean; on ; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this expense.] "
				+ "-> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this expense.] -> OK"
			},
			{
				"creation | accessory",
				"accessory Imaging Scope at Top on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | accessory, add more",
				"accessory Periscope at Top on Ares Predator IV, accessory Periscope at Top on Ares "
				+ "Predator IV (2); dirty; on Ares Predator IV"
			},
			{
				"creation | accessory, cyberweapon",
				"; clean; on Ares Predator IV; 'Cannot Add Accessory' [OK] [Accessories cannot be added "
				+ "to Cyberweapons.] -> OK"
			},
			{ "creation | accessory, dialog cancelled", "; clean; on Ares Predator IV" },
			{
				"creation | accessory, group selected",
				"; clean; on Selected Weapons; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add an Accessory to.] -> OK"
			},
			{
				"creation | accessory, no Nuyen, add more",
				"accessory Imaging Scope at Top on Ares Predator IV, accessory Imaging Scope at Top on "
				+ "Ares Predator IV (2); dirty; on Ares Predator IV"
			},
			{
				"creation | accessory, not in the data",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Accessories cannot be added "
				+ "to this Weapon.] -> OK"
			},
			{
				"creation | accessory, nothing selected",
				"; clean; on ; 'Select Weapon' [OK] [You must first select a Weapon to add an Accessory "
				+ "to.] -> OK"
			},
			{
				"creation | accessory, part selected",
				"; clean; on Smartgun System; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add an Accessory to.] -> OK"
			},
			{
				"creation | accessory, underbarrel weapon",
				"accessory Imaging Scope at Top on Ares Alpha; dirty; on Ares Alpha"
			},
			{
				"creation | accessory, weapon takes none",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Accessories cannot be added "
				+ "to this Weapon.] -> OK"
			},
			{ "creation | mod", "mod Powered Slide Mount 3 on Ares Predator IV; dirty; on Ares Predator IV" },
			{
				"creation | mod, add more",
				"mod Ammo Skip System 0 on Ares Predator IV, mod Ammo Skip System 0 on Ares Predator IV "
				+ "(2); dirty; on Ares Predator IV"
			},
			{ "creation | mod, dialog cancelled", "; clean; on Ares Predator IV" },
			{
				"creation | mod, fills the weapon",
				"mod Chameleon Coating 0 on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | mod, group selected",
				"; clean; on Selected Weapons; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add a Modification to.] -> OK"
			},
			{
				"creation | mod, no Nuyen, add more",
				"mod Ammo Skip System 0 on Ares Predator IV, mod Ammo Skip System 0 on Ares Predator IV "
				+ "(2); dirty; on Ares Predator IV"
			},
			{
				"creation | mod, no room, add more",
				"mod Chameleon Coating 0 on Ares Predator IV, mod Chameleon Coating 0 on Ares Predator "
				+ "IV (2); dirty; on Ares Predator IV"
			},
			{
				"creation | mod, no room, not enforced",
				"mod Chameleon Coating 0 on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | mod, not in the data",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Modifications cannot be "
				+ "added to this Weapon.] -> OK"
			},
			{
				"creation | mod, nothing selected",
				"; clean; on ; 'Select Weapon' [OK] [You must first select a Weapon to add a "
				+ "Modification to.] -> OK"
			},
			{
				"creation | mod, part selected",
				"; clean; on Smartgun System; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add a Modification to.] -> OK"
			},
			{
				"creation | mod, weapon takes none",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Modifications cannot be "
				+ "added to this Weapon.] -> OK"
			},
			{
				"creation | mounted",
				"Ares Predator IV in Weapon Mount (Normal, External, Fixed, Remote) mounted; dirty; on "
				+ "Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"creation | mounted, add more",
				"Ares Predator IV in Weapon Mount (Normal, External, Fixed, Remote) mounted, Ares "
				+ "Predator IV in Weapon Mount (Normal, External, Fixed, Remote) mounted (2); dirty; on "
				+ "Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"creation | mounted, another mod",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Cannot Add Weapon' [OK] "
				+ "[Weapons can only be added to Weapon Mounts.] -> OK"
			},
			{
				"creation | mounted, dialog cancelled",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"creation | mounted, mechanical arm",
				"Ares Predator IV in Mechanical Arm mounted; dirty; on Mechanical Arm"
			},
			{
				"creation | mounted, no Nuyen, add more",
				"Ares Predator IV in Weapon Mount (Normal, External, Fixed, Remote) mounted, Ares "
				+ "Predator IV in Weapon Mount (Normal, External, Fixed, Remote) mounted (2); dirty; on "
				+ "Weapon Mount (Normal, External, Fixed, Remote)"
			},
			{
				"creation | mounted, not a mod",
				"; clean; on Ford LEBD-1 (Medium); 'Cannot Add Weapon' [OK] [Weapons can only be added "
				+ "to Weapon Mounts.] -> OK"
			},
			{
				"creation | mounted, nothing selected",
				"; clean; on Selected Vehicles; 'Cannot Add Weapon' [OK] [Weapons can only be added to "
				+ "Weapon Mounts.] -> OK"
			},
			{
				"creation | underbarrel",
				"underbarrel Colt America L36 on Ares Predator IV; dirty; on Colt America L36"
			},
			{
				"creation | underbarrel, add more",
				"underbarrel Colt America L36 on Ares Predator IV, underbarrel Colt America L36 on Ares "
				+ "Predator IV (2); dirty; on Colt America L36"
			},
			{
				"creation | underbarrel, cyberweapon",
				"; clean; on Ares Predator IV; 'Cannot Add Underbarrel Weapon' [OK] [Underbarrel Weapons "
				+ "cannot be added to Cyberweapons.] -> OK"
			},
			{ "creation | underbarrel, dialog cancelled", "; clean; on Ares Predator IV" },
			{
				"creation | underbarrel, gear in an accessory selected",
				"underbarrel Colt America L36 on Ares Predator IV; dirty; on Colt America L36"
			},
			{
				"creation | underbarrel, group selected",
				"; clean; on Selected Weapons; 'Select Weapon' [OK] [You must first select a Weapon to "
				+ "add an Underbarrel Weapon to.] -> OK"
			},
			{
				"creation | underbarrel, no Nuyen, add more",
				"underbarrel Colt America L36 on Ares Predator IV, underbarrel Colt America L36 on Ares "
				+ "Predator IV (2); dirty; on Colt America L36"
			},
			{
				"creation | underbarrel, nothing selected",
				"; clean; on ; 'Select Weapon' [OK] [You must first select a Weapon to add an "
				+ "Underbarrel Weapon to.] -> OK"
			},
			{
				"creation | underbarrel, part of an underbarrel weapon selected",
				"underbarrel Colt America L36 on Ares Predator IV; dirty; on Colt America L36"
			},
			{
				"creation | underbarrel, part selected",
				"underbarrel Colt America L36 on Ares Predator IV; dirty; on Colt America L36"
			},
			{
				"creation | vehicle accessory",
				"accessory Imaging Scope at Top on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle accessory, add more",
				"accessory Laser Sight at Top/Under on Ares Predator IV, accessory Laser Sight at "
				+ "Top/Under on Ares Predator IV (2); dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle accessory, cyberweapon",
				"accessory Imaging Scope at Top on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{ "creation | vehicle accessory, dialog cancelled", "; clean; on Ares Predator IV" },
			{
				"creation | vehicle accessory, no Nuyen, add more",
				"accessory Laser Sight at Top/Under on Ares Predator IV, accessory Laser Sight at "
				+ "Top/Under on Ares Predator IV (2); dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle accessory, not a weapon",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Cannot Add Weapon "
				+ "Accessory' [OK] [Weapon Accessories can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"creation | vehicle accessory, nothing selected",
				"; clean; on Selected Vehicles; 'Cannot Add Weapon Accessory' [OK] [Weapon Accessories "
				+ "can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"creation | vehicle accessory, weapon takes none",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Accessories cannot be added "
				+ "to this Weapon.] -> OK"
			},
			{
				"creation | vehicle mod",
				"mod Powered Slide Mount 3 on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle mod, add more",
				"mod Ammo Skip System 0 on Ares Predator IV, mod Ammo Skip System 0 on Ares Predator IV "
				+ "(2); dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle mod, no Nuyen, add more",
				"mod Ammo Skip System 0 on Ares Predator IV, mod Ammo Skip System 0 on Ares Predator IV "
				+ "(2); dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle mod, no room",
				"mod Chameleon Coating 0 on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle mod, not a weapon",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Cannot Add Weapon "
				+ "Modification' [OK] [Weapon Modifications can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"creation | vehicle mod, weapon takes none",
				"; clean; on Ares Predator IV; 'Cannot Modify Weapon' [OK] [Modifications cannot be "
				+ "added to this Weapon.] -> OK"
			},
			{
				"creation | vehicle underbarrel",
				"underbarrel Colt America L36 mounted on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle underbarrel, add more",
				"underbarrel Colt America L36 mounted on Ares Predator IV, underbarrel Colt America L36 "
				+ "mounted on Ares Predator IV (2); dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle underbarrel, cyberweapon",
				"underbarrel Colt America L36 mounted on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle underbarrel, no Nuyen, add more",
				"underbarrel Colt America L36 mounted on Ares Predator IV, underbarrel Colt America L36 "
				+ "mounted on Ares Predator IV (2); dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle underbarrel, not a weapon",
				"; clean; on Weapon Mount (Normal, External, Fixed, Remote); 'Cannot Add Underbarrel "
				+ "Weapon' [OK] [Underbarrel Weapons can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"creation | vehicle underbarrel, nothing selected",
				"; clean; on Selected Vehicles; 'Cannot Add Underbarrel Weapon' [OK] [Underbarrel "
				+ "Weapons can only be added to Vehicle Weapons.] -> OK"
			},
			{
				"creation | vehicle underbarrel, part selected",
				"underbarrel Colt America L36 mounted on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{
				"creation | vehicle underbarrel, underbarrel weapon selected",
				"underbarrel Colt America L36 mounted on Ares Predator IV; dirty; on Ares Predator IV"
			},
			{ "creation | weapon", "weapon Ares Predator IV; dirty; on Ares Predator IV" },
			{
				"creation | weapon, add more",
				"weapon Ares Predator IV, weapon Ares Predator IV (2); dirty; on Ares Predator IV"
			},
			{ "creation | weapon, dialog cancelled", "; clean; on " },
			{
				"creation | weapon, no Nuyen, add more",
				"weapon Ares Predator IV, weapon Ares Predator IV (2); dirty; on Ares Predator IV"
			},
		};

		private sealed class Case : Addition
		{
			internal bool Enforced = true;
			internal int Rating;
		}

		private static Case Gun(Action<Form, Character> holder = null, string handler = AddWeapon)
		{
			return With(Part(handler, "Ares Predator IV", holder), addition => addition.Category = "Heavy Pistols");
		}

		// Another weapon than its holder: the selected node tells them apart.
		private static Case Underbarrel(Action<Form, Character> holder, string handler = AddUnderbarrel)
		{
			return With(Part(handler, "Colt America L36", holder), addition => addition.Category = "Light Pistols");
		}

		private static Case Part(string handler, string item, Action<Form, Character> holder)
		{
			return new Case { Handler = handler, Item = item, Holder = holder };
		}

		private static Case With(Case addition, Action<Case> change)
		{
			change(addition);
			return addition;
		}

		private static readonly Action<Case> Poor = addition => addition.Nuyen = 0;
		private static readonly Action<Case> Twice = addition => addition.Buttons = AddTwo;
		private static readonly Action<Case> Cancelled = addition => addition.Buttons = CancelThenAccept;

		private static readonly Dictionary<string, Func<Case>> Cases = new Dictionary<string, Func<Case>>
		{
			{ "weapon", () => Gun() },
			{ "weapon, add more", () => With(Gun(), Twice) },
			{ "weapon, no Nuyen, add more", () => With(Gun(), Poor + Twice) },
			{ "weapon, dialog cancelled", () => With(Gun(), Cancelled) },
			{ "accessory", () => Part(AddAccessory, "Imaging Scope", Pistol()) },
			{ "accessory, add more", () => With(Part(AddAccessory, "Periscope", Pistol()), Twice) },
			{ "accessory, no Nuyen, add more", () => With(Part(AddAccessory, "Imaging Scope", Pistol()), Poor + Twice) },
			{ "accessory, dialog cancelled", () => With(Part(AddAccessory, "Imaging Scope", Pistol()), Cancelled) },
			{ "accessory, underbarrel weapon", () => Part(AddAccessory, "Imaging Scope", UnderbarrelSelected) },
			{ "accessory, cyberweapon", () => Part(AddAccessory, "Imaging Scope", Pistol(weapon => weapon.Category = "Cyberware Clubs")) },
			{ "accessory, weapon takes none", () => Part(AddAccessory, "Imaging Scope", Pistol(weapon => weapon.Name = "Katana")) },
			{ "accessory, not in the data", () => Part(AddAccessory, "Imaging Scope", Pistol(weapon => weapon.Name = "Removed Weapon")) },
			{ "accessory, group selected", () => Part(AddAccessory, "Imaging Scope", Group("treWeapons")) },
			{ "accessory, nothing selected", () => Part(AddAccessory, "Imaging Scope", Nothing("treWeapons")) },
			{ "accessory, part selected", () => Part(AddAccessory, "Imaging Scope", PartSelected) },
			{ "mod", () => With(Part(AddMod, "Powered Slide Mount", Pistol()), addition => addition.Rating = 3) },
			{ "mod, add more", () => With(Part(AddMod, "Ammo Skip System", Pistol()), Twice) },
			{ "mod, no Nuyen, add more", () => With(Part(AddMod, "Ammo Skip System", Pistol()), Poor + Twice) },
			{ "mod, dialog cancelled", () => With(Part(AddMod, "Ammo Skip System", Pistol()), Cancelled) },
			{ "mod, fills the weapon", () => Part(AddMod, "Chameleon Coating", Pistol(Used(4))) },
			{ "mod, no room, add more", () => With(Part(AddMod, "Chameleon Coating", Pistol(Used(5))), Twice) },
			{ "mod, no room, not enforced", () => With(Part(AddMod, "Chameleon Coating", Pistol(Used(5))), addition => addition.Enforced = false) },
			{ "mod, weapon takes none", () => Part(AddMod, "Ammo Skip System", Pistol(weapon => weapon.Name = "HK Urban Fighter")) },
			{ "mod, not in the data", () => Part(AddMod, "Ammo Skip System", Pistol(weapon => weapon.Name = "Removed Weapon")) },
			{ "mod, group selected", () => Part(AddMod, "Ammo Skip System", Group("treWeapons")) },
			{ "mod, nothing selected", () => Part(AddMod, "Ammo Skip System", Nothing("treWeapons")) },
			{ "mod, part selected", () => Part(AddMod, "Ammo Skip System", PartSelected) },
			{ "underbarrel", () => Underbarrel(Pistol()) },
			{ "underbarrel, add more", () => With(Underbarrel(Pistol()), Twice) },
			{ "underbarrel, no Nuyen, add more", () => With(Underbarrel(Pistol()), Poor + Twice) },
			{ "underbarrel, dialog cancelled", () => With(Underbarrel(Pistol()), Cancelled) },
			{ "underbarrel, cyberweapon", () => Underbarrel(Pistol(weapon => weapon.Category = "Cyberware Clubs")) },
			{ "underbarrel, group selected", () => Underbarrel(Group("treWeapons")) },
			{ "underbarrel, nothing selected", () => Underbarrel(Nothing("treWeapons")) },
			{ "underbarrel, part selected", () => Underbarrel(PartSelected) },
			{ "underbarrel, gear in an accessory selected", () => Underbarrel(AccessoryGearSelected) },
			{ "underbarrel, part of an underbarrel weapon selected", () => Underbarrel(UnderbarrelPartSelected) },
			{ "mounted", () => Gun(Mount, MountWeapon) },
			{ "mounted, mechanical arm", () => Gun((form, character) => SelectMod(form, character, "Mechanical Arm"), MountWeapon) },
			{ "mounted, add more", () => With(Gun(Mount, MountWeapon), Twice) },
			{ "mounted, no Nuyen, add more", () => With(Gun(Mount, MountWeapon), Poor + Twice) },
			{ "mounted, dialog cancelled", () => With(Gun(Mount, MountWeapon), Cancelled) },
			{ "mounted, not a mod", () => Gun(Drone, MountWeapon) },
			{ "mounted, another mod", () => Gun(AnotherMod, MountWeapon) },
			{ "mounted, nothing selected", () => Gun(Nothing("treVehicles"), MountWeapon) },
			{ "vehicle accessory", () => Part(AddVehicleAccessory, "Imaging Scope", MountedPistol()) },
			{ "vehicle accessory, add more", () => With(Part(AddVehicleAccessory, "Laser Sight", MountedPistol()), Twice) },
			{ "vehicle accessory, no Nuyen, add more", () => With(Part(AddVehicleAccessory, "Laser Sight", MountedPistol()), Poor + Twice) },
			{ "vehicle accessory, dialog cancelled", () => With(Part(AddVehicleAccessory, "Imaging Scope", MountedPistol()), Cancelled) },
			{ "vehicle accessory, cyberweapon", () => Part(AddVehicleAccessory, "Imaging Scope",
				MountedPistol(weapon => weapon.Category = "Cyberware Clubs")) },
			{ "vehicle accessory, weapon takes none", () => Part(AddVehicleAccessory, "Imaging Scope", MountedPistol(weapon => weapon.Name = "Katana")) },
			{ "vehicle accessory, not a weapon", () => Part(AddVehicleAccessory, "Imaging Scope", Mount) },
			{ "vehicle accessory, nothing selected", () => Part(AddVehicleAccessory, "Imaging Scope", Nothing("treVehicles")) },
			{ "vehicle mod", () => With(Part(AddVehicleMod, "Powered Slide Mount", MountedPistol()), addition => addition.Rating = 3) },
			{ "vehicle mod, add more", () => With(Part(AddVehicleMod, "Ammo Skip System", MountedPistol()), Twice) },
			{ "vehicle mod, no Nuyen, add more", () => With(Part(AddVehicleMod, "Ammo Skip System", MountedPistol()), Poor + Twice) },
			{ "vehicle mod, no room", () => Part(AddVehicleMod, "Chameleon Coating", MountedPistol(Used(5))) },
			{ "vehicle mod, weapon takes none", () => Part(AddVehicleMod, "Ammo Skip System",
				MountedPistol(weapon => weapon.Name = "HK Urban Fighter")) },
			{ "vehicle mod, not a weapon", () => Part(AddVehicleMod, "Ammo Skip System", Mount) },
			{ "vehicle underbarrel", () => Underbarrel(MountedPistol(), AddVehicleUnderbarrel) },
			{ "vehicle underbarrel, add more", () => With(Underbarrel(MountedPistol(), AddVehicleUnderbarrel), Twice) },
			{ "vehicle underbarrel, no Nuyen, add more", () => With(Underbarrel(MountedPistol(), AddVehicleUnderbarrel), Poor + Twice) },
			{ "vehicle underbarrel, cyberweapon", () => Underbarrel(MountedPistol(weapon => weapon.Category = "Cyberware Clubs"), AddVehicleUnderbarrel) },
			{ "vehicle underbarrel, not a weapon", () => Underbarrel(Mount, AddVehicleUnderbarrel) },
			{ "vehicle underbarrel, nothing selected", () => Underbarrel(Nothing("treVehicles"), AddVehicleUnderbarrel) },
			{ "vehicle underbarrel, part selected", () => Underbarrel(MountedPartSelected, AddVehicleUnderbarrel) },
			{ "vehicle underbarrel, underbarrel weapon selected", () => Underbarrel(MountedUnderbarrelSelected, AddVehicleUnderbarrel) },
		};

		public static IEnumerable<object[]> Additions()
		{
			return from fixture in new[] { Creation, Career }
				from part in new[] { "weapon", "accessory", "mod", "underbarrel", "mounted", "vehicle accessory", "vehicle mod", "vehicle underbarrel" }
				select new object[] { fixture, part };
		}

		// In parts: one form per case takes too long for one test.
		[Theory]
		[MemberData(nameof(Additions))]
		public void AnAdditionInAForm(string fixture, string part)
		{
			Func<string, bool> belongs = name => name.Split(',')[0] == part;
			string prefix = AdditionProbe.Case(fixture);
			Dictionary<string, string> actual = Cases.Where(pair => belongs(pair.Key))
				.ToDictionary(pair => AdditionProbe.Case(fixture, pair.Key), pair => Add(fixture, pair.Value()));

			PinnedLines.AssertEqual("additions", Pinned.Where(pair => pair.Key.StartsWith(prefix) && belongs(pair.Key.Substring(prefix.Length)))
				.ToDictionary(pair => pair.Key, pair => pair.Value), actual);
		}

		// The forms ask before they show the dialog: here the domain refuses on its own.
		[Fact]
		public void TheDomainRefusesWithoutADialog()
		{
			Character character = new Character { Created = true, Nuyen = 1000000 };
			EquipmentAdder adder = AdderFor(character);
			VehicleMod bins = new VehicleMod(character) { Name = "Ammo Bins" };
			Weapon claws = new Weapon(character) { Name = "Ares Predator IV", Category = "Cyberware Clubs" };
			Weapon katana = new Weapon(character) { Name = "Katana" };
			Weapon fighter = new Weapon(character) { Name = "HK Urban Fighter" };

			Assert.Equal(AdditionRefusal.NoWeaponMount, adder.AddVehicleWeapon("Katana", 0, false, bins).Refusal);
			Assert.Equal(AdditionRefusal.NoUnderbarrelOnCyberweapon, adder.AddUnderbarrelWeapon("Katana", 0, false, claws, false).Refusal);
			Assert.Equal(AdditionRefusal.NoAccessoryOnCyberweapon, adder.AddWeaponAccessory("Periscope", "Top", 0, false, claws, false).Refusal);
			Assert.Equal(AdditionRefusal.WeaponTakesNoAccessory, adder.AddWeaponAccessory("Periscope", "Top", 0, false, katana, false).Refusal);
			Assert.Equal(AdditionRefusal.WeaponTakesNoMod, adder.AddWeaponMod("Ammo Skip System", 0, 0, false, fighter, false).Refusal);

			Assert.Empty(bins.Weapons);
			Assert.Empty(claws.UnderbarrelWeapons);
			Assert.Empty(claws.WeaponAccessories.Concat(katana.WeaponAccessories));
			Assert.Empty(fighter.WeaponMods);
			Assert.Equal(1000000, character.Nuyen);
		}

		[Theory]
		[InlineData(false, "Purchased Weapon", NuyenExpenseType.AddWeapon, NuyenExpenseType.AddWeaponAccessory, NuyenExpenseType.AddWeaponMod)]
		[InlineData(true, "Purchased Vehicle Weapon", NuyenExpenseType.AddVehicleWeapon, NuyenExpenseType.AddVehicleWeaponAccessory,
			NuyenExpenseType.AddVehicleWeaponMod)]
		public void APurchaseIsBookedForItsHolder(bool onVehicle, string reason, NuyenExpenseType weaponType, NuyenExpenseType accessoryType,
			NuyenExpenseType modType)
		{
			Character character = new Character { Created = true, Nuyen = 1000000 };
			EquipmentAdder adder = AdderFor(character);
			Weapon weapon = (onVehicle
				? adder.AddVehicleWeapon("Ares Predator IV", 0, false, new VehicleMod(character) { Name = "Weapon Mount" })
				: adder.AddWeapon("Ares Predator IV", 0, false)).Item;

			adder.AddUnderbarrelWeapon("Colt America L36", 0, false, weapon, onVehicle);
			adder.AddWeaponAccessory("Imaging Scope", "Top", 0, false, weapon, onVehicle);
			adder.AddWeaponMod("Ammo Skip System", 0, 0, false, weapon, onVehicle);

			Assert.Equal(new[]
			{
				reason + " Ares Predator IV " + weaponType,
				reason + " Colt America L36 " + weaponType,
				reason + " Accessory Imaging Scope " + accessoryType,
				reason + " Mod Ammo Skip System " + modType,
			}, character.ExpenseEntries.Select(entry => entry.Reason + " " + entry.Undo.NuyenType));
		}

		[Theory]
		[InlineData("Heavy Pistols", RemovalRefusal.None)]
		[InlineData("Cyberware Clubs", RemovalRefusal.Cyberweapon)]
		[InlineData("Quality", RemovalRefusal.QualityWeapon)]
		[InlineData("Gear", RemovalRefusal.GearWeapon)]
		public void OnlyABoughtWeaponIsRemovedOnItsOwn(string category, RemovalRefusal refusal)
		{
			Character character = new Character();
			Weapon weapon = AdderFor(character).AddWeapon("Ares Predator IV", 0, true).Item;
			weapon.Category = category;

			Assert.Equal(refusal, new EquipmentRemover(character, new ImprovementManager(character)).RefusalFor(weapon.InternalId));
		}

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnAddedPartIsShownAtOnce(string fixture)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treWeapons"));
				Pistol()(form, character);
				Weapon weapon = character.Weapons.Last();
				Label slots = FormHost.ControlField<Label>(form, "lblWeaponSlots");
				Assert.Equal("6 (6 remaining)", slots.Text);

				Buy(form, AddMod, dialog => EquipmentForm.PickMod(dialog, "Chameleon Coating", true));
				Buy(form, AddAccessory, dialog => EquipmentForm.PickWeaponAccessory(dialog, "Imaging Scope", true));

				Assert.Equal("6 (4 remaining)", slots.Text);
				TreeNode node = KarmaUndoTests.Node(form, "treWeapons", weapon.InternalId);
				Assert.Same(node, KarmaUndoTests.Node(form, "treWeapons", weapon.WeaponMods.Last().InternalId).Parent);
				Assert.Same(node, KarmaUndoTests.Node(form, "treWeapons", weapon.WeaponAccessories.Last().InternalId).Parent);
			}, AnswerPurchase);
		}

		[Fact]
		public void AWeaponMovesToAModThatTakesWeapons()
		{
			List<string> offers = new List<string>();
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				Weapon weapon = character.Weapons.Single();
				KarmaPurchaseTests.OpenAndPick(form, "treWeapons", weapon.InternalId);

				FormHost.Click(form, "cmdWeaponMoveToVehicle_Click");

				Assert.Empty(character.Weapons);
				Assert.Same(weapon, character.Vehicles[1].Mods.Single(mod => mod.Name == "Mechanical Arm").Weapons.Single());
			}, dialog => FormHost.Confirm<frmSelectItem>(dialog, () =>
				offers.Add(string.Join(", ", FormHost.ListItems(FormHost.ControlField<ComboBox>(dialog, "cboAmmo")).Select(item => item.Name)))),
			character =>
			{
				character.Weapons.Clear();
				character.Vehicles.Clear();
				AdderFor(character).AddWeapon("Ares Predator IV", 0, true);
				// With one vehicle to choose the dialog does not open.
				foreach (string name in new[] { "Dodge Scoot (Scooter)", "Ford LEBD-1 (Medium)", "GM-Nissan Doberman (Medium)" })
					character.Vehicles.Add(CreateBaseline.NewVehicle(CreateBaseline.Record("vehicles", name), character));
				character.Vehicles[0].Mods.Add(new VehicleMod(character) { Name = "Ammo Bins" });
			});

			Assert.Equal(new[] { "Ford LEBD-1 (Medium), GM-Nissan Doberman (Medium)", "Mechanical Arm, Weapon Mount (Normal, External, Fixed, Remote)" }, offers);
		}

		// Vintage is free, but it doubles the price of the mod bought before.
		[Theory]
		[InlineData(249, AdditionRefusal.NotEnoughNuyen, 249, 250)]
		[InlineData(250, AdditionRefusal.None, 0, 500)]
		public void AModCostsWhatItAddsToTheOthers(int nuyen, AdditionRefusal refusal, int left, int parts)
		{
			Character character = new Character { Created = true, Nuyen = 250 };
			EquipmentAdder adder = AdderFor(character);
			Weapon weapon = new Weapon(character) { Name = "Ares Predator IV" };
			Assert.Equal(AdditionRefusal.None, adder.AddWeaponMod("Ammo Skip System", 0, 0, false, weapon, false).Refusal);
			Assert.Equal(0, character.Nuyen);
			character.Nuyen = nuyen;

			Assert.Equal(refusal, adder.AddWeaponMod("Vintage", 0, 0, false, weapon, false).Refusal);

			Assert.Equal(left, character.Nuyen);
			Assert.Equal(parts, weapon.TotalCost);
		}

		private static string Add(string fixture, Case addition)
		{
			addition.Tree = addition.Handler.StartsWith("tsVehicle") ? "treVehicles" : "treWeapons";
			return AdditionProbe.Add(fixture, addition,
				(dialog, button) => EquipmentForm.PickWeapon(dialog, addition.Category, addition.Item, false, button)
					|| EquipmentForm.PickWeaponAccessory(dialog, addition.Item, false, button)
					|| EquipmentForm.PickMod(dialog, addition.Item, false, button, () =>
					{
						if (addition.Rating > 0)
							FormHost.ControlField<NumericUpDown>(dialog, "nudRating").Value = addition.Rating;
					}),
				dialog => false,
				character => character.Options.EnforceCapacity = addition.Enforced);
		}

		private static bool PickPistol(Form dialog)
		{
			return EquipmentForm.PickWeapon(dialog, "Heavy Pistols", "Ares Predator IV", true);
		}

		private static Action<Form, Character> Pistol(Action<Weapon> change = null)
		{
			return (form, character) =>
			{
				Buy(form, AddWeapon, PickPistol);
				KarmaUndoTests.Pick(form, "treWeapons", character.Weapons.Last().InternalId);
				change?.Invoke(character.Weapons.Last());
			};
		}

		private static Action<Form, Character> MountedPistol(Action<Weapon> change = null)
		{
			return (form, character) =>
			{
				Mount(form, character);
				Buy(form, MountWeapon, PickPistol);
				Weapon weapon = MountedWeapon(character);
				KarmaUndoTests.Pick(form, "treVehicles", weapon.InternalId);
				change?.Invoke(weapon);
			};
		}

		private static Weapon MountedWeapon(Character character)
		{
			return character.Vehicles.Last().Mods.SelectMany(mod => mod.Weapons).Single();
		}

		private static Action<Weapon> Used(int slots)
		{
			return weapon => weapon.WeaponMods.Add(new WeaponMod(new Character()) { Name = "Probe", Slots = slots, Cost = "0", Parent = weapon });
		}

		private static void Mount(Form form, Character character)
		{
			SelectMod(form, character, "Weapon Mount");
		}

		private static void AnotherMod(Form form, Character character)
		{
			Mount(form, character);
			character.Vehicles.Last().Mods.First(mod => mod.Name.StartsWith("Weapon Mount")).Name = "Ammo Bins";
		}

		private static void UnderbarrelSelected(Form form, Character character)
		{
			Pistol()(form, character);
			SelectUnderbarrel(form, AddUnderbarrel, "treWeapons", character.Weapons.Last());
		}

		private static void MountedUnderbarrelSelected(Form form, Character character)
		{
			MountedPistol()(form, character);
			SelectUnderbarrel(form, AddVehicleUnderbarrel, "treVehicles", MountedWeapon(character));
		}

		private static void SelectUnderbarrel(Form form, string handler, string tree, Weapon holder)
		{
			Buy(form, handler, dialog => EquipmentForm.PickWeapon(dialog, "Assault Rifles", "Ares Alpha", true));
			KarmaUndoTests.Pick(form, tree, holder.UnderbarrelWeapons.Last().InternalId);
		}

		private static void PartSelected(Form form, Character character)
		{
			Pistol()(form, character);
			KarmaUndoTests.Pick(form, "treWeapons", character.Weapons.Last().WeaponMods.First().InternalId);
		}

		private static void MountedPartSelected(Form form, Character character)
		{
			MountedPistol()(form, character);
			KarmaUndoTests.Pick(form, "treVehicles", MountedWeapon(character).WeaponMods.First().InternalId);
		}

		private static void AccessoryGearSelected(Form form, Character character)
		{
			Pistol()(form, character);
			Buy(form, AddAccessory, dialog => EquipmentForm.PickWeaponAccessory(dialog, "Imaging Scope", true));
			WeaponAccessory scope = character.Weapons.Last().WeaponAccessories.Last();
			KarmaUndoTests.Pick(form, "treWeapons", scope.InternalId);
			Buy(form, "tsWeaponAccessoryAddGear_Click", dialog => EquipmentForm.PickGear(dialog, "Vision Enhancements", "Low Light", true));
			KarmaUndoTests.Pick(form, "treWeapons", scope.Gear.Single().InternalId);
		}

		private static void UnderbarrelPartSelected(Form form, Character character)
		{
			UnderbarrelSelected(form, character);
			Buy(form, AddAccessory, dialog => EquipmentForm.PickWeaponAccessory(dialog, "Imaging Scope", true));
			KarmaUndoTests.Pick(form, "treWeapons", character.Weapons.Last().UnderbarrelWeapons.Last().WeaponAccessories.Last().InternalId);
		}

		private static Action<Form, Character> Nothing(string tree)
		{
			return (form, character) => FormHost.ControlField<TreeView>(form, tree).SelectedNode = null;
		}

		// Older saves can hold one, the forms no longer add it.
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnUnderbarrelWeaponOnAnotherOneCanBeSelected(string fixture)
		{
			Weapon pistol = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treWeapons"));
				KarmaUndoTests.Pick(form, "treWeapons", pistol.InternalId);

				Assert.Equal(pistol.CalculatedDamage(), FormHost.ControlField<Label>(form, "lblWeaponDamage").Text);
			}, loaded: character =>
			{
				EquipmentAdder adder = AdderFor(character);
				Weapon carried = adder.AddWeapon("Ares Predator IV", 0, true).Item;
				Weapon rifle = adder.AddUnderbarrelWeapon("Ares Alpha", 0, true, carried, false).Item;
				pistol = adder.AddUnderbarrelWeapon("Colt America L36", 0, true, rifle, false).Item;
			});
		}

		// - a used mount goes only for a weapon in a vehicle
		// - an accessory that fits two mounts uses up neither
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void TheDialogOffersTheMountsOfTheWeapon(string fixture)
		{
			string[] known = { "Bayonet", "Bipod", "Imaging Scope", "Laser Sight", "Silencer" };
			List<string> offers = new List<string>();
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Action<string, string> fit = (handler, item) =>
				{
					Buy(form, handler, dialog => EquipmentForm.PickWeaponAccessory(dialog, item, true, "cmdCancel_Click", () =>
						offers.Add(string.Join(", ", known.Intersect(FormHost.ListItems(FormHost.ControlField<ListBox>(dialog, "lstAccessory"))
							.Select(entry => entry.Value))))));
					Buy(form, handler, dialog => EquipmentForm.PickWeaponAccessory(dialog, item, true));
				};

				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treWeapons"));
				Pistol()(form, character);
				fit(AddAccessory, "Silencer");
				fit(AddAccessory, "Silencer");

				KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, "treVehicles"));
				MountedPistol()(form, character);
				fit(AddVehicleAccessory, "Laser Sight");
				fit(AddVehicleAccessory, "Silencer");
				fit(AddVehicleAccessory, "Imaging Scope");
			}, AnswerPurchase);

			Assert.Equal(new[]
			{
				"Bayonet, Imaging Scope, Laser Sight, Silencer",
				"Bayonet, Imaging Scope, Laser Sight, Silencer",
				"Bayonet, Imaging Scope, Laser Sight, Silencer",
				"Bayonet, Imaging Scope, Laser Sight, Silencer",
				"Imaging Scope, Laser Sight",
			}, offers);
		}
	}
}
