using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.KarmaRaiseTests;

namespace Chummer.GoldenMaster.Tests
{
	// - buying equipment for nuyen in career mode: price, check and booking
	// - the gear discounts in both modes
	[Collection(AppHost.Collection)]
	public class NuyenPurchaseTests
	{
		private const string Career = @"Horizon Adventures\Fistful of Credsticks\Bandril.chum";
		private const string Creation = @"examples\Combat Mage.chum";
		private const int UpgradeCost = 750;
		private const int ProgramCost = 100;
		private const int SmartlinkCost = 500;
		// - neither factor is the default 1, and they differ
		// - a price with the wrong factor or without the markup shows
		private const int RestrictedFactor = 3;
		private const int ForbiddenFactor = 5;
		private const int Markup = 10;
		private const int RetrofitPercent = 30;
		private const int RetrofitPrice = 405;
		private const int LifestyleCost = 1000;
		private const int LifestyleMonths = 1;
		private const string Suite = "Saeder-Krupp Signifier Prime Basic";

		// - NotEnoughNuyen holds one nuyen less than the price
		// - Accepted and Free hold the exact price
		public enum Outcome { NotEnoughNuyen, Accepted, Free }

		private static readonly Outcome[] AllOutcomes =
			{ Outcome.NotEnoughNuyen, Outcome.Accepted, Outcome.Free };
		private static readonly Outcome[] NoFreeBox = { Outcome.NotEnoughNuyen, Outcome.Accepted };

		private sealed class Choice
		{
			internal int Markup;
			internal bool Free;
			internal int Quantity = 1;
			// Confirms with the button that asks for the next item.
			internal bool AddAgain;
		}

		// Answers only its own kind of dialog.
		private delegate bool Picker(Form dialog, Choice choice);

		// Either a handler with its dialog, or a tree node to select.
		private sealed class Step
		{
			internal string Handler;
			internal Picker Pick;
			internal string Tree;
			internal Func<Character, string> Select;
		}

		private sealed class Purchase
		{
			// - each step leaves the node selected that the next one needs
			// - purchases here are free
			internal Step[] Setup;
			internal Step Step;
			internal Outcome[] Outcomes = AllOutcomes;
			internal Action<Character> Prepare = character => { };
			// Null: the entry has no undo.
			internal NuyenExpenseType? Type;
			// Only gear counts what an undo takes back.
			internal int UndoQuantity;
			internal int Price;
			// What the purchase adds, one string each.
			internal Func<Character, IEnumerable<string>> Keys;
			internal Func<Character, IEnumerable<CatalogEntity>> Items;
			// The undo's object id, found among the added keys.
			internal Func<Character, string[], string> Booked = (character, added) => Assert.Single(added);
			// The entry's text, given the undo's object id.
			internal Func<Character, string, string> Reason;
		}

		private static readonly Picker ArmorJacket = Pick<frmSelectArmor>("lstArmor", "Armor",
			"Armor Jacket");
		private static readonly Picker ArcticSuit = Pick<frmSelectArmor>("lstArmor",
			"Environmental Armor", "Ares Arctic Forces Suit");
		private static readonly Picker MilitaryArmor = Pick<frmSelectArmor>("lstArmor",
			"Military Grade Armor", "Light Military Armor");
		private static readonly Picker Predator = Pick<frmSelectWeapon>("lstWeapon", "Heavy Pistols",
			"Ares Predator IV");
		private static readonly Picker VibroSword = Pick<frmSelectWeapon>("lstWeapon",
			"Blades", "Vibro Sword");
		private static readonly Picker Ford = Pick<frmSelectVehicle>("lstVehicle", "Drones: Medium",
			"Ford LEBD-1 (Medium)");
		private static readonly Picker Heimdall = Pick<frmSelectVehicle>("lstVehicle", "Drones: Mini",
			"Ares Heimdall (Minidrone)");
		private static readonly Picker Watcher = Pick<frmSelectVehicle>("lstVehicle", "Drones: Small",
			"Yamatetsu Watcher 4890 (Small)");
		private static readonly Picker AmmoSkip = Pick<frmSelectVehicleMod>("lstMod",
			null, "Ammo Skip System");
		private static readonly Picker SelfDestruct = Pick<frmSelectVehicleMod>("lstMod", null,
			"Advanced Safety, Self-Destruct");
		private static readonly Picker Smartgun = Pick<frmSelectWeaponAccessory>("lstAccessory", null,
			"Smartgun System, External");
		private static readonly Picker Silencer = Pick<frmSelectWeaponAccessory>("lstAccessory",
			null, "Silencer");
		private static readonly Picker GelPacks = Pick<frmSelectArmorMod>("lstMod", null, "Gel Packs");
		private static readonly Picker Gyromount = Pick<frmSelectArmorMod>("lstMod", null, "Gyromount");
		private static readonly Picker AmmoBins = Pick<frmSelectVehicleMod>("lstMod", null, "Ammo Bins");
		private static readonly Picker GridLink = Pick<frmSelectVehicleMod>("lstMod",
			null, "GridLink Override");
		private static readonly Picker Smartlink = Pick<frmSelectGear>("lstGear", "Vision Enhancements",
			"Smartlink");
		private static readonly Picker Mark74 = Pick<frmSelectGear>("lstGear", "Vision Enhancements",
			"Mark 74 Smartlink");
		// The vehicle's dialog lists no gear with a capacity in brackets.
		private static readonly Picker VoiceMask = Pick<frmSelectGear>("lstGear", "Miscellaneous Electronics",
			"Voice Mask");
		private static readonly Picker EmpGrenade = Pick<frmSelectGear>("lstGear",
			"Miscellaneous Electronics", "EMP Grenade");
		private static readonly Picker MetaLink = Pick<frmSelectGear>("lstGear", "Commlink", "Meta Link");
		private static readonly Picker BattleBuddyBasic = Pick<frmSelectGear>("lstGear", "Commlink",
			"Singularity Battle Buddy Basic");
		private static readonly Picker BattleBuddy = Pick<frmSelectGear>("lstGear", "Commlink",
			"Singularity Battle Buddy");
		private static readonly Picker HeadCommlink = Pick<frmSelectCyberware>("lstCyberware", "Headware",
			"Commlink");
		private static readonly Picker Holster = Pick<frmSelectCyberware>("lstCyberware",
			"Cyberlimb Accessory", "Cyber Holster");
		private static readonly Picker CyberarmGyromount = Pick<frmSelectCyberware>("lstCyberware",
			"Cyberlimb Accessory", "Cyberarm Gyromount");
		private static readonly Picker Orthoskin = Pick<frmSelectCyberware>("lstCyberware", "Basic",
			"Orthoskin");
		private static readonly Picker Glasses = Pick<frmSelectGear>("lstGear", "Vision Enhancers",
			"Glasses");
		private static readonly Picker Nexus = (dialog, choice) => FormHost.Confirm<frmSelectNexus>(
			dialog, () => EquipmentForm.SetMarkupAndFree(dialog, choice.Markup, choice.Free));
		// No limb in it: a side to choose would ask after the purchase.
		private static readonly Picker Signifier = (dialog, choice) => PickSuite(dialog, Suite);
		private static readonly Picker Percent = (dialog, choice) => EquipmentForm.EnterNumber(dialog, RetrofitPercent);

