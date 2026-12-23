using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Buying equipment for nuyen in career mode: price, check and booking.
	[Collection(AppHost.Collection)]
	public class NuyenPurchaseTests
	{
		private const string Career = @"Horizon Adventures\Fistful of Credsticks\Bandril.chum";
		// - neither factor is the default 1, and they differ
		// - a price with the wrong factor or without the markup shows
		private const int RestrictedFactor = 3;
		private const int ForbiddenFactor = 5;
		private const int Markup = 10;
		private const int RetrofitPercent = 30;
		private const int LifestyleCost = 1000;

		// - NotEnoughNuyen holds one nuyen less than the price
		// - Accepted and Free hold the exact price
		public enum Outcome { NotEnoughNuyen, Accepted, Free }

		// Answers only its own kind of dialog.
		private delegate bool Picker(Form dialog, int markup, bool free);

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
			// Purchases here are free: each leaves the node selected that the next step needs.
			internal Step[] Setup;
			internal Step Step;
			internal bool CanBeFree = true;
			internal Action<Character> Prepare = character => { };
			// Null: the entry has no undo.
			internal NuyenExpenseType? Type;
			internal string Reason;
			internal int Price;
			// What the purchase adds, one string each.
			internal Func<Character, IEnumerable<string>> Keys;
			// The undo's object id, found among the added keys.
			internal Func<Character, string[], string> Booked = (character, added) => Assert.Single(added);
		}

		private static readonly Picker ArmorJacket = Pick<frmSelectArmor>("lstArmor", "Armor",
			"Armor Jacket");
		private static readonly Picker Predator = Pick<frmSelectWeapon>("lstWeapon", "Heavy Pistols",
			"Ares Predator IV");
		private static readonly Picker Ford = Pick<frmSelectVehicle>("lstVehicle", "Drones: Medium",
			"Ford LEBD-1 (Medium)");
		private static readonly Picker Watcher = Pick<frmSelectVehicle>("lstVehicle", "Drones: Small",
			"Yamatetsu Watcher 4890 (Small)");
		private static readonly Picker SelfDestruct = Pick<frmSelectVehicleMod>("lstMod", null,
			"Advanced Safety, Self-Destruct");
		private static readonly Picker Smartgun = Pick<frmSelectWeaponAccessory>("lstAccessory", null,
			"Smartgun System, External");
		private static readonly Picker GelPacks = Pick<frmSelectArmorMod>("lstMod", null, "Gel Packs");
		private static readonly Picker AmmoBins = Pick<frmSelectVehicleMod>("lstMod", null, "Ammo Bins");
		private static readonly Picker Smartlink = Pick<frmSelectGear>("lstGear", "Vision Enhancements",
			"Smartlink");
		// The vehicle's dialog lists no gear with a capacity in brackets.
		private static readonly Picker VoiceMask = Pick<frmSelectGear>("lstGear", "Miscellaneous Electronics",
			"Voice Mask");
		private static readonly Picker MetaLink = Pick<frmSelectGear>("lstGear", "Commlink", "Meta Link");
		private static readonly Picker HeadCommlink = Pick<frmSelectCyberware>("lstCyberware", "Headware",
			"Commlink");
		private static readonly Picker Holster = Pick<frmSelectCyberware>("lstCyberware",
			"Cyberlimb Accessory", "Cyber Holster");
		private static readonly Picker Nexus = (dialog, markup, free) => FormHost.Confirm<frmSelectNexus>(
			dialog, () => EquipmentForm.SetMarkupAndFree(dialog, markup, free));
		// No limb in it: a side to choose would ask after the purchase.
		private static readonly Picker Signifier = (dialog, markup, free) =>
			FormHost.Confirm<frmSelectCyberwareSuite>(dialog, () => FormHost.ControlField<ListBox>(
				dialog, "lstCyberware").SelectedItem = "Saeder-Krupp Signifier Prime Basic");
		private static readonly Picker Percent = (dialog, markup, free) => FormHost.Confirm<frmSelectNumber>(
			dialog, () => FormHost.ControlField<NumericUpDown>(dialog, "nudNumber").Value = RetrofitPercent);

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

		// One row per handler that buys for nuyen, grouped by how its price is computed.
		private static readonly Dictionary<string, Purchase> Purchases = new Dictionary<string, Purchase>
		{
			// The whole item: cost, markup, factor.
			{ "Armor", Buys(None, "cmdAddArmor_Click", ArmorJacket, NuyenExpenseType.AddArmor,
				"PurchaseArmor", 990, c => c.Armor) },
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
			{ "WeaponMod", Buys(Weapon, "tsWeaponAddModification_Click", SelfDestruct,
				NuyenExpenseType.AddWeaponMod, "PurchaseWeaponMod", 1650,
				c => c.Weapons.SelectMany(w => w.WeaponMods)) },
			{ "WeaponAccessory", Buys(Weapon, "tsWeaponAddAccessory_Click", Smartgun,
				NuyenExpenseType.AddWeaponAccessory, "PurchaseWeaponAccessory", 1320,
				c => c.Weapons.SelectMany(w => w.WeaponAccessories)) },
			{ "ArmorMod", Buys(Armor, "tsAddArmorMod_Click", GelPacks, NuyenExpenseType.AddArmorMod,
				"PurchaseArmorMod", 4950, c => c.Armor.SelectMany(a => a.ArmorMods)) },
			{ "VehicleMod", Buys(Drone, "tsVehicleAddMod_Click", AmmoBins, NuyenExpenseType.AddVehicleMod,
				"PurchaseVehicleMod", 660, c => c.Vehicles.SelectMany(v => v.Mods)) },
			{ "VehicleWeaponMod", Buys(DroneWeapon, "tsVehicleAddWeaponModification_Click", SelfDestruct,
				NuyenExpenseType.AddVehicleWeaponMod, "PurchaseVehicleWeaponMod", 1650,
				c => VehicleWeapons(c).SelectMany(w => w.WeaponMods)) },
			{ "VehicleWeaponAccessory", Buys(DroneWeapon, "tsVehicleAddWeaponAccessory_Click", Smartgun,
				NuyenExpenseType.AddVehicleWeaponAccessory, "PurchaseVehicleWeaponAccessory", 1320,
				c => VehicleWeapons(c).SelectMany(w => w.WeaponAccessories)) },
			// - gear inside another item: cost and factor
			// - the dialog shows the price with the markup, these handlers book it without
			{ "VehicleGear", Buys(Drone, "tsVehicleAddGear_Click", VoiceMask, NuyenExpenseType.AddVehicleGear,
				"PurchaseVehicleGear", 1500, c => c.Vehicles.SelectMany(v => v.Gear)) },
			{ "VehicleSensorPlugin", Buys(DroneSensor, "tsVehicleSensorAddAsPlugin_Click", Smartlink,
				NuyenExpenseType.AddVehicleGear, "PurchaseVehicleGear", 1500,
				c => c.Vehicles.SelectMany(v => v.Gear).SelectMany(g => g.Children)) },
			{ "CyberwareGear", Buys(Cyberware, "tsCyberwareAddGear_Click", MetaLink,
				NuyenExpenseType.AddCyberwareGear, "PurchaseCyberwearGear", 100,
				c => c.Cyberware.SelectMany(w => w.Gear)) },
			{ "CyberwareGearPlugin", Buys(CyberwareGear, "tsCyberwareGearMenuAddAsPlugin_Click", Smartlink,
				NuyenExpenseType.AddCyberwareGear, "PurchaseCyberwearGear", 1500,
				c => c.Cyberware.SelectMany(w => w.Gear).SelectMany(g => g.Children)) },
			{ "WeaponAccessoryGear", Buys(WeaponAccessory, "tsWeaponAccessoryAddGear_Click", Smartlink,
				NuyenExpenseType.AddWeaponGear, "PurchaseWeaponGear", 1500,
				c => AccessoryGear(c.Weapons)) },
			{ "WeaponAccessoryGearPlugin", Buys(WeaponAccessoryGear,
				"tsWeaponAccessoryGearMenuAddAsPlugin_Click", Smartlink,
				NuyenExpenseType.AddWeaponGear, "PurchaseWeaponGear", 1500,
				c => AccessoryGear(c.Weapons).SelectMany(g => g.Children)) },
			{ "VehicleWeaponAccessoryGear", Buys(DroneWeaponAccessory,
				"tsVehicleWeaponAccessoryAddGear_Click", Smartlink,
				NuyenExpenseType.AddWeaponGear, "PurchaseWeaponGear", 1500,
				c => AccessoryGear(VehicleWeapons(c))) },
			{ "VehicleWeaponAccessoryGearPlugin", Buys(DroneWeaponAccessoryGear,
				"tsVehicleWeaponAccessoryGearMenuAddAsPlugin_Click", Smartlink,
				NuyenExpenseType.AddWeaponGear, "PurchaseWeaponGear", 1500,
				c => AccessoryGear(VehicleWeapons(c)).SelectMany(g => g.Children)) },
			// A nexus: the price of the dialog's default choices, factor.
			{ "GearNexus", Buys(None, "tsGearAddNexus_Click", Nexus, NuyenExpenseType.AddGear,
				"PurchaseGear", 975, c => c.Gear) },
			{ "VehicleNexus", Buys(Drone, "tsVehicleAddNexus_Click", Nexus, NuyenExpenseType.AddVehicleGear,
				"PurchaseVehicleGear", 975, c => c.Vehicles.SelectMany(v => v.Gear)) },
			// Cyberware: cost with grade, factor.
			{ "Cyberware", Buys(None, "cmdAddCyberware_Click", Holster, NuyenExpenseType.AddCyberware,
				"PurchaseCyberware", 6000, c => c.Cyberware) },
			{ "VehicleCyberware", Buys(DroneArm, "tsVehicleAddCyberware_Click", Holster,
				NuyenExpenseType.AddVehicleModCyberware, "PurchaseVehicleCyberware", 6000,
				c => c.Vehicles.SelectMany(v => v.Mods).SelectMany(m => m.Cyberware)) },
			// Gear and armor gear: cost, markup, factor.
			{ "Gear", Buys(None, "cmdAddGear_Click", Smartlink, NuyenExpenseType.AddGear,
				"PurchaseGear", 1650, c => c.Gear) },
			{ "ArmorGear", Buys(Armor, "tsAddArmorGear_Click", Smartlink, NuyenExpenseType.AddArmorGear,
				"PurchaseArmorGear", 1650, c => c.Armor.SelectMany(a => a.Gear)) },
			// - no factor, no free box
			// - the suite and the retrofit book no undo
			{ "CyberwareSuite", new Purchase {
				Setup = None, Step = Buy("mnuSpecialAddCyberwareSuite_Click", Signifier),
				CanBeFree = false, Reason = "String_ExpensePurchaseCyberwareSuite", Price = 67500,
				Keys = c => Ids(c.Cyberware),
				Booked = (c, added) => { Assert.NotEmpty(added); return null; } } },
			{ "VehicleRetrofit", new Purchase {
				Setup = new[] { Buy("cmdAddVehicle_Click", Watcher), Select("treVehicles",
					c => c.Vehicles.Last().Mods.Single(mod => mod.Name == "Obsolescent").InternalId) },
				Step = Buy("cmdDeleteVehicle_Click", Percent), CanBeFree = false,
				Reason = "String_ExpenseVehicleRetrofit", Price = 405,
				Keys = c => Ids(c.Vehicles.SelectMany(v => v.Mods)), Booked = (c, added) => null } },
			// The fixture's only lifestyle costs nothing.
			{ "LifestyleMonth", new Purchase {
				Setup = new[] { Select("treLifestyles", c => c.Lifestyles.First().InternalId) },
				Step = new Step { Handler = "cmdIncreaseLifestyleMonths_Click" }, CanBeFree = false,
				Prepare = c => c.Lifestyles.First().Cost = LifestyleCost,
				Type = NuyenExpenseType.IncreaseLifestyle, Reason = "String_ExpenseLifestyle",
				Price = LifestyleCost,
				Keys = c => c.Lifestyles.Select(l => l.Name + " " + l.Months),
				Booked = (c, added) => c.Lifestyles.First().Name } },
		};

		public static IEnumerable<object[]> Cases()
		{
			return from string name in Purchases.Keys
				from Outcome outcome in Enum.GetValues(typeof(Outcome))
				where outcome != Outcome.Free || Purchases[name].CanBeFree
				select new object[] { name, outcome };
		}

		[Theory]
		[MemberData(nameof(Cases))]
		public void APurchase(string name, Outcome outcome)
		{
			Purchase purchase = Purchases[name];
			int nuyen = outcome == Outcome.NotEnoughNuyen ? purchase.Price - 1 : purchase.Price;
			List<Func<Form, bool>> answers = purchase.Setup.Where(step => step.Pick != null)
				.Select(step => (Func<Form, bool>)(dialog => step.Pick(dialog, 0, true))).ToList();
			if (purchase.Step.Pick != null)
				answers.Add(dialog => purchase.Step.Pick(dialog, Markup, outcome == Outcome.Free));
			int answered = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				foreach (Step step in purchase.Setup)
					Run(form, character, step);
				int entries = character.ExpenseEntries.Count;
				string[] before = purchase.Keys(character).ToArray();

				Run(form, character, purchase.Step);

				Assert.Equal(answers.Count, answered);
				string[] added = purchase.Keys(character).Except(before).ToArray();
				if (outcome == Outcome.NotEnoughNuyen)
				{
					Assert.Empty(added);
					Assert.Equal(nuyen, character.Nuyen);
					Assert.Equal(entries, character.ExpenseEntries.Count);
					return;
				}
				string id = purchase.Booked(character, added);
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
				Assert.StartsWith(KarmaRaiseTests.Title(purchase.Reason).Replace("{0}", ""), entry.Reason);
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
				Assert.Contains(KarmaRaiseTests.Title("Message_NotEnoughNuyen"), Assert.Single(unanswered));
			else
				Assert.Empty(unanswered);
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
			tree.SelectedNode = Nodes(tree.Nodes).Single(node => id.Equals(node.Tag));
		}

		private static IEnumerable<TreeNode> Nodes(TreeNodeCollection nodes)
		{
			return nodes.Cast<TreeNode>().SelectMany(node => new[] { node }.Concat(Nodes(node.Nodes)));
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

		private static Purchase Buys(Step[] setup, string handler, Picker pick, NuyenExpenseType type,
			string reason, int price, Func<Character, IEnumerable<CatalogEntity>> items)
		{
			return new Purchase
			{
				Setup = setup, Step = Buy(handler, pick), Type = type, Reason = "String_Expense" + reason,
				Price = price, Keys = c => Ids(items(c)),
			};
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
			return (dialog, markup, free) => FormHost.Confirm<T>(dialog,
				() => EquipmentForm.Pick(dialog, list, category, item, markup, free));
		}
	}
}
