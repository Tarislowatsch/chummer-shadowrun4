using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.AdditionProbe;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class GearAdditionTests
	{
		private const string Creation = DeleteButtonTests.MagicianInCreation;
		private const string Career = KarmaRaiseTests.Magician;
		private const string AddGear = "cmdAddGear_Click";
		private const string AddPlugin = "tsGearAddAsPlugin_Click";
		private const string AddMore = "cmdGearIncreaseQty_Click";
		private const string AddArmorGear = "tsAddArmorGear_Click";
		private const string AddArmorPlugin = "tsArmorGearAddAsPlugin_Click";
		private const string AddImplantGear = "tsCyberwareAddGear_Click";
		private const string AddImplantPlugin = "tsCyberwareGearMenuAddAsPlugin_Click";
		private const string AddAccessoryGear = "tsWeaponAccessoryAddGear_Click";
		private const string AddAccessoryPlugin = "tsWeaponAccessoryGearMenuAddAsPlugin_Click";
		private const string AddVehicleGear = "tsVehicleAddGear_Click";
		private const string AddVehiclePlugin = "tsVehicleSensorAddAsPlugin_Click";
		private const string AddMountedGear = "tsVehicleWeaponAccessoryAddGear_Click";
		private const string AddMountedPlugin = "tsVehicleWeaponAccessoryGearMenuAddAsPlugin_Click";
		private const string AddNexus = "tsGearAddNexus_Click";
		private const string AddVehicleNexus = "tsVehicleAddNexus_Click";

		// Each case ends with: changes; saved or not; selected node.
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"career | accessory gear",
				"Smartgun System, External gear Smartlink, bonus Gear Smartlink (2), Nuyen 999500, "
				+ "entries 1; dirty; on Smartgun System, External"
			},
			{
				"career | accessory gear, accessory takes none",
				"; clean; on Silencer; 'Cannot Add Gear' [OK] [Gear cannot be added to this Weapon "
				+ "Accessory.] -> OK"
			},
			{
				"career | accessory gear, add more",
				"Smartgun System, External gear Low Light, Smartgun System, External gear Low Light (2), "
				+ "Nuyen 999800, entries 2; dirty; on Smartgun System, External"
			},
			{ "career | accessory gear, dialog cancelled", "; clean; on Smartgun System, External" },
			{
				"career | accessory gear, group selected",
				"; clean; on Selected Weapons; 'Cannot Add Gear' [OK] [Gear cannot be added to this "
				+ "Weapon Accessory.] -> OK"
			},
			{
				"career | accessory gear, no Nuyen, add more",
				"; clean; on Smartgun System, External; 'Not Enough Nuyen' [OK] [You do not have enough "
				+ "Nuyen for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen "
				+ "for this expense.] -> OK"
			},
			{
				"career | accessory gear, nothing selected",
				"; clean; on ; 'Cannot Add Gear' [OK] [Gear cannot be added to this Weapon Accessory.] "
				+ "-> OK"
			},
			{
				"career | accessory plugin",
				"plugin of Low Light Smartlink, bonus Gear Smartlink (2), Nuyen 999500, entries 1; "
				+ "dirty; on Low Light"
			},
			{
				"career | accessory plugin, accessory selected",
				"; clean; on Smartgun System, External; 'Select Gear' [OK] [You must first select a "
				+ "piece of Gear to modify.] -> OK"
			},
			{
				"career | accessory plugin, add more",
				"plugin of Low Light Low Light, plugin of Low Light Low Light (2), Nuyen 999800, entries "
				+ "2; dirty; on Low Light"
			},
			{
				"career | accessory plugin, nothing selected",
				"; clean; on ; 'Select Gear' [OK] [You must first select a piece of Gear to modify.] -> "
				+ "OK"
			},
			{
				"career | accessory plugin, with a weapon",
				"weapon Grenade: Flash, plugin of Low Light Grenade: Flash, Nuyen 999970, entries 1; "
				+ "dirty; on Low Light"
			},
			{
				"career | ammunition for a weapon",
				"carried gear Ammo: Regular Ammo (Heavy Pistols) x10, Nuyen 999980, entries 1; dirty; on "
				+ "Ares Predator IV"
			},
			{
				"career | ammunition for a weapon, joins its stack",
				"carried gear Ammo: Regular Ammo (Heavy Pistols) x20, Nuyen 999960, entries 2; dirty; on "
				+ "Ares Predator IV"
			},
			{
				"career | ammunition for a weapon, other gear selected",
				"carried gear Ammo: Regular Ammo (Heavy Pistols) x10, Nuyen 999980, entries 1; dirty; on "
				+ "Ares Predator IV"
			},
			{
				"career | armor gear",
				"gear Smartlink, bonus Gear Smartlink (2), Nuyen 999500, entries 1; dirty; on Light "
				+ "Military Armor"
			},
			{
				"career | armor gear, add more",
				"gear Low Light, gear Low Light (2), Nuyen 999800, entries 2; dirty; on Light Military "
				+ "Armor"
			},
			{ "career | armor gear, dialog cancelled", "; clean; on Light Military Armor" },
			{
				"career | armor gear, group selected",
				"; clean; on Selected Armor; 'Select Armor' [OK] [You must first select a piece of Armor "
				+ "to modify.] -> OK"
			},
			{
				"career | armor gear, no Nuyen, add more",
				"; clean; on Light Military Armor; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen "
				+ "for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK"
			},
			{
				"career | armor gear, no room, add more",
				"; clean; on Light Military Armor; 'Capacity Reached' [OK] [This item has reached its "
				+ "Capacity limit.] -> OK, 'Capacity Reached' [OK] [This item has reached its Capacity "
				+ "limit.] -> OK"
			},
			{
				"career | armor gear, nothing selected",
				"; clean; on ; 'Select Armor' [OK] [You must first select a piece of Armor to modify.] "
				+ "-> OK"
			},
			{
				"career | armor gear, overfull",
				"; clean; on Light Military Armor; 'Capacity Reached' [OK] [This item has reached its "
				+ "Capacity limit.] -> OK"
			},
			{
				"career | armor plugin",
				"plugin of Meta Link Low Light, Nuyen 999900, entries 1; dirty; on Meta Link"
			},
			{
				"career | armor plugin, add more",
				"plugin of Meta Link Low Light, plugin of Meta Link Low Light (2), Nuyen 999800, entries "
				+ "2; dirty; on Meta Link"
			},
			{
				"career | armor plugin, armor selected",
				"; clean; on Light Military Armor; 'Select Armor' [OK] [You must first select a piece of "
				+ "Armor to modify.] -> OK"
			},
			{
				"career | armor plugin, joins the carried stack",
				"carried gear Grenade: Flash x2, Nuyen 999970, entries 1; dirty; on Meta Link"
			},
			{
				"career | armor plugin, no Nuyen, add more",
				"; clean; on Meta Link; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | armor plugin, no room",
				"plugin of Smartlink Low Light, Nuyen 999900, entries 1; dirty; on Smartlink"
			},
			{
				"career | armor plugin, nothing selected",
				"; clean; on ; 'Select Armor' [OK] [You must first select a piece of Armor to modify.] "
				+ "-> OK"
			},
			{
				"career | armor plugin, with a weapon",
				"plugin of Meta Link Stun Gas Deployment, weapon Commlink: Stun Gas Deployment, Nuyen "
				+ "999950, entries 1; dirty; on Meta Link"
			},
			{
				"career | gear",
				"carried gear Glasses, Nuyen 999975, entries 1; dirty; on Glasses (Rating 1)"
			},
			{
				"career | gear, add more",
				"carried gear Glasses x2, Nuyen 999950, entries 2; dirty; on 2 Glasses (Rating 1)"
			},
			{
				"career | gear, choice cancelled, add more",
				"; clean; on ; 'Select a Value' [Cancel] [Enter a value for Knowsoft.] [OK] -> WM_CLOSE"
			},
			{ "career | gear, dialog cancelled", "; clean; on " },
			{
				"career | gear, first commlink",
				"carried gear Meta Link active, Nuyen 999900, entries 1; dirty; on Meta Link"
			},
			{
				"career | gear, no Nuyen, add more",
				"; clean; on ; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this expense.] "
				+ "-> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this expense.] -> OK"
			},
			{
				"career | gear, the same is carried",
				"carried gear Grenade: Flash x2, Nuyen 999970, entries 1; dirty; on 2 Grenade: Flash"
			},
			{
				"career | gear, the same is carried without a node",
				"carried gear Grenade: Flash x2, Nuyen 999970, entries 1; dirty; on Selected Gear"
			},
			{
				"career | gear, the same is carried, not stacked",
				"carried gear Grenade: Flash (2), weapon Grenade: Flash (2), Nuyen 999970, entries 1; "
				+ "dirty; on Grenade: Flash"
			},
			{
				"career | gear, the same with a bonus is carried",
				"carried gear Smartlink x2, Nuyen 999500, entries 1; dirty; on 2 Smartlink"
			},
			{
				"career | gear, with a weapon",
				"carried gear Grenade: Flash, weapon Grenade: Flash, Nuyen 999970, entries 1; dirty; on "
				+ "Grenade: Flash"
			},
			{
				"career | implant gear",
				"Commlink gear Meta Link, Commlink (Headware, Standard, ESS 0.2, cost 2100), Nuyen "
				+ "999900, entries 1; dirty; on Commlink"
			},
			{
				"career | implant gear, add more",
				"Commlink gear Meta Link, Commlink gear Meta Link (2), Commlink (Headware, Standard, ESS "
				+ "0.2, cost 2200), Nuyen 999800, entries 2; dirty; on Commlink"
			},
			{ "career | implant gear, dialog cancelled", "; clean; on Commlink" },
			{
				"career | implant gear, gear selected",
				"; clean; on Meta Link; 'Select Cyberware' [OK] [You must first select a piece of "
				+ "Cyberware to add a plugin to.] -> OK"
			},
			{
				"career | implant gear, group selected",
				"; clean; on Selected Cyberware; 'Select Cyberware' [OK] [You must first select a piece "
				+ "of Cyberware to add a plugin to.] -> OK"
			},
			{
				"career | implant gear, implant takes none",
				"; clean; on Cybereyes Basic System (Rating 1); 'Cannot Add Gear' [OK] [Gear cannot be "
				+ "added to this piece of Cyberware.] -> OK"
			},
			{
				"career | implant gear, no Nuyen, add more",
				"; clean; on Commlink; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | implant gear, nothing selected",
				"; clean; on Selected Cyberware; 'Select Cyberware' [OK] [You must first select a piece "
				+ "of Cyberware to add a plugin to.] -> OK"
			},
			{
				"career | implant plugin",
				"plugin of Meta Link Smartlink, Commlink (Headware, Standard, ESS 0.2, cost 2500), bonus "
				+ "Gear Smartlink (2), Nuyen 999500, entries 1; dirty; on Meta Link"
			},
			{
				"career | implant plugin, add more",
				"plugin of Meta Link Low Light, plugin of Meta Link Low Light (2), Commlink (Headware, "
				+ "Standard, ESS 0.2, cost 2200), Nuyen 999800, entries 2; dirty; on Meta Link"
			},
			{
				"career | implant plugin, implant selected",
				"; clean; on Commlink; 'Select Gear' [OK] [You must first select a piece of Gear to "
				+ "modify.] -> OK"
			},
			{
				"career | implant plugin, no Nuyen, add more",
				"; clean; on Meta Link; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | implant plugin, nothing selected",
				"; clean; on Selected Cyberware; 'Select Gear' [OK] [You must first select a piece of "
				+ "Gear to modify.] -> OK"
			},
			{
				"career | implant plugin, with a weapon",
				"plugin of Meta Link Stun Gas Deployment, Commlink (Headware, Standard, ESS 0.2, cost "
				+ "2050), weapon Commlink: Stun Gas Deployment, Nuyen 999950, entries 1; dirty; on Meta "
				+ "Link"
			},
			{
				"career | more",
				"carried gear Ammo: Regular Ammo (Blades) x20, Nuyen 999980, entries 1; dirty; on 20 "
				+ "Ammo: Regular Ammo (Blades)"
			},
			{
				"career | more, inside other gear",
				"plugin of Meta Link Ammo: Regular Ammo (Blades) x20, Nuyen 999980, entries 1; dirty; on "
				+ "20 Ammo: Regular Ammo (Blades)"
			},
			{
				"career | more, inside other gear, not stacked",
				"plugin of Meta Link Ammo: Regular Ammo (Blades) x10 (2), Nuyen 999980, entries 1; "
				+ "dirty; on 10 Ammo: Regular Ammo (Blades)"
			},
			{
				"career | more, no Nuyen, add more",
				"; clean; on 10 Ammo: Regular Ammo (Blades); 'Not Enough Nuyen' [OK] [You do not have "
				+ "enough Nuyen for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough "
				+ "Nuyen for this expense.] -> OK"
			},
			{
				"career | more, not stacked",
				"carried gear Ammo: Regular Ammo (Blades) x10 (2), Nuyen 999980, entries 1; dirty; on 10 "
				+ "Ammo: Regular Ammo (Blades)"
			},
			{
				"career | more, of another kind",
				"carried gear Ammo: Gel Rounds (Blades) x10, Nuyen 999970, entries 1; dirty; on 10 Ammo: "
				+ "Gel Rounds (Blades)"
			},
			{
				"career | mounted gear",
				"Smartgun System, External gear Smartlink, Nuyen 999500, entries 1; dirty; on Smartgun "
				+ "System, External"
			},
			{
				"career | mounted gear, accessory takes none",
				"; clean; on Silencer; 'Cannot Add Gear' [OK] [Gear cannot be added to this Weapon "
				+ "Accessory.] -> OK"
			},
			{
				"career | mounted gear, add more",
				"Smartgun System, External gear Low Light, Smartgun System, External gear Low Light (2), "
				+ "Nuyen 999800, entries 2; dirty; on Smartgun System, External"
			},
			{
				"career | mounted gear, no Nuyen, add more",
				"; clean; on Smartgun System, External; 'Not Enough Nuyen' [OK] [You do not have enough "
				+ "Nuyen for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen "
				+ "for this expense.] -> OK"
			},
			{
				"career | mounted gear, nothing selected",
				"; clean; on Selected Vehicles; 'Cannot Add Gear' [OK] [Gear cannot be added to this "
				+ "Weapon Accessory.] -> OK"
			},
			{
				"career | mounted plugin",
				"plugin of Low Light Smartlink, Nuyen 999500, entries 1; dirty; on Low Light"
			},
			{
				"career | mounted plugin, accessory selected",
				"; clean; on Smartgun System, External; 'Select Gear' [OK] [You must first select a "
				+ "piece of Gear to modify.] -> OK"
			},
			{
				"career | mounted plugin, add more",
				"plugin of Low Light Low Light, plugin of Low Light Low Light (2), Nuyen 999800, entries "
				+ "2; dirty; on Low Light"
			},
			{
				"career | mounted plugin, nothing selected",
				"; clean; on Selected Vehicles; 'Select Gear' [OK] [You must first select a piece of "
				+ "Gear to modify.] -> OK"
			},
			{
				"career | nexus",
				"carried gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3), Nuyen 999025, entries 1; dirty; on Nexus (Processor "
				+ "10)"
			},
			{ "career | nexus, dialog cancelled", "; clean; on " },
			{
				"career | nexus, no Nuyen",
				"; clean; on ; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this expense.] "
				+ "-> OK"
			},
			{
				"career | plugin",
				"plugin of Glasses Smartlink, bonus Gear Smartlink (2), Nuyen 999500, entries 1; dirty; "
				+ "on Glasses (Rating 1)"
			},
			{
				"career | plugin priced by its holder",
				"plugin of Cascading Unrestricted Agent, Nuyen 999900, entries 1; dirty; on Cascading "
				+ "(Rating 1)"
			},
			{
				"career | plugin, add more",
				"plugin of Meta Link Smartlink, plugin of Meta Link Smartlink (2), bonus Gear Smartlink "
				+ "(2), bonus Gear Smartlink (3), Nuyen 999000, entries 2; dirty; on Meta Link"
			},
			{
				"career | plugin, group selected",
				"; clean; on Selected Gear; 'Select Gear' [OK] [You must first select a piece of Gear to "
				+ "add a plugin to.] -> OK"
			},
			{
				"career | plugin, no Nuyen, add more",
				"; clean; on Glasses (Rating 1); 'Not Enough Nuyen' [OK] [You do not have enough Nuyen "
				+ "for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK"
			},
			{
				"career | plugin, no room, add more",
				"; clean; on Smartlink; 'Capacity Reached' [OK] [This item has reached its Capacity "
				+ "limit.] -> OK, 'Capacity Reached' [OK] [This item has reached its Capacity limit.] -> OK"
			},
			{
				"career | plugin, no room, not enforced",
				"plugin of Smartlink Smartlink, bonus Gear Smartlink (3), Nuyen 999500, entries 1; "
				+ "dirty; on Smartlink"
			},
			{
				"career | plugin, nothing selected",
				"; clean; on ; 'Select Gear' [OK] [You must first select a piece of Gear to add a plugin "
				+ "to.] -> OK"
			},
			{
				"career | plugin, overfull",
				"; clean; on Glasses (Rating 1); 'Capacity Reached' [OK] [This item has reached its "
				+ "Capacity limit.] -> OK"
			},
			{
				"career | plugin, the same is carried",
				"plugin of Glasses Smartlink, bonus Gear Smartlink (3), Nuyen 999500, entries 1; dirty; "
				+ "on Glasses (Rating 1)"
			},
			{
				"career | plugin, with a weapon",
				"plugin of Meta Link Stun Gas Deployment, weapon Commlink: Stun Gas Deployment, Nuyen "
				+ "999950, entries 1; dirty; on Meta Link"
			},
			{
				"career | vehicle gear",
				"vehicle gear Meta Link, Nuyen 999900, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | vehicle gear, add more",
				"vehicle gear Glasses, vehicle gear Glasses (2), Nuyen 999950, entries 2; dirty; on Ford "
				+ "LEBD-1 (Medium)"
			},
			{ "career | vehicle gear, dialog cancelled", "; clean; on Ford LEBD-1 (Medium)" },
			{
				"career | vehicle gear, group selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a Vehicle "
				+ "to add Gear to.] -> OK"
			},
			{
				"career | vehicle gear, joins a stack",
				"vehicle gear Ammo: Regular Ammo (Blades) x20, Nuyen 999980, entries 1; dirty; on Ford "
				+ "LEBD-1 (Medium)"
			},
			{
				"career | vehicle gear, mod selected",
				"vehicle gear Meta Link, Nuyen 999900, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | vehicle gear, no Nuyen, add more",
				"; clean; on Ford LEBD-1 (Medium); 'Not Enough Nuyen' [OK] [You do not have enough Nuyen "
				+ "for this expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for "
				+ "this expense.] -> OK"
			},
			{
				"career | vehicle gear, nothing selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a Vehicle "
				+ "to add Gear to.] -> OK"
			},
			{
				"career | vehicle gear, part of a weapon selected",
				"vehicle gear Meta Link, Nuyen 999900, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | vehicle gear, sensor",
				"vehicle gear Vehicle Sensor, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | vehicle gear, weapon selected",
				"vehicle gear Meta Link, Nuyen 999900, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | vehicle gear, with a bonus",
				"vehicle gear Tool Shop (Test), Nuyen 995000, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | vehicle gear, with a weapon",
				"vehicle gear Grenade: Flash, Nuyen 999970, entries 1; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"career | vehicle nexus",
				"vehicle gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3), Nuyen 999025, entries 1; dirty; on Ford LEBD-1 "
				+ "(Medium)"
			},
			{
				"career | vehicle nexus, group selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a Vehicle "
				+ "to add Gear to.] -> OK"
			},
			{
				"career | vehicle nexus, mod selected",
				"vehicle gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3), Nuyen 999025, entries 1; dirty; on Ford LEBD-1 "
				+ "(Medium)"
			},
			{
				"career | vehicle nexus, no Nuyen",
				"; clean; on Ford LEBD-1 (Medium); 'Not Enough Nuyen' [OK] [You do not have enough Nuyen "
				+ "for this expense.] -> OK"
			},
			{
				"career | vehicle nexus, nothing selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a Vehicle "
				+ "to add Gear to.] -> OK"
			},
			{
				"career | vehicle nexus, weapon selected",
				"vehicle gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3), Nuyen 999025, entries 1; dirty; on Ford LEBD-1 "
				+ "(Medium)"
			},
			{
				"career | vehicle plugin",
				"plugin of Meta Link Smartlink, Nuyen 999500, entries 1; dirty; on Meta Link"
			},
			{
				"career | vehicle plugin, add more",
				"plugin of Meta Link Low Light, plugin of Meta Link Low Light (2), Nuyen 999800, entries "
				+ "2; dirty; on Meta Link"
			},
			{
				"career | vehicle plugin, no Nuyen, add more",
				"; clean; on Meta Link; 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK, 'Not Enough Nuyen' [OK] [You do not have enough Nuyen for this "
				+ "expense.] -> OK"
			},
			{
				"career | vehicle plugin, nothing selected",
				"; clean; on Selected Vehicles; 'Select Vehicle Gear' [OK] [You must first select a "
				+ "piece of Gear to modify.] -> OK"
			},
			{
				"career | vehicle plugin, plugin of a plugin selected",
				"plugin of Low Light Low Light (2), Nuyen 999900, entries 1; dirty; on Low Light"
			},
			{
				"career | vehicle plugin, vehicle selected",
				"; clean; on Ford LEBD-1 (Medium); 'Select Vehicle Gear' [OK] [You must first select a "
				+ "piece of Gear to modify.] -> OK"
			},
			{
				"creation | accessory gear",
				"Smartgun System, External gear Smartlink, bonus Gear Smartlink; dirty; on Smartgun "
				+ "System, External"
			},
			{
				"creation | accessory gear, accessory takes none",
				"; clean; on Silencer; 'Cannot Add Gear' [OK] [Gear cannot be added to this Weapon "
				+ "Accessory.] -> OK"
			},
			{
				"creation | accessory gear, add more",
				"Smartgun System, External gear Low Light, Smartgun System, External gear Low Light (2); "
				+ "dirty; on Smartgun System, External"
			},
			{ "creation | accessory gear, dialog cancelled", "; clean; on Smartgun System, External" },
			{
				"creation | accessory gear, group selected",
				"; clean; on Selected Weapons; 'Cannot Add Gear' [OK] [Gear cannot be added to this "
				+ "Weapon Accessory.] -> OK"
			},
			{
				"creation | accessory gear, no Nuyen, add more",
				"Smartgun System, External gear Smartlink, Smartgun System, External gear Smartlink (2), "
				+ "bonus Gear Smartlink, bonus Gear Smartlink (2); dirty; on Smartgun System, External"
			},
			{
				"creation | accessory gear, nothing selected",
				"; clean; on ; 'Cannot Add Gear' [OK] [Gear cannot be added to this Weapon Accessory.] "
				+ "-> OK"
			},
			{
				"creation | accessory plugin",
				"plugin of Low Light Smartlink, bonus Gear Smartlink; dirty; on Low Light"
			},
			{
				"creation | accessory plugin, accessory selected",
				"; clean; on Smartgun System, External; 'Select Gear' [OK] [You must first select a "
				+ "piece of Gear to modify.] -> OK"
			},
			{
				"creation | accessory plugin, add more",
				"plugin of Low Light Low Light, plugin of Low Light Low Light (2); dirty; on Low Light"
			},
			{
				"creation | accessory plugin, nothing selected",
				"; clean; on ; 'Select Gear' [OK] [You must first select a piece of Gear to modify.] -> "
				+ "OK"
			},
			{
				"creation | accessory plugin, with a weapon",
				"weapon Grenade: Flash, plugin of Low Light Grenade: Flash; dirty; on Low Light"
			},
			{
				"creation | armor gear",
				"gear Smartlink, bonus Gear Smartlink; dirty; on Light Military Armor"
			},
			{
				"creation | armor gear, add more",
				"gear Low Light, gear Low Light (2); dirty; on Light Military Armor"
			},
			{ "creation | armor gear, dialog cancelled", "; clean; on Light Military Armor" },
			{
				"creation | armor gear, group selected",
				"; clean; on Selected Armor; 'Select Armor' [OK] [You must first select a piece of Armor "
				+ "to modify.] -> OK"
			},
			{
				"creation | armor gear, no Nuyen, add more",
				"gear Smartlink, gear Smartlink (2), bonus Gear Smartlink, bonus Gear Smartlink (2); "
				+ "dirty; on Light Military Armor"
			},
			{
				"creation | armor gear, no room, add more",
				"gear Smartlink, gear Smartlink (2), bonus Gear Smartlink, bonus Gear Smartlink (2); "
				+ "dirty; on Light Military Armor"
			},
			{
				"creation | armor gear, nothing selected",
				"; clean; on ; 'Select Armor' [OK] [You must first select a piece of Armor to modify.] "
				+ "-> OK"
			},
			{
				"creation | armor gear, overfull",
				"gear Smartlink, bonus Gear Smartlink; dirty; on Light Military Armor"
			},
			{ "creation | armor plugin", "plugin of Meta Link Low Light; dirty; on Meta Link" },
			{
				"creation | armor plugin, add more",
				"plugin of Meta Link Low Light, plugin of Meta Link Low Light (2); dirty; on Meta Link"
			},
			{
				"creation | armor plugin, armor selected",
				"; clean; on Light Military Armor; 'Select Armor' [OK] [You must first select a piece of "
				+ "Armor to modify.] -> OK"
			},
			{
				"creation | armor plugin, joins the carried stack",
				"carried gear Grenade: Flash x2; dirty; on Meta Link"
			},
			{
				"creation | armor plugin, no Nuyen, add more",
				"plugin of Meta Link Smartlink, plugin of Meta Link Smartlink (2), bonus Gear Smartlink, "
				+ "bonus Gear Smartlink (2); dirty; on Meta Link"
			},
			{ "creation | armor plugin, no room", "plugin of Smartlink Low Light; dirty; on Smartlink" },
			{
				"creation | armor plugin, nothing selected",
				"; clean; on ; 'Select Armor' [OK] [You must first select a piece of Armor to modify.] "
				+ "-> OK"
			},
			{
				"creation | armor plugin, with a weapon",
				"plugin of Meta Link Stun Gas Deployment, weapon Commlink: Stun Gas Deployment; dirty; "
				+ "on Meta Link"
			},
			{ "creation | gear", "carried gear Glasses; dirty; on Glasses (Rating 1)" },
			{
				"creation | gear, add more",
				"carried gear Glasses, carried gear Glasses (2); dirty; on Glasses (Rating 1)"
			},
			{
				"creation | gear, choice cancelled, add more",
				"; clean; on ; 'Select a Value' [Cancel] [Enter a value for Knowsoft.] [OK] -> WM_CLOSE"
			},
			{ "creation | gear, dialog cancelled", "; clean; on " },
			{ "creation | gear, first commlink", "carried gear Meta Link active; dirty; on Meta Link" },
			{
				"creation | gear, no Nuyen, add more",
				"carried gear Smartlink, carried gear Smartlink (2), bonus Gear Smartlink, bonus Gear "
				+ "Smartlink (2); dirty; on Smartlink"
			},
			{
				"creation | gear, the same is carried",
				"carried gear Grenade: Flash (2), weapon Grenade: Flash (2); dirty; on Grenade: Flash"
			},
			{
				"creation | gear, the same is carried without a node",
				"carried gear Grenade: Flash (2), weapon Grenade: Flash (2); dirty; on Grenade: Flash"
			},
			{
				"creation | gear, the same is carried, not stacked",
				"carried gear Grenade: Flash (2), weapon Grenade: Flash (2); dirty; on Grenade: Flash"
			},
			{
				"creation | gear, the same with a bonus is carried",
				"carried gear Smartlink (2), bonus Gear Smartlink (2); dirty; on Smartlink"
			},
			{
				"creation | gear, with a weapon",
				"carried gear Grenade: Flash, weapon Grenade: Flash; dirty; on Grenade: Flash"
			},
			{
				"creation | implant gear",
				"Commlink gear Meta Link, Commlink (Headware, Standard, ESS 0.40, cost 100); dirty; on "
				+ "Commlink"
			},
			{
				"creation | implant gear, add more",
				"Commlink gear Meta Link, Commlink gear Meta Link (2), Commlink (Headware, Standard, ESS "
				+ "0.40, cost 200); dirty; on Commlink"
			},
			{ "creation | implant gear, dialog cancelled", "; clean; on Commlink" },
			{
				"creation | implant gear, gear selected",
				"; clean; on Meta Link; 'Select Cyberware' [OK] [You must first select a piece of "
				+ "Cyberware to add a plugin to.] -> OK"
			},
			{
				"creation | implant gear, group selected",
				"; clean; on Selected Cyberware; 'Select Cyberware' [OK] [You must first select a piece "
				+ "of Cyberware to add a plugin to.] -> OK"
			},
			{
				"creation | implant gear, implant takes none",
				"; clean; on Cybereyes Basic System (Rating 1); 'Cannot Add Gear' [OK] [Gear cannot be "
				+ "added to this piece of Cyberware.] -> OK"
			},
			{
				"creation | implant gear, no Nuyen, add more",
				"Commlink gear Meta Link, Commlink gear Meta Link (2), Commlink (Headware, Standard, ESS "
				+ "0.40, cost 200); dirty; on Commlink"
			},
			{
				"creation | implant gear, nothing selected",
				"; clean; on Selected Cyberware; 'Select Cyberware' [OK] [You must first select a piece "
				+ "of Cyberware to add a plugin to.] -> OK"
			},
			{
				"creation | implant plugin",
				"plugin of Meta Link Smartlink, Commlink (Headware, Standard, ESS 0.40, cost 500), bonus "
				+ "Gear Smartlink; dirty; on Meta Link"
			},
			{
				"creation | implant plugin, add more",
				"plugin of Meta Link Low Light, plugin of Meta Link Low Light (2), Commlink (Headware, "
				+ "Standard, ESS 0.40, cost 200); dirty; on Meta Link"
			},
			{
				"creation | implant plugin, implant selected",
				"; clean; on Commlink; 'Select Gear' [OK] [You must first select a piece of Gear to "
				+ "modify.] -> OK"
			},
			{
				"creation | implant plugin, no Nuyen, add more",
				"plugin of Meta Link Smartlink, plugin of Meta Link Smartlink (2), Commlink (Headware, "
				+ "Standard, ESS 0.40, cost 1000), bonus Gear Smartlink, bonus Gear Smartlink (2); dirty; "
				+ "on Meta Link"
			},
			{
				"creation | implant plugin, nothing selected",
				"; clean; on Selected Cyberware; 'Select Gear' [OK] [You must first select a piece of "
				+ "Gear to modify.] -> OK"
			},
			{
				"creation | implant plugin, with a weapon",
				"plugin of Meta Link Stun Gas Deployment, Commlink (Headware, Standard, ESS 0.40, cost "
				+ "50), weapon Commlink: Stun Gas Deployment; dirty; on Meta Link"
			},
			{
				"creation | mounted gear",
				"Smartgun System, External gear Smartlink; dirty; on Smartgun System, External"
			},
			{
				"creation | mounted gear, accessory takes none",
				"; clean; on Silencer; 'Cannot Add Gear' [OK] [Gear cannot be added to this Weapon "
				+ "Accessory.] -> OK"
			},
			{
				"creation | mounted gear, add more",
				"Smartgun System, External gear Low Light, Smartgun System, External gear Low Light (2); "
				+ "dirty; on Smartgun System, External"
			},
			{
				"creation | mounted gear, no Nuyen, add more",
				"Smartgun System, External gear Smartlink, Smartgun System, External gear Smartlink (2); "
				+ "dirty; on Smartgun System, External"
			},
			{
				"creation | mounted gear, nothing selected",
				"; clean; on Selected Vehicles; 'Cannot Add Gear' [OK] [Gear cannot be added to this "
				+ "Weapon Accessory.] -> OK"
			},
			{ "creation | mounted plugin", "plugin of Low Light Smartlink; dirty; on Low Light" },
			{
				"creation | mounted plugin, accessory selected",
				"; clean; on Smartgun System, External; 'Select Gear' [OK] [You must first select a "
				+ "piece of Gear to modify.] -> OK"
			},
			{
				"creation | mounted plugin, add more",
				"plugin of Low Light Low Light, plugin of Low Light Low Light (2); dirty; on Low Light"
			},
			{
				"creation | mounted plugin, nothing selected",
				"; clean; on Selected Vehicles; 'Select Gear' [OK] [You must first select a piece of "
				+ "Gear to modify.] -> OK"
			},
			{
				"creation | nexus",
				"carried gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3); dirty; on Nexus (Processor 10)"
			},
			{ "creation | nexus, dialog cancelled", "; clean; on " },
			{
				"creation | nexus, no Nuyen",
				"carried gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3); dirty; on Nexus (Processor 10)"
			},
			{
				"creation | plugin",
				"plugin of Glasses Smartlink, bonus Gear Smartlink; dirty; on Glasses (Rating 1)"
			},
			{
				"creation | plugin priced by its holder",
				"plugin of Cascading Unrestricted Agent; dirty; on Cascading (Rating 1)"
			},
			{
				"creation | plugin, add more",
				"plugin of Meta Link Smartlink, plugin of Meta Link Smartlink (2), bonus Gear Smartlink, "
				+ "bonus Gear Smartlink (2); dirty; on Meta Link"
			},
			{
				"creation | plugin, group selected",
				"; clean; on Selected Gear; 'Select Gear' [OK] [You must first select a piece of Gear to "
				+ "add a plugin to.] -> OK"
			},
			{
				"creation | plugin, no Nuyen, add more",
				"plugin of Glasses Smartlink, plugin of Glasses Smartlink (2), bonus Gear Smartlink, "
				+ "bonus Gear Smartlink (2); dirty; on Glasses (Rating 1)"
			},
			{
				"creation | plugin, no room, add more",
				"plugin of Smartlink Smartlink, plugin of Smartlink Smartlink (2), bonus Gear Smartlink "
				+ "(2), bonus Gear Smartlink (3); dirty; on Smartlink"
			},
			{
				"creation | plugin, no room, not enforced",
				"plugin of Smartlink Smartlink, bonus Gear Smartlink (2); dirty; on Smartlink"
			},
			{
				"creation | plugin, nothing selected",
				"; clean; on ; 'Select Gear' [OK] [You must first select a piece of Gear to add a plugin "
				+ "to.] -> OK"
			},
			{
				"creation | plugin, overfull",
				"plugin of Glasses Smartlink, bonus Gear Smartlink; dirty; on Glasses (Rating 1)"
			},
			{
				"creation | plugin, the same is carried",
				"plugin of Glasses Smartlink, bonus Gear Smartlink (2); dirty; on Glasses (Rating 1)"
			},
			{
				"creation | plugin, with a weapon",
				"plugin of Meta Link Stun Gas Deployment, weapon Commlink: Stun Gas Deployment; dirty; "
				+ "on Meta Link"
			},
			{ "creation | vehicle gear", "vehicle gear Meta Link; dirty; on Ford LEBD-1 (Medium)" },
			{
				"creation | vehicle gear, add more",
				"vehicle gear Glasses, vehicle gear Glasses (2); dirty; on Ford LEBD-1 (Medium)"
			},
			{ "creation | vehicle gear, dialog cancelled", "; clean; on Ford LEBD-1 (Medium)" },
			{
				"creation | vehicle gear, group selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a Vehicle "
				+ "to add Gear to.] -> OK"
			},
			{
				"creation | vehicle gear, joins a stack",
				"vehicle gear Ammo: Regular Ammo (Blades) x20; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle gear, mod selected",
				"vehicle gear Meta Link; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle gear, no Nuyen, add more",
				"vehicle gear Meta Link, vehicle gear Meta Link (2); dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle gear, nothing selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a Vehicle "
				+ "to add Gear to.] -> OK"
			},
			{
				"creation | vehicle gear, part of a weapon selected",
				"vehicle gear Meta Link; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle gear, sensor",
				"vehicle gear Vehicle Sensor; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle gear, weapon selected",
				"vehicle gear Meta Link; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle gear, with a bonus",
				"vehicle gear Tool Shop (Test); dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle gear, with a weapon",
				"vehicle gear Grenade: Flash; dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle nexus",
				"vehicle gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3); dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle nexus, group selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a Vehicle "
				+ "to add Gear to.] -> OK"
			},
			{
				"creation | vehicle nexus, mod selected",
				"vehicle gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3); dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle nexus, no Nuyen",
				"vehicle gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3); dirty; on Ford LEBD-1 (Medium)"
			},
			{
				"creation | vehicle nexus, nothing selected",
				"; clean; on Selected Vehicles; 'Select Vehicle' [OK] [You must first select a Vehicle "
				+ "to add Gear to.] -> OK"
			},
			{
				"creation | vehicle nexus, weapon selected",
				"vehicle gear Nexus (Processor 10), plugin of Nexus (Processor 10) Response (Rating 1), "
				+ "plugin of Nexus (Processor 10) Signal (Rating 3), plugin of Nexus (Processor 10) System "
				+ "(Rating 1), plugin of Nexus (Processor 10) Firewall (Rating 1), plugin of Nexus "
				+ "(Processor 10) Persona Limit (3); dirty; on Ford LEBD-1 (Medium)"
			},
			{ "creation | vehicle plugin", "plugin of Meta Link Smartlink; dirty; on Meta Link" },
			{
				"creation | vehicle plugin, add more",
				"plugin of Meta Link Low Light, plugin of Meta Link Low Light (2); dirty; on Meta Link"
			},
			{
				"creation | vehicle plugin, no Nuyen, add more",
				"plugin of Meta Link Smartlink, plugin of Meta Link Smartlink (2); dirty; on Meta Link"
			},
			{
				"creation | vehicle plugin, nothing selected",
				"; clean; on Selected Vehicles; 'Select Vehicle Gear' [OK] [You must first select a "
				+ "piece of Gear to modify.] -> OK"
			},
			{
				"creation | vehicle plugin, plugin of a plugin selected",
				"plugin of Low Light Low Light (2); dirty; on Low Light"
			},
			{
				"creation | vehicle plugin, vehicle selected",
				"; clean; on Ford LEBD-1 (Medium); 'Select Vehicle Gear' [OK] [You must first select a "
				+ "piece of Gear to modify.] -> OK"
			},
		};

		private static readonly string[] Glasses = { "Vision Enhancers", "Glasses" };
		private static readonly string[] Smartlink = { "Vision Enhancements", "Smartlink" };
		internal static readonly string[] LowLight = { "Vision Enhancements", "Low Light" };
		internal static readonly string[] MetaLink = { "Commlink", "Meta Link" };
		private static readonly string[] StunGas = { "Commlink Option", "Stun Gas Deployment" };
		private static readonly string[] Ammo = { "Ammunition", "Ammo: Regular Ammo" };
		private static readonly string[] Flash = { "Ammunition", "Grenade: Flash" };
		private static readonly string[] Knowsoft = { "Skillsofts", "Knowsoft" };
		private static readonly string[] Agent = { "Mook", "Unrestricted Agent" };
		private static readonly string[] Autosoft = { "Autosofts, Agent", "Cascading" };

		private static readonly Dictionary<string, Func<Addition>> Cases = new Dictionary<string, Func<Addition>>
		{
			{ "gear", () => Item(AddGear, Glasses, null) },
			{ "gear, add more", () => With(Item(AddGear, Glasses, null), Twice) },
			{ "gear, no Nuyen, add more", () => With(Item(AddGear, Smartlink, null), Poor + Twice) },
			{ "gear, dialog cancelled", () => With(Item(AddGear, Glasses, null), Cancelled) },
			{ "gear, choice cancelled, add more", () => With(Item(AddGear, Knowsoft, null), CancelledChoice + Twice) },
			{ "gear, first commlink", () => Item(AddGear, MetaLink, null) },
			{ "gear, with a weapon", () => Item(AddGear, Flash, null) },
			{ "gear, the same is carried", () => Item(AddGear, Flash, Carried(Flash)) },
			{ "gear, the same is carried without a node", () => Item(AddGear, Flash, Then(Carried(Flash), Hidden)) },
			{ "gear, the same with a bonus is carried", () => Item(AddGear, Smartlink, Carried(Smartlink)) },
			{ "gear, the same is carried, not stacked", () => With(Item(AddGear, Flash, Carried(Flash)), Unstacked) },
			{ "plugin", () => Item(AddPlugin, Smartlink, Carried(Glasses)) },
			{ "plugin, add more", () => With(Item(AddPlugin, Smartlink, Carried(MetaLink)), Twice + Lax) },
			{ "plugin, no Nuyen, add more", () => With(Item(AddPlugin, Smartlink, Carried(Glasses)), Poor + Twice) },
			{ "plugin, no room, add more", () => With(Item(AddPlugin, Smartlink, Carried(Smartlink)), Twice) },
			{ "plugin, no room, not enforced", () => With(Item(AddPlugin, Smartlink, Carried(Smartlink)), Lax) },
			{ "plugin, overfull", () => Item(AddPlugin, Smartlink, Then(Carried(Glasses), Overfill)) },
			{ "plugin, with a weapon", () => Item(AddPlugin, StunGas, Carried(MetaLink)) },
			{ "plugin, the same is carried", () => Item(AddPlugin, Smartlink, Then(Carried(Smartlink), Carried(Glasses))) },
			{ "plugin priced by its holder", () => With(Item(AddPlugin, Agent, Carried(Autosoft)), Lax) },
			{ "plugin, group selected", () => Item(AddPlugin, Smartlink, Group("treGear")) },
			{ "plugin, nothing selected", () => Item(AddPlugin, Smartlink, Nothing("treGear")) },
			{ "armor gear", () => Item(AddArmorGear, Smartlink, Armor) },
			{ "armor gear, add more", () => With(Item(AddArmorGear, LowLight, Armor), Twice) },
			{ "armor gear, no Nuyen, add more", () => With(Item(AddArmorGear, Smartlink, Armor), Poor + Twice) },
			{ "armor gear, dialog cancelled", () => With(Item(AddArmorGear, Smartlink, Armor), Cancelled) },
			{ "armor gear, no room, add more", () => With(Item(AddArmorGear, Smartlink, Then(Armor, FullArmor)), Twice) },
			{ "armor gear, overfull", () => Item(AddArmorGear, Smartlink, Then(Armor, FullArmor, FullArmor)) },
			{ "armor gear, group selected", () => Item(AddArmorGear, Smartlink, Group("treArmor")) },
			{ "armor gear, nothing selected", () => Item(AddArmorGear, Smartlink, Nothing("treArmor")) },
			{ "armor plugin", () => Item(AddArmorPlugin, LowLight, InArmor(MetaLink)) },
			{ "armor plugin, add more", () => With(Item(AddArmorPlugin, LowLight, InArmor(MetaLink)), Twice + Lax) },
			{ "armor plugin, no Nuyen, add more", () => With(Item(AddArmorPlugin, Smartlink, InArmor(MetaLink)), Poor + Twice) },
			{ "armor plugin, no room", () => Item(AddArmorPlugin, LowLight, InArmor(Smartlink)) },
			{ "armor plugin, with a weapon", () => Item(AddArmorPlugin, StunGas, InArmor(MetaLink)) },
			{ "armor plugin, joins the carried stack", () => Item(AddArmorPlugin, Flash, Then(Carried(Flash), InArmor(MetaLink))) },
			{ "armor plugin, armor selected", () => Item(AddArmorPlugin, LowLight, Armor) },
			{ "armor plugin, nothing selected", () => Item(AddArmorPlugin, LowLight, Nothing("treArmor")) },
			{ "implant gear", () => Item(AddImplantGear, MetaLink, Implant) },
			{ "implant gear, add more", () => With(Item(AddImplantGear, MetaLink, Implant), Twice) },
			{ "implant gear, no Nuyen, add more", () => With(Item(AddImplantGear, MetaLink, Implant), Poor + Twice) },
			{ "implant gear, dialog cancelled", () => With(Item(AddImplantGear, MetaLink, Implant), Cancelled) },
			{ "implant gear, implant takes none", () => Item(AddImplantGear, MetaLink, Eyes) },
			{ "implant gear, gear selected", () => Item(AddImplantGear, MetaLink, InImplant(MetaLink)) },
			{ "implant gear, group selected", () => Item(AddImplantGear, MetaLink, Group("treCyberware")) },
			{ "implant gear, nothing selected", () => Item(AddImplantGear, MetaLink, Nothing("treCyberware")) },
			{ "implant plugin", () => Item(AddImplantPlugin, Smartlink, InImplant(MetaLink)) },
			{ "implant plugin, add more", () => With(Item(AddImplantPlugin, LowLight, InImplant(MetaLink)), Twice) },
			{ "implant plugin, no Nuyen, add more", () => With(Item(AddImplantPlugin, Smartlink, InImplant(MetaLink)), Poor + Twice) },
			{ "implant plugin, with a weapon", () => Item(AddImplantPlugin, StunGas, InImplant(MetaLink)) },
			{ "implant plugin, implant selected", () => Item(AddImplantPlugin, LowLight, Implant) },
			{ "implant plugin, nothing selected", () => Item(AddImplantPlugin, LowLight, Nothing("treCyberware")) },
			{ "accessory gear", () => Item(AddAccessoryGear, Smartlink, Smartgun) },
			{ "accessory gear, add more", () => With(Item(AddAccessoryGear, LowLight, Smartgun), Twice) },
			{ "accessory gear, no Nuyen, add more", () => With(Item(AddAccessoryGear, Smartlink, Smartgun), Poor + Twice) },
			{ "accessory gear, dialog cancelled", () => With(Item(AddAccessoryGear, Smartlink, Smartgun), Cancelled) },
			{ "accessory gear, accessory takes none", () => Item(AddAccessoryGear, Smartlink, Scope("Silencer")) },
			{ "accessory gear, group selected", () => Item(AddAccessoryGear, Smartlink, Group("treWeapons")) },
			{ "accessory gear, nothing selected", () => Item(AddAccessoryGear, Smartlink, Nothing("treWeapons")) },
			{ "accessory plugin", () => Item(AddAccessoryPlugin, Smartlink, InAccessory(LowLight)) },
			{ "accessory plugin, add more", () => With(Item(AddAccessoryPlugin, LowLight, InAccessory(LowLight)), Twice) },
			{ "accessory plugin, with a weapon", () => Item(AddAccessoryPlugin, Flash, InAccessory(LowLight)) },
			{ "accessory plugin, accessory selected", () => Item(AddAccessoryPlugin, LowLight, Smartgun) },
			{ "accessory plugin, nothing selected", () => Item(AddAccessoryPlugin, LowLight, Nothing("treWeapons")) },
			{ "vehicle gear", () => Item(AddVehicleGear, MetaLink, Drone) },
			{ "vehicle gear, add more", () => With(Item(AddVehicleGear, Glasses, Drone), Twice) },
			{ "vehicle gear, no Nuyen, add more", () => With(Item(AddVehicleGear, MetaLink, Drone), Poor + Twice) },
			{ "vehicle gear, dialog cancelled", () => With(Item(AddVehicleGear, MetaLink, Drone), Cancelled) },
			{ "vehicle gear, sensor", () => Item(AddVehicleGear, new[] { "Sensors", "Vehicle Sensor" }, Drone) },
			{ "vehicle gear, with a bonus", () => Item(AddVehicleGear, new[] { "Tools", "Tool Shop" }, Drone) },
			{ "vehicle gear, with a weapon", () => Item(AddVehicleGear, Flash, Drone) },
			{ "vehicle gear, joins a stack", () => Item(AddVehicleGear, Ammo, Then(Drone, (form, character) => Buy(form, AddVehicleGear, PickFree(Ammo)))) },
			{ "vehicle gear, mod selected", () => Item(AddVehicleGear, MetaLink, (form, character) => SelectMod(form, character, "Weapon Mount")) },
			{ "vehicle gear, weapon selected", () => Item(AddVehicleGear, MetaLink, WeaponAdditionTests.MountedPistol()) },
			{ "vehicle gear, part of a weapon selected", () => Item(AddVehicleGear, MetaLink, WeaponAdditionTests.MountedPartSelected) },
			{ "vehicle gear, group selected", () => Item(AddVehicleGear, MetaLink, Group("treVehicles")) },
			{ "vehicle gear, nothing selected", () => Item(AddVehicleGear, MetaLink, Nothing("treVehicles")) },
			{ "vehicle plugin", () => Item(AddVehiclePlugin, Smartlink, InVehicle(MetaLink)) },
			{ "vehicle plugin, add more", () => With(Item(AddVehiclePlugin, LowLight, InVehicle(MetaLink)), Twice) },
			{ "vehicle plugin, no Nuyen, add more", () => With(Item(AddVehiclePlugin, Smartlink, InVehicle(MetaLink)), Poor + Twice) },
			{ "vehicle plugin, plugin of a plugin selected", () => Item(AddVehiclePlugin, LowLight, Then(InVehicle(MetaLink), Deeper, Deeper)) },
			{ "vehicle plugin, vehicle selected", () => Item(AddVehiclePlugin, LowLight, Drone) },
			{ "vehicle plugin, nothing selected", () => Item(AddVehiclePlugin, LowLight, Nothing("treVehicles")) },
			{ "mounted gear", () => Item(AddMountedGear, Smartlink, MountedSmartgun) },
			{ "mounted gear, add more", () => With(Item(AddMountedGear, LowLight, MountedSmartgun), Twice) },
			{ "mounted gear, no Nuyen, add more", () => With(Item(AddMountedGear, Smartlink, MountedSmartgun), Poor + Twice) },
			{ "mounted gear, accessory takes none", () => Item(AddMountedGear, Smartlink, MountedScope("Silencer")) },
			{ "mounted gear, nothing selected", () => Item(AddMountedGear, Smartlink, Nothing("treVehicles")) },
			{ "mounted plugin", () => Item(AddMountedPlugin, Smartlink, InMountedAccessory) },
			{ "mounted plugin, add more", () => With(Item(AddMountedPlugin, LowLight, InMountedAccessory), Twice) },
			{ "mounted plugin, accessory selected", () => Item(AddMountedPlugin, LowLight, MountedSmartgun) },
			{ "mounted plugin, nothing selected", () => Item(AddMountedPlugin, LowLight, Nothing("treVehicles")) },
			{ "nexus", () => Part(AddNexus, null, null) },
			{ "nexus, no Nuyen", () => With(Part(AddNexus, null, null), Poor) },
			{ "nexus, dialog cancelled", () => With(Part(AddNexus, null, null), Cancelled) },
			{ "vehicle nexus", () => Part(AddVehicleNexus, null, Drone) },
			{ "vehicle nexus, no Nuyen", () => With(Part(AddVehicleNexus, null, Drone), Poor) },
			{ "vehicle nexus, mod selected", () => Part(AddVehicleNexus, null, (form, character) => SelectMod(form, character, "Weapon Mount")) },
			{ "vehicle nexus, weapon selected", () => Part(AddVehicleNexus, null, WeaponAdditionTests.MountedPistol()) },
			{ "vehicle nexus, group selected", () => Part(AddVehicleNexus, null, Group("treVehicles")) },
			{ "vehicle nexus, nothing selected", () => Part(AddVehicleNexus, null, Nothing("treVehicles")) },
		};

		// Only career mode buys more of what the character has.
		private static readonly Dictionary<string, Func<Addition>> CareerCases = new Dictionary<string, Func<Addition>>
		{
			{ "more", () => Item(AddMore, Ammo, Carried(Ammo)) },
			{ "more, no Nuyen, add more", () => With(Item(AddMore, Ammo, Carried(Ammo)), Poor + Twice) },
			{ "more, not stacked", () => With(Item(AddMore, Ammo, Carried(Ammo)), Unstacked) },
			{ "more, of another kind", () => Item(AddMore, new[] { "Ammunition", "Ammo: Gel Rounds" }, Carried(Ammo)) },
			{ "more, inside other gear", () => Item(AddMore, Ammo, Then(Carried(MetaLink), Inside(Ammo))) },
			{ "more, inside other gear, not stacked", () => With(Item(AddMore, Ammo, Then(Carried(MetaLink), Inside(Ammo))), Unstacked) },
			{ "ammunition for a weapon", () => Item("cmdWeaponBuyAmmo_Click", Ammo, WeaponAdditionTests.Pistol()) },
			{ "ammunition for a weapon, other gear selected", () => Item("cmdWeaponBuyAmmo_Click", Ammo, Then(Carried(MetaLink), WeaponAdditionTests.Pistol())) },
			{ "ammunition for a weapon, joins its stack", () => With(Item("cmdWeaponBuyAmmo_Click", Ammo, WeaponAdditionTests.Pistol()), Twice) },
		};

		public static IEnumerable<object[]> Additions()
		{
			return (from fixture in new[] { Creation, Career }
				from part in Cases.Keys.Select(name => name.Split(',')[0]).Distinct()
				select new object[] { fixture, part })
				.Concat(CareerCases.Keys.Select(name => name.Split(',')[0]).Distinct().Select(part => new object[] { Career, part }));
		}

		[Theory]
		[MemberData(nameof(Additions))]
		public void AnAdditionInAForm(string fixture, string part)
		{
			AssertPart(fixture, part, Pinned, Cases.Concat(CareerCases).ToDictionary(pair => pair.Key, pair => pair.Value),
				addition => Add(fixture, addition));
		}

		private static readonly Dictionary<GearPlace, Func<Character, GearHolder>> Holders = new Dictionary<GearPlace, Func<Character, GearHolder>>
		{
			{ GearPlace.Carried, character => GearHolder.For(character) },
			{ GearPlace.Armor, character => GearHolder.For(new Armor(character)) },
			{ GearPlace.Implant, character => GearHolder.For(new Cyberware(character)) },
			{ GearPlace.Accessory, character => GearHolder.For(new WeaponAccessory(character), false) },
			{ GearPlace.VehicleAccessory, character => GearHolder.For(new WeaponAccessory(character), true) },
			{ GearPlace.Vehicle, character => GearHolder.For(new Vehicle(character)) },
		};

		[Theory]
		[InlineData(GearPlace.Implant, AdditionRefusal.ImplantTakesNoGear)]
		[InlineData(GearPlace.Accessory, AdditionRefusal.AccessoryTakesNoGear)]
		[InlineData(GearPlace.VehicleAccessory, AdditionRefusal.AccessoryTakesNoGear)]
		public void AHolderThatTakesNoGearGetsNone(GearPlace place, AdditionRefusal expected)
		{
			Character character = new Character { Created = true, Nuyen = 1000000 };

			Assert.Equal(expected, AdderFor(character).AddGear(OrderOf(Smartlink), Holders[place](character)).Refusal);

			Assert.Empty(character.Improvements);
			Assert.Empty(character.ExpenseEntries);
		}

		// The agent costs a fifth of its holder.
		[Theory]
		[InlineData(GearPlace.Carried)]
		[InlineData(GearPlace.Armor)]
		[InlineData(GearPlace.Implant)]
		[InlineData(GearPlace.Accessory)]
		[InlineData(GearPlace.VehicleAccessory)]
		[InlineData(GearPlace.Vehicle)]
		public void ThePriceOfAPlugin(GearPlace place)
		{
			Character character = new Character { Created = true, Nuyen = 1000 };
			Gear holder = new Gear(character) { Name = "Probe", Category = "Probe", Cost = "500", Capacity = "5" };
			GearHolder inside = Holders[place](character).Inside(holder);

			Assert.Same(holder, AdderFor(character).AddGear(OrderOf(Agent), inside).Item.Parent);
			Assert.Equal(900, character.Nuyen);

			holder.Quantity = 2;
			AdderFor(character).AddGear(OrderOf(LowLight), inside);
			Assert.Equal(700, character.Nuyen);
			Assert.Equal(2, holder.Children.Count);
		}

		[Fact]
		public void MoreInTwoHoldersIsPaidForBoth()
		{
			Character character = new Character { Created = true, Nuyen = 1000 };
			Gear holder = new Gear(character) { Name = "Probe", Cost = "0", Capacity = "5", Quantity = 2 };
			GearHolder inside = GearHolder.For(character).Inside(holder);
			EquipmentAdder adder = AdderFor(character);
			Gear stack = adder.AddGear(OrderOf(LowLight), inside).Item;
			GearOrder more = OrderOf(LowLight);
			more.Stack = true;
			more.MoreOf = stack;

			Assert.True(adder.AddGear(more, inside).JoinedStack);

			Assert.Equal(2, stack.Quantity);
			Assert.Equal(600, character.Nuyen);
		}

		[Fact]
		public void MoreOfAnotherKindStaysInItsLocation()
		{
			Character character = new Character();
			GearOrder more = Rounds("Ammo: Gel Rounds");
			more.Stack = true;
			more.MoreOf = new Gear(character) { Location = "Backpack" };

			Assert.Equal("Backpack", AdderFor(character).AddGear(more, GearHolder.For(character)).Item.Location);
		}

		// Only a loose one joins without being asked for.
		[Theory]
		[InlineData(GearPlace.Carried)]
		[InlineData(GearPlace.Vehicle)]
		public void AmmunitionAsAPluginJoinsNoStack(GearPlace place)
		{
			Character character = new Character();
			Gear holder = new Gear(character) { Name = "Probe", Cost = "0" };
			GearHolder inside = Holders[place](character).Inside(holder);
			EquipmentAdder adder = AdderFor(character);
			GearOrder order = Rounds(Ammo[1]);
			order.Stack = true;

			adder.AddGear(order, inside);
			adder.AddGear(order, inside);

			Assert.Equal(2, holder.Children.Count);
		}

		private static GearOrder Rounds(string name)
		{
			GearOrder order = OrderOf("Ammunition", name);
			order.ForcedValue = "Blades";
			return order;
		}

		// The Spyball is the only sensor with a price.
		[Theory]
		[InlineData(GearPlace.Vehicle, false, "0")]
		[InlineData(GearPlace.Vehicle, true, "5000")]
		[InlineData(GearPlace.Carried, false, "5000")]
		public void AVehicleIncludesItsSensors(GearPlace place, bool plugin, string expected)
		{
			Character character = new Character();
			GearHolder holder = Holders[place](character);
			if (plugin)
				holder = holder.Inside(new Gear(character));

			Assert.Equal(expected, AdderFor(character).AddGear(OrderOf("Sensors", "Spyball"), holder).Item.Cost);
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void OnlyTheFirstCommlinkIsActive(bool created)
		{
			Character character = new Character { Created = created, Nuyen = 1000000 };
			EquipmentAdder adder = AdderFor(character);
			GearHolder holder = GearHolder.For(character);
			string[][] order = { new[] { "Commlink Upgrade", "Response 2" }, MetaLink, MetaLink };

			// The upgrade is a commlink by type.
			Assert.False(((Commlink)adder.AddGear(OrderOf(order[0]), holder).Item).IsActive);
			character.Gear.Clear();

			Assert.Equal(new[] { true, false }, order.Skip(1).Select(item => ((Commlink)adder.AddGear(OrderOf(item), holder).Item).IsActive));
		}

		// A Smartlink takes 2.
		[Theory]
		[InlineData("2", AdditionRefusal.None)]
		[InlineData("1", AdditionRefusal.CapacityReached)]
		public void AnArmorCanBeFilledUp(string capacity, AdditionRefusal expected)
		{
			Character character = Enforced();
			Armor armor = new Armor(character) { Name = "Probe", ArmorCapacity = capacity };

			Assert.Equal(expected, AdderFor(character).AddGear(OrderOf(Smartlink), GearHolder.For(armor)).Refusal);
		}

		[Theory]
		[InlineData(GearPlace.Carried, AdditionRefusal.CapacityReached)]
		[InlineData(GearPlace.Armor, AdditionRefusal.CapacityReached)]
		[InlineData(GearPlace.Implant, AdditionRefusal.None)]
		[InlineData(GearPlace.Vehicle, AdditionRefusal.None)]
		public void OverfullGearTakesNoPlugin(GearPlace place, AdditionRefusal expected)
		{
			Character character = Enforced();
			Gear holder = new Gear(character) { Name = "Probe", Cost = "0", Capacity = "1" };
			holder.Children.Add(new Gear(character) { Name = "Probe", Cost = "0", Capacity = "[2]" });

			Assert.Equal(expected, AdderFor(character).RefusalForGear(Holders[place](character).Inside(holder)));
		}

		private static Character Enforced()
		{
			Character character = new Character { Created = true, Nuyen = 1000000 };
			character.Options.EnforceCapacity = true;
			character.Options.ArmorSuitCapacity = true;
			return character;
		}

		[Fact]
		public void APluginInAnImplantTakesItsWeaponAlong()
		{
			Character character = new Character();
			Cyberware implant = new Cyberware(character);
			Gear commlink = new Gear(character) { Name = "Probe", Cost = "0" };
			implant.Gear.Add(commlink);
			character.Cyberware.Add(implant);
			Gear plugin = AdderFor(character).AddGear(OrderOf(StunGas), GearHolder.For(implant).Inside(commlink)).Item;
			Assert.Single(character.Weapons);

			new EquipmentRemover(character, new ImprovementManager(character)).RemoveCyberware(plugin.InternalId);

			Assert.Empty(commlink.Children);
			Assert.Empty(character.Weapons);
		}

		// No commlink or operating system in the data has a price for each range of ratings.
		[Theory]
		[InlineData("Commlink")]
		[InlineData("Commlink Operating System")]
		public void EveryPriceIsKept(string category)
		{
			System.Xml.XmlDocument data = new System.Xml.XmlDocument();
			data.LoadXml("<gear><name>Probe</name><category>" + category + "</category><rating>0</rating><avail>0</avail><cost>1</cost><cost3>3</cost3>"
				+ "<cost6>6</cost6><cost10>10</cost10><response>1</response><signal>1</signal><firewall>1</firewall><system>1</system>"
				+ "<source>SR4</source><page>1</page></gear>");

			Gear gear = Gear.CreateByCategory(data.DocumentElement, new Character(), 0, new List<Weapon>());

			Assert.Equal("1 3 6 10", string.Join(" ", gear.Cost, gear.Cost3, gear.Cost6, gear.Cost10));

			foreach (string range in new[] { "cost3", "cost6", "cost10" })
				ProbeObjects.SetField(data.DocumentElement, range, null);
			gear = Gear.CreateByCategory(data.DocumentElement, new Character(), 0, new List<Weapon>());

			Assert.Equal(new[] { "1", "", "", "" }, new[] { gear.Cost, gear.Cost3, gear.Cost6, gear.Cost10 });
		}

		// - its programs are neither hacked nor inherent: they keep both plugins
		// - gear in a vehicle gives the character no bonus
		// - the grenade is not aerodynamic
		[Fact]
		public void AKitGivesItsGearAsBought()
		{
			const string Kit = "Program Kit";
			const string Category = "Gear Kits";
			string gears = "<gears>" + string.Concat(new[] { "Analyze", Smartlink[1], Flash[1] }.Select(name => "<gear><name>" + name + "</name></gear>")) + "</gears>";
			Func<IEnumerable<Gear>, Character, string> look = (list, character) => string.Join("; ", list.Select(gear =>
				string.Join(", ", gear.Children.Select(plugin => plugin.Name).Prepend(gear.Name))
					+ (character.Improvements.Any(bonus => bonus.SourceName == gear.InternalId) ? " with a bonus" : "")));
			string carried = null;
			string stowed = null;

			KitForm.With("<pack><name>" + Kit + "</name><category>" + Category + "</category>" + gears
				+ "<vehicles><vehicle><name>Dodge Scoot (Scooter)</name>" + gears + "</vehicle></vehicles></pack>",
				kit => FormHost.Shared.OpenChecked(Creation, (form, character) =>
				{
					int before = character.Gear.Count;
					((frmCreate)form).AddPACKSKit();
					carried = look(character.Gear.Skip(before), character);
					stowed = look(character.Vehicles.Last().Gear, character);
				}, dialog => FormHost.Confirm<frmSelectPACKSKit>(dialog, () => KitForm.Select(dialog, Category, Kit)), ProbeObjects.EnableUnwired));

			Assert.Equal("Analyze, Copy Protection, Registration; Smartlink with a bonus; Grenade: Flash", carried);
			Assert.Equal("Vehicle Sensor; Analyze, Copy Protection, Registration; Smartlink; Grenade: Flash", stowed);
		}

		[Theory]
		[InlineData(GearPlace.Carried)]
		[InlineData(GearPlace.Armor)]
		public void AnInherentProgramOfAnAI(GearPlace place)
		{
			Character character = new Character { Metatype = "A.I." };
			ProbeObjects.EnableUnwired(character);
			GearOrder order = OrderOf("Matrix Programs", "Analyze");
			order.Inherent = true;

			Gear program = AdderFor(character).AddGear(order, Holders[place](character)).Item;

			Assert.Equal(new[] { "Ergonomic", "Optimization" }, program.Children.Select(plugin => plugin.Name));
		}

		// Without its parent, a module could not be deleted.
		[Fact]
		public void TheModulesOfANexusKnowIt()
		{
			Character character = new Character();
			Gear nexus = new Gear(character);
			nexus.Children.Add(new Gear(character));

			AdderFor(character).AddNexus(nexus, true, GearHolder.For(character));

			Assert.Same(nexus, Assert.Single(character.Gear));
			Assert.Same(nexus, nexus.Children[0].Parent);
		}

		private static GearOrder OrderOf(params string[] item)
		{
			return new GearOrder { Category = item[0], Name = item[1] };
		}

		// - upgrades of a commlink and of an operating system start above what it has
		// - a vehicle hides what takes up capacity, more of the ammunition offers nothing else
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void TheDialogOffersWhatTheHolderTakes(string fixture)
		{
			string[] system = { "Commlink Operating System", "Vector Xim" };
			string[] upgrade = { "Commlink Upgrade", "Response 2" };
			string[] electronics = { "Miscellaneous Electronics", "Voice Mask" };
			string[] optics = { "Vision Enhancers", "Binoculars" };
			string[] firewall = { "Commlink Operating System Upgrade", "Firewall 2" };
			List<string> offers = new List<string>();
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Action<string, string, string[], Action<Form, Character>> look = (tree, handler, item, holder) =>
				{
					KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, tree));
					holder(form, character);
					Buy(form, handler, dialog => EquipmentForm.PickGear(dialog, item[0], item[1], false,
						() => offers.Add(handler + ": " + Offer(dialog)), "cmdCancel_Click"));
				};

				look("treGear", AddPlugin, upgrade, Carried(MetaLink));
				look("treGear", AddPlugin, firewall, Carried(system));
				look("treArmor", AddArmorGear, electronics, Armor);
				look("treArmor", AddArmorPlugin, upgrade, InArmor(MetaLink));
				look("treCyberware", AddImplantGear, MetaLink, Implant);
				look("treCyberware", AddImplantPlugin, upgrade, InImplant(MetaLink));
				look("treWeapons", AddAccessoryGear, Smartlink, Smartgun);
				look("treVehicles", AddVehicleGear, optics, Drone);
				look("treVehicles", AddVehiclePlugin, optics, InVehicle(Glasses));
				look("treVehicles", AddVehiclePlugin, upgrade, InVehicle(MetaLink));
				look("treVehicles", AddVehiclePlugin, new[] { "Program Options", "Ergonomic" }, InVehicle(Autosoft));
				if (fixture == Career)
					look("treGear", AddMore, Ammo, Then(Carried(Autosoft), Inside(Ammo)));
			}, AnswerPurchase, character => character.Options.EnforceCapacity = false);

			PinnedLines.AssertEqual("offers", Case(fixture), Offers, offers.Select((offer, i) => new { offer, i })
				.ToDictionary(line => Case(fixture, (line.i + 1).ToString("00")), line => line.offer));
		}

		private static readonly Dictionary<string, string> Offers = new Dictionary<string, string>
		{
			{
				"career | 01",
				"tsGearAddAsPlugin_Click: all | 4: Response 2, Response 3, Signal 3, Signal 4 | free"
			},
			{
				"career | 02",
				"tsGearAddAsPlugin_Click: all | 18: Firewall 10, Firewall 2, Firewall 3, Firewall 4 | "
				+ "free"
			},
			{
				"career | 03",
				"tsAddArmorGear_Click: all | 3: Audio Enhancement, Select Sound Filter, Spatial "
				+ "Recognizer | free"
			},
			{
				"career | 04",
				"tsArmorGearAddAsPlugin_Click: all | 4: Response 2, Response 3, Signal 3, Signal 4 | free"
			},
			{
				"career | 05",
				"tsCyberwareAddGear_Click: Commlink | 16: CMT Clip, Custom Commlink, Disposable "
				+ "Commlink, Erika Elite | free"
			},
			{
				"career | 06",
				"tsCyberwareGearMenuAddAsPlugin_Click: all | 4: Response 2, Response 3, Signal 3, Signal "
				+ "4 | free"
			},
			{
				"career | 07",
				"tsWeaponAccessoryAddGear_Click: Peripherals, Vision Enhancements | 14: Cryptochromic, "
				+ "Flare Compensation, HyperSpectrum, Image Link | free"
			},
			{
				"career | 08",
				"tsVehicleAddGear_Click: all | 7: Binoculars, Binoculars, Optical, Contact Lenses, "
				+ "Endoscope | free"
			},
			{
				"career | 09",
				"tsVehicleSensorAddAsPlugin_Click: all | 11: Binoculars, Binoculars, Optical, Camera, "
				+ "Micro, Camera, Trideo | free"
			},
			{
				"career | 10",
				"tsVehicleSensorAddAsPlugin_Click: all | 4: Response 2, Response 3, Signal 3, Signal 4 | "
				+ "free"
			},
			{
				"career | 11",
				"tsVehicleSensorAddAsPlugin_Click: all | 24: Adaptive Scale, Addictive, Area, Armor "
				+ "Piercing | free"
			},
			{
				"career | 12",
				"cmdGearIncreaseQty_Click: Ammunition | 242: Ammo Drum/Box, Ammo: Anti-Tank Rounds, "
				+ "Ammo: APDS, Ammo: Armor-Piercing Flechette | free"
			},
			{
				"creation | 01",
				"tsGearAddAsPlugin_Click: all | 4: Response 2, Response 3, Signal 3, Signal 4"
			},
			{
				"creation | 02",
				"tsGearAddAsPlugin_Click: all | 18: Firewall 10, Firewall 2, Firewall 3, Firewall 4"
			},
			{
				"creation | 03",
				"tsAddArmorGear_Click: all | 3: Audio Enhancement, Select Sound Filter, Spatial "
				+ "Recognizer"
			},
			{
				"creation | 04",
				"tsArmorGearAddAsPlugin_Click: all | 4: Response 2, Response 3, Signal 3, Signal 4"
			},
			{
				"creation | 05",
				"tsCyberwareAddGear_Click: Commlink | 16: CMT Clip, Custom Commlink, Disposable "
				+ "Commlink, Erika Elite"
			},
			{
				"creation | 06",
				"tsCyberwareGearMenuAddAsPlugin_Click: all | 4: Response 2, Response 3, Signal 3, Signal "
				+ "4"
			},
			{
				"creation | 07",
				"tsWeaponAccessoryAddGear_Click: Peripherals, Vision Enhancements | 14: Cryptochromic, "
				+ "Flare Compensation, HyperSpectrum, Image Link"
			},
			{
				"creation | 08",
				"tsVehicleAddGear_Click: all | 7: Binoculars, Binoculars, Optical, Contact Lenses, "
				+ "Endoscope"
			},
			{
				"creation | 09",
				"tsVehicleSensorAddAsPlugin_Click: all | 11: Binoculars, Binoculars, Optical, Camera, "
				+ "Micro, Camera, Trideo"
			},
			{
				"creation | 10",
				"tsVehicleSensorAddAsPlugin_Click: all | 4: Response 2, Response 3, Signal 3, Signal 4"
			},
			{
				"creation | 11",
				"tsVehicleSensorAddAsPlugin_Click: all | 24: Adaptive Scale, Addictive, Area, Armor "
				+ "Piercing"
			},
		};

		// The categories, if the holder limits them, and the first items of the selected one.
		private static string Offer(Form dialog)
		{
			string[] categories = FormHost.ListItems(FormHost.ControlField<ComboBox>(dialog, "cboCategory")).Select(item => item.Value).ToArray();
			string[] items = FormHost.ListItems(FormHost.ControlField<ListBox>(dialog, "lstGear")).Select(item => item.Value).ToArray();
			return (categories.Length > 9 ? "all" : string.Join(", ", categories)) + " | " + items.Length + ": " + string.Join(", ", items.Take(4))
				+ (FormHost.ControlField<CheckBox>(dialog, "chkFreeItem").Visible ? " | free" : "");
		}

		private static readonly Action<Addition> Lax = addition => addition.Enforced = false;
		private static readonly Action<Addition> CancelledChoice = addition => addition.CancelsChoice = true;
		private static readonly Action<Addition> Unstacked = addition =>
			addition.Set = dialog => FormHost.ControlField<CheckBox>(dialog, "chkStack").Checked = false;

		private static string Add(string fixture, Addition addition)
		{
			addition.Tree = addition.Handler.StartsWith("tsVehicle") ? "treVehicles"
				: addition.Handler.StartsWith("tsCyberware") ? "treCyberware"
				: addition.Handler.StartsWith("tsWeapon") || addition.Handler.StartsWith("cmdWeapon") ? "treWeapons"
				: addition.Handler.Contains("Armor") ? "treArmor" : "treGear";
			return AdditionProbe.Add(fixture, addition,
				(dialog, button) => EquipmentForm.PickGear(dialog, addition.Category, addition.Item, false, () => addition.Set?.Invoke(dialog), button)
					|| FormHost.Confirm<frmSelectNexus>(dialog, () => { }, button),
				dialog => !addition.CancelsChoice && Choose(dialog),
				character =>
				{
					character.Options.EnforceCapacity = addition.Enforced;
					character.Options.ArmorSuitCapacity = true;
					character.Gear.Clear();
				});
		}

		private static bool Choose(Form dialog)
		{
			return KarmaUndoTests.EnterText(dialog) || FormHost.Confirm<frmSelectWeaponCategory>(dialog, () => { });
		}

		private static Addition Item(string handler, string[] item, Action<Form, Character> holder)
		{
			return With(Part(handler, item[1], holder), addition => addition.Category = item[0]);
		}

		private static Func<Form, bool> PickFree(string[] item)
		{
			return dialog => EquipmentForm.PickGear(dialog, item[0], item[1], true) || Choose(dialog);
		}

		private static Action<Form, Character> Carried(string[] item)
		{
			return Bought(AddGear, PickFree(item), "treGear", character => character.Gear.Last().InternalId);
		}

		private static Action<Form, Character> Inside(string[] item)
		{
			return Bought(AddPlugin, PickFree(item), "treGear", character => character.Gear.Last().Children.Last().InternalId);
		}

		private static void Overfill(Form form, Character character)
		{
			for (int i = 0; i < 9; i++)
				character.Gear.Last().Children.Add(new Gear(character) { Name = "Probe", Capacity = "[1]", Cost = "0", Parent = character.Gear.Last() });
		}

		// As if its location was gone.
		private static void Hidden(Form form, Character character)
		{
			FormHost.ControlField<TreeView>(form, "treGear").SelectedNode.Remove();
		}

		private static readonly Action<Form, Character> Armor = Bought("cmdAddArmor_Click",
			dialog => EquipmentForm.PickArmor(dialog, "Military Grade Armor", "Light Military Armor", true), "treArmor", character => character.Armor.Last().InternalId);

		private static void FullArmor(Form form, Character character)
		{
			character.Armor.Last().ArmorCapacity = "1";
			character.Armor.Last().ArmorMods.Add(new ArmorMod(character) { Name = "Probe", Cost = "0", ArmorCapacity = "[1]", Parent = character.Armor.Last() });
		}

		private static Action<Form, Character> InArmor(string[] item)
		{
			return Then(Armor, Bought(AddArmorGear, PickFree(item), "treArmor", character => character.Armor.Last().Gear.Last().InternalId));
		}

		private static Action<Form, Character> Ware(string category, string item)
		{
			return (form, character) =>
			{
				ImplantAdditionTests.Implant(form, character, category, item, null);
				KarmaUndoTests.Pick(form, "treCyberware", character.Cyberware.Last().InternalId);
			};
		}

		private static readonly Action<Form, Character> Implant = Ware("Headware", "Commlink");
		private static readonly Action<Form, Character> Eyes = Ware("Eyeware", "Cybereyes Basic System");

		internal static Action<Form, Character> InImplant(string[] item)
		{
			return Then(Implant, Bought(AddImplantGear, PickFree(item), "treCyberware", character => character.Cyberware.Last().Gear.Last().InternalId));
		}

		private static Action<Form, Character> Scope(string accessory)
		{
			return Then(WeaponAdditionTests.Pistol(), Bought("tsWeaponAddAccessory_Click",
				dialog => EquipmentForm.PickWeaponAccessory(dialog, accessory, true), "treWeapons", character => character.Weapons.Last().WeaponAccessories.Last().InternalId));
		}

		private const string ExternalSmartgun = "Smartgun System, External";
		private static readonly Action<Form, Character> Smartgun = Scope(ExternalSmartgun);

		internal static Action<Form, Character> InAccessory(string[] item, string accessory = ExternalSmartgun)
		{
			return Then(Scope(accessory), Bought(AddAccessoryGear, PickFree(item), "treWeapons",
				character => character.Weapons.Last().WeaponAccessories.Last().Gear.Last().InternalId));
		}

		private static Action<Form, Character> InVehicle(string[] item)
		{
			return Then(Drone, Bought(AddVehicleGear, PickFree(item), "treVehicles", character => character.Vehicles.Last().Gear.Last().InternalId));
		}

		private static readonly Action<Form, Character> Deeper = Bought(AddVehiclePlugin, PickFree(LowLight), "treVehicles", character =>
		{
			Gear deepest = character.Vehicles.Last().Gear.Last();
			while (deepest.Children.Count > 0)
				deepest = deepest.Children.Last();
			return deepest.InternalId;
		});

		private static Action<Form, Character> MountedScope(string accessory)
		{
			return Then(WeaponAdditionTests.MountedPistol(), Bought("tsVehicleAddWeaponAccessory_Click",
				dialog => EquipmentForm.PickWeaponAccessory(dialog, accessory, true), "treVehicles",
				character => WeaponAdditionTests.MountedWeapon(character).WeaponAccessories.Last().InternalId));
		}

		private static readonly Action<Form, Character> MountedSmartgun = MountedScope(ExternalSmartgun);

		private static readonly Action<Form, Character> InMountedAccessory = Then(MountedSmartgun, Bought(AddMountedGear, PickFree(LowLight),
			"treVehicles", character => WeaponAdditionTests.MountedWeapon(character).WeaponAccessories.Last().Gear.Last().InternalId));
	}
}