		private static readonly Step[] None = { };
		private static readonly Step[] Armor = { Buy("cmdAddArmor_Click", ArmorJacket) };
		private static readonly Step[] Weapon = { Buy("cmdAddWeapon_Click", Predator) };
		private static readonly Step[] WeaponAccessory = Then(Weapon,
			Buy("tsWeaponAddAccessory_Click", Smartgun),
			Select("treWeapons", c => c.Weapons.Last().WeaponAccessories.Last().InternalId));
		private static readonly Step[] WeaponAccessoryGear = Then(WeaponAccessory,
			Buy("tsWeaponAccessoryAddGear_Click", Smartlink),
			Select("treWeapons", c => c.Weapons.Last().WeaponAccessories.Last().Gear.Last().InternalId));
		// The drone comes with a weapon mount, a mechanical arm and a sensor.
		private static readonly Step[] Drone = { Buy("cmdAddVehicle_Click", Ford) };
		private static readonly Step[] DroneMount = Then(Drone, Select("treVehicles",
			c => c.Vehicles.Last().Mods.First(mod => mod.Name.StartsWith("Weapon Mount")).InternalId));
		private static readonly Step[] DroneArm = Then(Drone, Select("treVehicles",
			c => c.Vehicles.Last().Mods.First(mod => mod.Name == "Mechanical Arm").InternalId));
		private static readonly Step[] DroneSensor = Then(Drone,
			Select("treVehicles", c => c.Vehicles.Last().Gear.First().InternalId));
		private static readonly Step[] DroneWeapon = Then(DroneMount,
			Buy("tsVehicleAddWeaponWeapon_Click", Predator),
			Select("treVehicles", c => VehicleWeapons(c).Last().InternalId));
		private static readonly Step[] DroneWeaponAccessory = Then(DroneWeapon,
			Buy("tsVehicleAddWeaponAccessory_Click", Smartgun),
			Select("treVehicles", c => VehicleWeapons(c).Last().WeaponAccessories.Last().InternalId));
		private static readonly Step[] DroneWeaponAccessoryGear = Then(DroneWeaponAccessory,
			Buy("tsVehicleWeaponAccessoryAddGear_Click", Smartlink),
			Select("treVehicles",
				c => VehicleWeapons(c).Last().WeaponAccessories.Last().Gear.Last().InternalId));
		private static readonly Step[] Cyberware = { Buy("cmdAddCyberware_Click", HeadCommlink) };
		private static readonly Step[] CyberwareGear = Then(Cyberware,
			Buy("tsCyberwareAddGear_Click", MetaLink),
			Select("treCyberware", c => c.Cyberware.Last().Gear.Last().InternalId));
		private static readonly Step[] ArmorGear = Then(Armor, Buy("tsAddArmorGear_Click", Smartlink),
			Select("treArmor", c => c.Armor.Last().Gear.Last().InternalId));

		// One row per handler that buys for nuyen, grouped by how its price is computed.
		private static readonly Dictionary<string, Purchase> Purchases = new Dictionary<string, Purchase>
		{
			// The whole item: cost, markup, factor.
			{ "Armor", Buys(None, "cmdAddArmor_Click", ArcticSuit, NuyenExpenseType.AddArmor,
				"PurchaseArmor", 33000, c => c.Armor) },
			{ "Weapon", Buys(None, "cmdAddWeapon_Click", Predator, NuyenExpenseType.AddWeapon,
				"PurchaseWeapon", 1155, c => c.Weapons) },
			{ "WeaponUnderbarrel", Buys(Weapon, "tsWeaponAddUnderbarrel_Click", Predator,
				NuyenExpenseType.AddWeapon, "PurchaseWeapon", 1155,
				c => c.Weapons.SelectMany(w => w.UnderbarrelWeapons)) },
			{ "Vehicle", Buys(None, "cmdAddVehicle_Click", Ford, NuyenExpenseType.AddVehicle,
				"PurchaseVehicle", 14850, c => c.Vehicles) },
			{ "VehicleWeapon", Buys(DroneMount, "tsVehicleAddWeaponWeapon_Click", Predator,
				NuyenExpenseType.AddVehicleWeapon, "PurchaseVehicleWeapon", 1155, VehicleWeapons) },
			{ "VehicleUnderbarrel", Buys(DroneWeapon, "tsVehicleAddUnderbarrelWeapon_Click", Predator,
				NuyenExpenseType.AddVehicleWeapon, "PurchaseVehicleWeapon", 1155,
				c => VehicleWeapons(c).SelectMany(w => w.UnderbarrelWeapons)) },
			// The rise of the parent's cost, markup, factor of the new part.
			{ "WeaponMod", Buys(Weapon, "tsWeaponAddModification_Click", AmmoSkip,
				NuyenExpenseType.AddWeaponMod, "PurchaseWeaponMod", 825,
				c => c.Weapons.SelectMany(w => w.WeaponMods)) },
			{ "WeaponAccessory", Buys(Weapon, "tsWeaponAddAccessory_Click", Smartgun,
				NuyenExpenseType.AddWeaponAccessory, "PurchaseWeaponAccessory", 1320,
				c => c.Weapons.SelectMany(w => w.WeaponAccessories)) },
			{ "ArmorMod", Buys(Armor, "tsAddArmorMod_Click", GelPacks, NuyenExpenseType.AddArmorMod,
				"PurchaseArmorMod", 4950, c => c.Armor.SelectMany(a => a.ArmorMods)) },
			{ "VehicleMod", Buys(Drone, "tsVehicleAddMod_Click", AmmoBins, NuyenExpenseType.AddVehicleMod,
				"PurchaseVehicleMod", 660, c => c.Vehicles.SelectMany(v => v.Mods)) },
			{ "VehicleWeaponMod", Buys(DroneWeapon, "tsVehicleAddWeaponModification_Click", AmmoSkip,
				NuyenExpenseType.AddVehicleWeaponMod, "PurchaseVehicleWeaponMod", 825,
				c => VehicleWeapons(c).SelectMany(w => w.WeaponMods)) },
			{ "VehicleWeaponAccessory", Buys(DroneWeapon, "tsVehicleAddWeaponAccessory_Click", Smartgun,
				NuyenExpenseType.AddVehicleWeaponAccessory, "PurchaseVehicleWeaponAccessory", 1320,
				c => VehicleWeapons(c).SelectMany(w => w.WeaponAccessories)) },
			// Gear inside another item: cost, markup, factor.
			{ "VehicleGear", Buys(Drone, "tsVehicleAddGear_Click", VoiceMask, NuyenExpenseType.AddVehicleGear,
				"PurchaseVehicleGear", 1650, c => c.Vehicles.SelectMany(v => v.Gear)) },
			{ "VehicleSensorPlugin", Buys(DroneSensor, "tsVehicleSensorAddAsPlugin_Click", Smartlink,
				NuyenExpenseType.AddVehicleGear, "PurchaseVehicleGear", 1650,
				c => c.Vehicles.SelectMany(v => v.Gear).SelectMany(g => g.Children)) },
			{ "CyberwareGear", Buys(Cyberware, "tsCyberwareAddGear_Click", BattleBuddyBasic,
				NuyenExpenseType.AddCyberwareGear, "PurchaseCyberwearGear", 33000,
				c => c.Cyberware.SelectMany(w => w.Gear)) },
			{ "CyberwareGearPlugin", Buys(CyberwareGear, "tsCyberwareGearMenuAddAsPlugin_Click", Smartlink,
				NuyenExpenseType.AddCyberwareGear, "PurchaseCyberwearGear", 1650,
				c => c.Cyberware.SelectMany(w => w.Gear).SelectMany(g => g.Children)) },
			{ "WeaponAccessoryGear", Buys(WeaponAccessory, "tsWeaponAccessoryAddGear_Click", Smartlink,
				NuyenExpenseType.AddWeaponGear, "PurchaseWeaponGear", 1650,
				c => AccessoryGear(c.Weapons)) },
			{ "WeaponAccessoryGearPlugin", Buys(WeaponAccessoryGear,
				"tsWeaponAccessoryGearMenuAddAsPlugin_Click", Smartlink,
				NuyenExpenseType.AddWeaponGear, "PurchaseWeaponGear", 1650,
				c => AccessoryGear(c.Weapons).SelectMany(g => g.Children)) },
			{ "VehicleWeaponAccessoryGear", Buys(DroneWeaponAccessory,
				"tsVehicleWeaponAccessoryAddGear_Click", Smartlink,
				NuyenExpenseType.AddWeaponGear, "PurchaseWeaponGear", 1650,
				c => AccessoryGear(VehicleWeapons(c))) },
			{ "VehicleWeaponAccessoryGearPlugin", Buys(DroneWeaponAccessoryGear,
				"tsVehicleWeaponAccessoryGearMenuAddAsPlugin_Click", Smartlink,
				NuyenExpenseType.AddWeaponGear, "PurchaseWeaponGear", 1650,
				c => AccessoryGear(VehicleWeapons(c)).SelectMany(g => g.Children)) },
			// A nexus: the price of the dialog's default choices, neither restricted nor forbidden.
			{ "GearNexus", Buys(None, "tsGearAddNexus_Click", Nexus, NuyenExpenseType.AddGear,
				"PurchaseGear", 975, c => c.Gear) },
			{ "VehicleNexus", Buys(Drone, "tsVehicleAddNexus_Click", Nexus, NuyenExpenseType.AddVehicleGear,
				"PurchaseVehicleGear", 975, c => c.Vehicles.SelectMany(v => v.Gear)) },
			// Cyberware: cost with grade, factor.
			{ "Cyberware", Buys(None, "cmdAddCyberware_Click", Holster, NuyenExpenseType.AddCyberware,
				"PurchaseCyberware", 6000, c => c.Cyberware) },
			{ "Bioware", Buys(None, "cmdAddBioware_Click", Orthoskin, NuyenExpenseType.AddCyberware,
				"PurchaseBioware", 90000, c => c.Cyberware) },
			{ "VehicleCyberware", Buys(DroneArm, "tsVehicleAddCyberware_Click", Holster,
				NuyenExpenseType.AddVehicleModCyberware, "PurchaseVehicleCyberware", 6000,
				c => c.Vehicles.SelectMany(v => v.Mods).SelectMany(m => m.Cyberware)) },
			// Gear and armor gear: cost, markup, factor.
			{ "Gear", Buys(None, "cmdAddGear_Click", Smartlink, NuyenExpenseType.AddGear,
				"PurchaseGear", 1650, c => c.Gear) },
			{ "ArmorGear", Buys(Armor, "tsAddArmorGear_Click", Smartlink, NuyenExpenseType.AddArmorGear,
				"PurchaseArmorGear", 1650, c => c.Armor.SelectMany(a => a.Gear)) },
			// - no factor, no free box
			// - the retrofit books no undo: it would have to bring the removed mod back
			{ "CyberwareSuite", new Purchase {
				Setup = None, Step = Buy("mnuSpecialAddCyberwareSuite_Click", Signifier),
				Outcomes = NoFreeBox, Price = 67500, Keys = c => Ids(c.Cyberware),
				Type = NuyenExpenseType.AddCyberwareSuite,
				Booked = (c, added) => { Assert.True(added.Length > 1); return string.Join(",", added); },
				Reason = (c, id) => Title("String_ExpensePurchaseCyberwareSuite") + " " + Suite } },
			{ "VehicleRetrofit", new Purchase {
				Setup = new[] { Buy("cmdAddVehicle_Click", Watcher), Select("treVehicles",
					c => c.Vehicles.Last().Mods.Single(mod => mod.Name == "Obsolescent").InternalId) },
				Step = Buy("cmdDeleteVehicle_Click", Percent), Outcomes = NoFreeBox, Price = RetrofitPrice,
				Keys = c => Ids(c.Vehicles.SelectMany(v => v.Mods)), Booked = Retrofitted,
				Reason = (c, id) => Title("String_ExpenseVehicleRetrofit")
					.Replace("{0}", c.Vehicles.Last().DisplayName) } },
			// The fixture's only lifestyle costs nothing.
			{ "LifestyleMonth", new Purchase {
				Setup = new[] { Select("treLifestyles", c => c.Lifestyles.First().InternalId) },
				Step = new Step { Handler = "cmdIncreaseLifestyleMonths_Click" }, Outcomes = NoFreeBox,
				Prepare = c => { c.Lifestyles.First().Cost = LifestyleCost;
					c.Lifestyles.First().Months = LifestyleMonths; },
				Type = NuyenExpenseType.IncreaseLifestyle, Price = LifestyleCost,
				Keys = c => c.Lifestyles.Select(l => l.Name + " " + l.Months),
				Booked = (c, added) => {
					string key = c.Lifestyles.First().Name + " " + (LifestyleMonths + 1);
					Assert.Equal(key, Assert.Single(added));
					return c.Lifestyles.First().Name; },
				Reason = (c, id) => Title("String_ExpenseLifestyle") + " "
					+ c.Lifestyles.First().DisplayNameShort } },
		};

		// - an item is restricted or forbidden: each factor needs a row of its own
		// - the factor changes the price only: refusal and free box run once above
		static NuyenPurchaseTests()
		{
			Forbidden("Armor", MilitaryArmor, 66000);
			Forbidden("Weapon", VibroSword, 11000);
			Forbidden("WeaponUnderbarrel", VibroSword, 11000);
			Forbidden("Vehicle", Heimdall, 8250);
			Forbidden("VehicleWeapon", VibroSword, 11000);
			Forbidden("VehicleUnderbarrel", VibroSword, 11000);
			Forbidden("WeaponMod", SelfDestruct, 1650);
			Forbidden("WeaponAccessory", Silencer, 1100);
			Forbidden("ArmorMod", Gyromount, 22000, new[] { Buy("cmdAddArmor_Click", MilitaryArmor) });
			Forbidden("VehicleMod", GridLink, 11000);
			Forbidden("VehicleWeaponMod", SelfDestruct, 1650);
			Forbidden("VehicleWeaponAccessory", Silencer, 1100);
			Forbidden("VehicleGear", EmpGrenade, 2750);
			Forbidden("VehicleSensorPlugin", Mark74, 6600);
			Forbidden("CyberwareGear", BattleBuddy, 93500);
			Forbidden("CyberwareGearPlugin", Mark74, 6600);
			Forbidden("WeaponAccessoryGear", Mark74, 6600);
			Forbidden("WeaponAccessoryGearPlugin", Mark74, 6600);
			Forbidden("VehicleWeaponAccessoryGear", Mark74, 6600);
			Forbidden("VehicleWeaponAccessoryGearPlugin", Mark74, 6600);
			Forbidden("Cyberware", CyberarmGyromount, 30000);
			Forbidden("VehicleCyberware", CyberarmGyromount, 30000);
			Forbidden("Gear", Mark74, 6600);
			Forbidden("ArmorGear", Mark74, 6600);
			foreach (string name in new[] { "VehicleGear", "VehicleSensorPlugin", "CyberwareGearPlugin",
				"WeaponAccessoryGearPlugin", "VehicleWeaponAccessoryGearPlugin", "Gear" })
				Discounted.Add(name, Purchases[name]);
			Discounted.Add("ArmorGearPlugin", new Purchase { Setup = ArmorGear,
				Step = Buy("tsArmorGearAddAsPlugin_Click", null),
				Items = c => c.Armor.SelectMany(a => a.Gear).SelectMany(g => g.Children) });
		}

		public enum Discount { DoItYourself, Hacked }

		// No data lets gear under cyberware or an accessory offer a box: those handlers are missing.
		private static readonly Dictionary<string, Purchase> Discounted = new Dictionary<string, Purchase>();

		public static IEnumerable<object[]> DiscountCases()
		{
			return from string mode in new[] { "Career", "Creation" }
				from string name in Discounted.Keys
				from Discount discount in new[] { Discount.DoItYourself, Discount.Hacked }
				select new object[] { mode, name, discount };
		}

		[Theory]
		[MemberData(nameof(DiscountCases))]
		public void ADiscount(string mode, string name, Discount discount)
		{
			Purchase purchase = Discounted[name];
			bool hacked = discount == Discount.Hacked;
			int cost = hacked ? ProgramCost / 10 : UpgradeCost / 2;
			string category = hacked ? "ARE Programs" : "Commlink Upgrade";
			string item = hacked ? "Virtual Pet" : "Response 2";
			string box = hacked ? "chkHacked" : "chkDoItYourself";
			bool shown = false;
			BuyGear(mode, purchase, character => character.Nuyen = UpgradeCost, (form, character, gear) =>
			{
				Assert.True(shown);
				Assert.Equal(cost, gear.TotalCost);
				Assert.Equal(hacked ? Title("Label_SelectGear_Hacked") : "", gear.Extra);
				Assert.Equal(gear.DisplayName, NodeText(form, gear));
			}, dialog => FormHost.Confirm<frmSelectGear>(dialog, () =>
			{
				EquipmentForm.Pick(dialog, "lstGear", category, item, 0, false);
				CheckBox checkBox = FormHost.ControlField<CheckBox>(dialog, box);
				shown = checkBox.Visible;
				checkBox.Checked = true;
			}));
		}

		// Career mode keeps the price of free gear that is carried or in an armor.
		[Theory]
		[InlineData(Career, "500 500 0")]
		[InlineData(Creation, "0 0 0")]
		public void FreeGearHasNoPrice(string fixture, string expected)
		{
			string prices = null;
			Picker pick = Smartlink;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				FormHost.Click(form, "cmdAddGear_Click");
				Armor armor = character.Armor.Single();
				KarmaUndoTests.Pick(form, "treArmor", armor.InternalId);
				FormHost.Click(form, "tsAddArmorGear_Click");
				Vehicle vehicle = character.Vehicles.Single();
				KarmaUndoTests.Pick(form, "treVehicles", vehicle.InternalId);
				pick = VoiceMask;
				FormHost.Click(form, "tsVehicleAddGear_Click");
				prices = string.Join(" ", character.Gear.Last().Cost, armor.Gear.Last().Cost, vehicle.Gear.Last().Cost);
			}, dialog => pick(dialog, new Choice { Free = true }), character =>
			{
				character.Armor.Clear();
				character.Armor.Add(CreateBaseline.NewArmor(CreateBaseline.Record("armor", "Armor Jacket"), character));
				character.Vehicles.Clear();
				character.Vehicles.Add(CreateBaseline.NewVehicle(CreateBaseline.Record("vehicles", "Dodge Scoot (Scooter)"), character));
			});

			Assert.Equal(expected, prices);
		}

		// - Unwired gives a program its copy protection, unless it is hacked
		// - a knowsoft also asks for a text and keeps it as an improvement
		[Theory]
		[InlineData("Career", false)]
		[InlineData("Career", true)]
		[InlineData("Creation", false)]
		[InlineData("Creation", true)]
		public void AnArmorPluginProgram(string mode, bool hacked)
		{
			const string Topic = "Street Gangs";
			string suggested = null;
			BuyGear(mode, Discounted["ArmorGearPlugin"], character =>
			{
				ProbeObjects.EnableUnwired(character);
				character.Options.AutomaticCopyProtection = true;
				character.Options.AutomaticRegistration = true;
			}, (form, character, gear) =>
			{
				Assert.Equal("", suggested);
				Assert.Equal(hacked ? Topic + ", " + Title("Label_SelectGear_Hacked") : Topic, gear.Extra);
				Assert.Equal(hacked ? new string[0] : new[] { "Copy Protection", "Registration" },
					gear.Children.Select(child => child.Name));
				Improvement improvement = Assert.Single(character.Improvements,
					candidate => candidate.SourceName == gear.InternalId);
				Assert.Equal(Improvement.ImprovementType.Text, improvement.ImproveType);
				Assert.Equal(Topic, improvement.ImprovedName);
			}, dialog => FormHost.Confirm<frmSelectGear>(dialog, () =>
			{
				EquipmentForm.Pick(dialog, "lstGear", "Skillsofts", "Knowsoft", 0, true);
				FormHost.ControlField<CheckBox>(dialog, "chkHacked").Checked = hacked;
			}), dialog => FormHost.Confirm<frmSelectText>(dialog, () =>
			{
				TextBox text = FormHost.ControlField<TextBox>(dialog, "txtValue");
				suggested = text.Text;
				text.Text = Topic;
			}));
		}

		// Buys one gear with the purchase's handler: picks answer the dialogs after the setup.
		private static void BuyGear(string mode, Purchase purchase, Action<Character> prepare,
			Action<Form, Character, Gear> check, params Func<Form, bool>[] picks)
		{
			List<Func<Form, bool>> answers = Answers(purchase.Setup).Concat(picks).ToList();
			int answered = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(mode == "Career" ? Career : Creation,
				(form, character) =>
			{
				foreach (Step step in purchase.Setup)
					Run(form, character, step);
				string[] before = Ids(purchase.Items(character)).ToArray();

				Run(form, character, Buy(purchase.Step.Handler, null));

				Assert.Equal(answers.Count, answered);
				check(form, character, (Gear)Assert.Single(purchase.Items(character),
					entity => !before.Contains(entity.InternalId)));
			}, dialog => answered < answers.Count && answers[answered](dialog) && ++answered > 0, prepare,
				new[] { FormHost.IDYES });
			// An undo asks first.
			Assert.Empty(result.DialogTexts.Where(text => !text.EndsWith("-> answered")
				&& !text.Contains(Title("Message_UndoExpense"))));
		}

		// The dialog hides the hacked box for gear that is no program, and clears it.
		[Fact]
		public void AHiddenHackedBox()
		{
			Gear gear = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				FormHost.Click(form, "cmdAddGear_Click");
				gear = character.Gear.Last();
			}, dialog => FormHost.Confirm<frmSelectGear>(dialog, () =>
			{
				EquipmentForm.Pick(dialog, "lstGear", "ARE Programs", "Virtual Pet", 0, false);
				FormHost.ControlField<CheckBox>(dialog, "chkHacked").Checked = true;
				EquipmentForm.Pick(dialog, "lstGear", "Vision Enhancements", "Smartlink", 0, false);
			}), character => character.Nuyen = 10 * SmartlinkCost);
			Assert.Empty(result.DialogTexts.Where(text => !text.EndsWith("-> answered")));
			Assert.Equal("Smartlink", gear.Name);
			Assert.Equal(SmartlinkCost, gear.TotalCost);
			Assert.Equal("", gear.Extra);
		}

		public static IEnumerable<object[]> Cases()
		{
			return from string name in Purchases.Keys
				from Outcome outcome in Purchases[name].Outcomes
				select new object[] { name, outcome };
		}

		[Theory]
		[MemberData(nameof(Cases))]
		public void APurchase(string name, Outcome outcome)
		{
			Purchase purchase = Purchases[name];
			int nuyen = outcome == Outcome.NotEnoughNuyen ? purchase.Price - 1 : purchase.Price;
			List<Func<Form, bool>> answers = Answers(purchase.Setup);
			if (purchase.Step.Pick != null)
				answers.Add(dialog => purchase.Step.Pick(dialog,
					new Choice { Markup = Markup, Free = outcome == Outcome.Free }));
			int answered = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				foreach (Step step in purchase.Setup)
					Run(form, character, step);
				int entries = character.ExpenseEntries.Count;
				string[] before = purchase.Keys(character).ToArray();
				string[] improvements = KarmaUndoTests.Improvements(character);

				Run(form, character, purchase.Step);

				Assert.Equal(answers.Count, answered);
				string[] after = purchase.Keys(character).ToArray();
				if (outcome == Outcome.NotEnoughNuyen)
				{
					Assert.Equal(before, after);
					Assert.Equal(improvements, KarmaUndoTests.Improvements(character));
					Assert.Equal(nuyen, character.Nuyen);
					Assert.Equal(entries, character.ExpenseEntries.Count);
					return;
				}
				string id = purchase.Booked(character, after.Except(before).ToArray());
				if (outcome == Outcome.Free)
				{
					Assert.Equal(nuyen, character.Nuyen);
					Assert.Equal(entries, character.ExpenseEntries.Count);
					return;
				}
				Assert.Equal(0, character.Nuyen);
				int amount = -purchase.Price;
				ExpenseLogEntry entry = Expenses.Booked(character, entries, ExpenseType.Nuyen, amount, id);
				NuyenExpenseType? type = entry.Undo == null ? (NuyenExpenseType?)null : entry.Undo.NuyenType;
				Assert.Equal(purchase.Type, type);
				if (type != null)
					Assert.Equal(purchase.UndoQuantity, entry.Undo.Qty);
				Assert.Equal(purchase.Reason(character, id), entry.Reason);
			}, dialog => answered < answers.Count && answers[answered](dialog) && ++answered > 0, character =>
			{
				character.Nuyen = nuyen;
				character.Options.ConfirmDelete = false;
				character.Options.AllowObsolescentUpgrade = true;
				character.Options.MultiplyRestrictedCost = true;
				character.Options.RestrictedCostMultiplier = RestrictedFactor;
				character.Options.MultiplyForbiddenCost = true;
				character.Options.ForbiddenCostMultiplier = ForbiddenFactor;
				purchase.Prepare(character);
			});
			string[] unanswered = result.DialogTexts.Where(text => !text.EndsWith("-> answered")).ToArray();
			if (outcome == Outcome.NotEnoughNuyen)
				Assert.Contains(Title("Message_NotEnoughNuyen"), Assert.Single(unanswered));
			else
				Assert.Empty(unanswered);
		}

		// - three of a kind: how many of them the entry notes, the undo takes back all
		// - gear put straight into cyberware or an accessory notes one
		[Theory]
		[InlineData("Gear", 3)]
		[InlineData("ArmorGear", 3)]
		[InlineData("VehicleGear", 3)]
		[InlineData("VehicleSensorPlugin", 3)]
		[InlineData("CyberwareGear", 1)]
		[InlineData("CyberwareGearPlugin", 3)]
		[InlineData("WeaponAccessoryGear", 1)]
		[InlineData("WeaponAccessoryGearPlugin", 3)]
		[InlineData("VehicleWeaponAccessoryGear", 1)]
		[InlineData("VehicleWeaponAccessoryGearPlugin", 3)]
		public void AQuantity(string name, int noted)
		{
			Purchase purchase = Purchases[name];
			BuyGear("Career", purchase, character => character.Nuyen = 1000000, (form, character, gear) =>
			{
				Assert.Equal(3, gear.Quantity);
				ExpenseUndo undo = character.ExpenseEntries.Last().Undo;
				Assert.Equal(gear.InternalId, undo.ObjectId);
				Assert.Equal(noted, undo.Qty);

				KarmaUndoTests.UndoLastExpense(form, character);

				Assert.Equal(1000000, character.Nuyen);
				Assert.DoesNotContain(gear, purchase.Items(character));
				Assert.DoesNotContain(FormHost.Nodes(form), node => gear.InternalId.Equals(node.Tag));
			}, dialog => purchase.Step.Pick(dialog, new Choice { Quantity = 3 }));
		}

		// - a piece deleted in between changes nothing about the rest
		// - the arm of the Handyman holds implants that bring two weapons each
		[Theory]
		[InlineData(Suite, false)]
		[InlineData(Suite, true)]
		[InlineData("Spin-X Handyman", false)]
		public void ASuiteIsUndone(string suite, bool deleted)
		{
			const int Nuyen = 1000000;
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				string[] owned = Ids(character.Cyberware).ToArray();
				string[] improvements = KarmaUndoTests.Improvements(character);
				string[] weapons = Ids(character.Weapons).ToArray();
				FormHost.Click(form, "mnuSpecialAddCyberwareSuite_Click");
				string[] pieces = Ids(character.Cyberware).Except(owned).ToArray();
				Assert.True(pieces.Length > 1);
				Assert.True(character.Nuyen < Nuyen);
				if (deleted)
				{
					KarmaUndoTests.Pick(form, "treCyberware", pieces[0]);
					FormHost.Click(form, "cmdDeleteCyberware_Click");
					Assert.DoesNotContain(pieces[0], Ids(character.Cyberware));
				}

				KarmaUndoTests.UndoLastExpense(form, character);

				Assert.Equal(owned, Ids(character.Cyberware));
				Assert.Equal(improvements, KarmaUndoTests.Improvements(character));
				Assert.Equal(weapons, Ids(character.Weapons));
				Assert.Equal(Nuyen, character.Nuyen);
				Assert.DoesNotContain(FormHost.Nodes(FormHost.ControlField<TreeView>(form, "treCyberware").Nodes),
					node => pieces.Contains(node.Tag));
			}, dialog => PickSuite(dialog, suite) || EquipmentForm.AcceptSide(dialog), character =>
			{
				character.Nuyen = Nuyen;
				character.Options.ConfirmDelete = false;
			}, new[] { FormHost.IDYES });
		}

		// - joining a stack pays for the stack's plugins once per new item
		// - a plugin for a stack is paid once per item in it
		[Fact]
		public void AStack()
		{
			Choice[] choices = { new Choice(), new Choice(), new Choice { Markup = Markup, Quantity = 2 },
				new Choice { Markup = Markup } };
			int answered = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				int entries = character.ExpenseEntries.Count;
				FormHost.Click(form, "cmdAddGear_Click");
				Gear stack = character.Gear.Last();
				FormHost.Click(form, "tsGearAddAsPlugin_Click");
				FormHost.Click(form, "cmdAddGear_Click");
				ExpenseUndo undo = character.ExpenseEntries.Last().Undo;
				Assert.Same(stack, character.Gear.Last());
				Assert.Equal(3, stack.Quantity);
				Assert.Equal(stack.InternalId, undo.ObjectId);
				Assert.Equal(2, undo.Qty);
				FormHost.Click(form, "tsGearAddAsPlugin_Click");
				Assert.Equal(2, stack.Children.Count);
				Assert.Equal(new[] { -25, -500, -1155, -1650 },
					character.ExpenseEntries.Skip(entries).Select(entry => entry.Amount));
			}, dialog => answered < choices.Length
				&& (answered % 2 == 0 ? Glasses : Smartlink)(dialog, choices[answered]) && ++answered > 0,
			character =>
			{
				character.Nuyen = 10000;
				character.Options.EnforceCapacity = false;
				character.Options.MultiplyRestrictedCost = false;
			});
			Assert.Equal(choices.Length, answered);
			Assert.Empty(result.DialogTexts.Where(text => !text.EndsWith("-> answered")));
		}

		private const int Rounds = 10;
		private static readonly Picker Ammo = Pick<frmSelectGear>("lstGear", "Ammunition",
			"Ammo: Regular Ammo");

		// The glasses have room for one plugin.
		[Fact]
		public void APluginWithoutRoom()
		{
			int answered = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				FormHost.Click(form, "cmdAddGear_Click");
				Gear glasses = character.Gear.Last();
				FormHost.Click(form, "tsGearAddAsPlugin_Click");
				int nuyen = character.Nuyen;

				FormHost.Click(form, "tsGearAddAsPlugin_Click");

				Assert.Equal(3, answered);
				Assert.Single(glasses.Children);
				Assert.Equal(nuyen, character.Nuyen);
			}, dialog => answered < 3 && (answered == 0 ? Glasses : Smartlink)(dialog, new Choice())
				&& ++answered > 0,
			character =>
			{
				character.Nuyen = 10000;
				character.Options.EnforceCapacity = true;
			});
			Assert.Contains(Title("Message_CapacityReached"),
				Assert.Single(result.DialogTexts, text => !text.EndsWith("-> answered")));
		}

		// More of the selected ammunition joins that stack, not the first of its kind.
		[Fact]
		public void MoreOfTheSelectedStack()
		{
			int answered = 0;
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				FormHost.Click(form, "cmdAddGear_Click");
				Gear first = character.Gear.Last();
				FormHost.Click(form, "cmdAddGear_Click");
				Gear selected = character.Gear.Last();
				Assert.NotSame(first, selected);

				FormHost.Click(form, "cmdGearIncreaseQty_Click");

				Assert.Equal(3, answered);
				Assert.Equal(Rounds, first.Quantity);
				Assert.Equal(2 * Rounds, selected.Quantity);
				Assert.Equal(selected.InternalId, character.ExpenseEntries.Last().Undo.ObjectId);
			}, dialog =>
			{
				if (FormHost.Confirm<frmSelectWeaponCategory>(dialog, () => { }))
					return true;
				if (answered == 3 || !Ammo(dialog, new Choice { Quantity = Rounds }))
					return false;
				FormHost.ControlField<CheckBox>(dialog, "chkStack").Checked = ++answered == 3;
				return true;
			}, character => character.Nuyen = 10000);
		}

		// - ammunition for a vehicle joins the vehicle's stack, for armor the character's own
		// - undone: how many of the second box the undo takes back
		[Theory]
		[InlineData("Career", "Vehicle", Rounds)]
		[InlineData("Career", "Armor", Rounds)]
		[InlineData("Creation", "Vehicle", 0)]
		[InlineData("Creation", "Armor", 0)]
		public void AmmunitionJoinsAStack(string mode, string place, int undone)
		{
			bool vehicle = place == "Vehicle";
			Step[] setup = vehicle ? Drone : ArmorGear;
			string first = vehicle ? "tsVehicleAddGear_Click" : "cmdAddGear_Click";
			string second = vehicle ? first : "tsArmorGearAddAsPlugin_Click";
			List<Func<Form, bool>> answers = Answers(setup);
			answers.Add(dialog => Ammo(dialog, new Choice { Quantity = Rounds }));
			answers.Add(answers.Last());
			int answered = 0;
			FormHost.Shared.OpenChecked(mode == "Career" ? Career : Creation, (form, character) =>
			{
				foreach (Step step in setup)
					Run(form, character, step);
				FormHost.Click(form, first);
				Func<List<Gear>> list = () => vehicle ? character.Vehicles.Last().Gear : character.Gear;
				Gear stack = list().Last();
				TreeView tree = FormHost.ControlField<TreeView>(form, vehicle ? "treVehicles" : "treArmor");
				object selected = tree.SelectedNode.Tag;
				int items = list().Count;
				int nuyen = character.Nuyen;

				FormHost.Click(form, second);

				Assert.Equal(answers.Count, answered);
				Assert.Equal(items, list().Count);
				Assert.Equal(2 * Rounds, stack.Quantity);
				Assert.Equal(selected, tree.SelectedNode.Tag);
				Assert.Equal(stack.DisplayName, NodeText(form, stack));
				if (!vehicle)
					Assert.Empty(character.Armor.Last().Gear.Last().Children);
				if (mode == "Creation")
					return;

				Assert.True(character.Nuyen < nuyen);
				KarmaUndoTests.UndoLastExpense(form, character);

				Assert.Equal(nuyen, character.Nuyen);
				Assert.Equal(2 * Rounds - undone, stack.Quantity);
				Assert.Equal(stack.DisplayName, NodeText(form, stack));
			}, dialog => FormHost.Confirm<frmSelectWeaponCategory>(dialog, () => { })
				|| answered < answers.Count && answers[answered](dialog) && ++answered > 0,
			character => character.Nuyen = 10000, new[] { FormHost.IDYES });
		}

		// Gear joins the first of its kind, plugins or not.
		[Theory]
		[InlineData("Glasses", "Vision Enhancers", 1, "Tinted", true)]
		[InlineData("Goggles", "Vision Enhancers", 1, "Tinted", false)]
		[InlineData("Glasses", "Commlink", 1, "Tinted", false)]
		[InlineData("Glasses", "Vision Enhancers", 2, "Tinted", false)]
		[InlineData("Glasses", "Vision Enhancers", 1, "", false)]
		public void AStackIsOfOneKind(string name, string category, int rating, string extra, bool joins)
		{
			Func<string, string, int, string, Gear> make = (n, c, r, e) =>
				new Gear(new Character()) { Name = n, Category = c, MaxRating = 6, Rating = r, Extra = e };
			Gear other = make("Contacts", "Vision Enhancers", 1, "Tinted");
			Gear stack = make("Glasses", "Vision Enhancers", 1, "Tinted");
			stack.Children.Add(make("Smartlink", "Vision Enhancements", 0, ""));
			Gear later = make("Glasses", "Vision Enhancers", 1, "Tinted");

			Gear found = make(name, category, rating, extra).FindStack(new[] { other, stack, later });

			Assert.Same(joins ? stack : null, found);
		}

		internal static bool PickSuite(Form dialog, string suite)
		{
			return FormHost.Confirm<frmSelectCyberwareSuite>(dialog,
				() => FormHost.ControlField<ListBox>(dialog, "lstCyberware").SelectedItem = suite);
		}

		private static string NodeText(Form form, Gear gear)
		{
			return FormHost.Nodes(form).Single(node => gear.InternalId.Equals(node.Tag)).Text;
		}

		// The nexus dialogs have no button for another item.
		public static IEnumerable<object[]> AddAgainCases()
		{
			return Purchases.Where(row => row.Value.Items != null && !row.Key.EndsWith("Nexus"))
				.Select(row => new object[] { row.Key });
		}

		// Refused for lack of nuyen, the dialog comes back: the second pick is free.
		[Theory]
		[MemberData(nameof(AddAgainCases))]
		public void AnotherAfterARefusal(string name)
		{
			Purchase purchase = Purchases[name];
			List<Func<Form, bool>> answers = Answers(purchase.Setup);
			answers.Add(dialog => purchase.Step.Pick(dialog, new Choice { AddAgain = true }));
			answers.Add(dialog => purchase.Step.Pick(dialog, new Choice { Free = true }));
			int answered = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				foreach (Step step in purchase.Setup)
					Run(form, character, step);
				int before = purchase.Items(character).Count();

				Run(form, character, purchase.Step);

				Assert.Equal(answers.Count, answered);
				Assert.Equal(before + 1, purchase.Items(character).Count());
			}, dialog => answered < answers.Count && answers[answered](dialog) && ++answered > 0,
			character => character.Nuyen = 0);
			Assert.Contains(Title("Message_NotEnoughNuyen"),
				Assert.Single(result.DialogTexts, text => !text.EndsWith("-> answered")));
		}

		// Both weapons go under the one chosen first, not under each other.
		[Theory]
		[InlineData("Career", "WeaponUnderbarrel")]
		[InlineData("Career", "VehicleUnderbarrel")]
		[InlineData("Creation", "WeaponUnderbarrel")]
		[InlineData("Creation", "VehicleUnderbarrel")]
		public void AnotherUnderbarrelWeapon(string mode, string name)
		{
			Purchase purchase = Purchases[name];
			List<Func<Form, bool>> answers = Answers(purchase.Setup);
			answers.Add(dialog => purchase.Step.Pick(dialog, new Choice { Free = true, AddAgain = true }));
			answers.Add(dialog => purchase.Step.Pick(dialog, new Choice { Free = true }));
			int answered = 0;
			FormHost.Shared.OpenChecked(mode == "Career" ? Career : Creation, (form, character) =>
			{
				foreach (Step step in purchase.Setup)
					Run(form, character, step);
				int before = purchase.Items(character).Count();

				Run(form, character, purchase.Step);

				Assert.Equal(answers.Count, answered);
				Assert.Equal(before + 2, purchase.Items(character).Count());
			}, dialog => answered < answers.Count && answers[answered](dialog) && ++answered > 0);
		}

		// The retrofit replaces the obsolescence.
		private static string Retrofitted(Character character, string[] added)
		{
			string id = Assert.Single(added);
			List<VehicleMod> mods = character.Vehicles.Last().Mods;
			VehicleMod retrofit = mods.Single(mod => mod.InternalId == id);
			Assert.Equal("Retrofit", retrofit.Name);
			Assert.Equal(RetrofitPrice.ToString(), retrofit.Cost);
			Assert.DoesNotContain(mods, mod => mod.Name == "Obsolescent");
			return null;
		}

		private static void Run(Form form, Character character, Step step)
		{
			if (step.Select == null)
			{
				FormHost.Click(form, step.Handler);
				return;
			}
			TreeView tree = FormHost.ControlField<TreeView>(form, step.Tree);
			string id = step.Select(character);
			tree.SelectedNode = FormHost.Nodes(tree.Nodes).Single(node => id.Equals(node.Tag));
		}

		private static IEnumerable<Weapon> VehicleWeapons(Character character)
		{
			return character.Vehicles.SelectMany(v => v.Weapons.Concat(v.Mods.SelectMany(m => m.Weapons)));
		}

		private static IEnumerable<Gear> AccessoryGear(IEnumerable<Weapon> weapons)
		{
			return weapons.SelectMany(w => w.WeaponAccessories).SelectMany(a => a.Gear);
		}

		private static IEnumerable<string> Ids(IEnumerable<CatalogEntity> items)
		{
			return items.Select(item => item.InternalId);
		}

		// Every equipment class has its own DisplayNameShort, the base class none.
		private static string ShortName(CatalogEntity item)
		{
			return (string)item.GetType().GetProperty("DisplayNameShort").GetValue(item);
		}

		private static Purchase Buys(Step[] setup, string handler, Picker pick, NuyenExpenseType type,
			string reason, int price, Func<Character, IEnumerable<CatalogEntity>> items)
		{
			return new Purchase
			{
				Setup = setup, Step = Buy(handler, pick), Type = type, Price = price,
				UndoQuantity = type.ToString().EndsWith("Gear") ? 1 : 0,
				Keys = c => Ids(items(c)), Items = items,
				Reason = (c, id) => Title("String_Expense" + reason) + " "
					+ ShortName(items(c).Single(item => item.InternalId == id)),
			};
		}

		// A forbidden part may need another parent.
		private static void Forbidden(string name, Picker pick, int price, Step[] setup = null)
		{
			Purchase restricted = Purchases[name];
			Purchases.Add(name + "Forbidden", new Purchase
			{
				Setup = setup ?? restricted.Setup, Step = Buy(restricted.Step.Handler, pick),
				Outcomes = new[] { Outcome.Accepted }, Type = restricted.Type, Price = price,
				UndoQuantity = restricted.UndoQuantity,
				Keys = restricted.Keys, Reason = restricted.Reason,
			});
		}

		private static List<Func<Form, bool>> Answers(Step[] setup)
		{
			return setup.Where(step => step.Pick != null).Select(step =>
				(Func<Form, bool>)(dialog => step.Pick(dialog, new Choice { Free = true }))).ToList();
		}

		private static Step[] Then(Step[] before, params Step[] steps)
		{
			return before.Concat(steps).ToArray();
		}

		private static Step Buy(string handler, Picker pick)
		{
			return new Step { Handler = handler, Pick = pick };
		}

		private static Step Select(string tree, Func<Character, string> id)
		{
			return new Step { Tree = tree, Select = id };
		}

		private static Picker Pick<T>(string list, string category, string item) where T : Form
		{
			return (dialog, choice) => FormHost.Confirm<T>(dialog, () =>
			{
				EquipmentForm.Pick(dialog, list, category, item, choice.Markup, choice.Free);
				if (choice.Quantity != 1)
					FormHost.ControlField<NumericUpDown>(dialog, "nudGearQty").Value = choice.Quantity;
			}, choice.AddAgain ? "cmdOKAdd_Click" : "cmdOK_Click");
		}
	}
}
