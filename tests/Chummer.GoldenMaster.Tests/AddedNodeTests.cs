using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - each way to add a simple item, then the same character opened again: both trees must agree
	[Collection(AppHost.Collection)]
	public class AddedNodeTests
	{
		private const string Creation = Fixtures.MagicianInCreation;
		private const string Career = Fixtures.Magician;
		private const string Kit = "Probe Kit";
		private const string KitCategory = "Gear Kits";
		private const string Military = "Military, Security and Medical Craft";

		private static readonly string[] Trees = { "treSpells", "treMartialArts", "treMetamagic", "treLifestyles",
			"treComplexForms", "treCritterPowers", "treArmor", "treWeapons", "treQualities" };

		private static readonly Dictionary<string, Action<Form>> Ways = new Dictionary<string, Action<Form>>
		{
			{ "spell", form => FormHost.Click(form, "cmdAddSpell_Click") },
			{ "designed spell", form => FormHost.Click(form, "tsCreateSpell_Click") },
			{ "martial art", form => FormHost.Click(form, "cmdAddMartialArt_Click") },
			{ "maneuver", form => FormHost.Click(form, "cmdAddManeuver_Click") },
			{ "advantage", LearningForm.ClickAddAdvantage },
			{ "metamagic", form => FormHost.Click(form, "cmdAddMetamagic_Click") },
			{ "lifestyle", form => FormHost.Click(form, "cmdAddLifestyle_Click") },
			{ "advanced lifestyle", form => FormHost.Click(form, "tsAdvancedLifestyle_Click") },
			{ "bolt hole", form => FormHost.Click(form, "tsBoltHole_Click") },
			{ "safehouse", form => FormHost.Click(form, "tsSafehouse_Click") },
			// Last: it leaves the character with MAG 1.
			{ "cyberzombie", form =>
			{
				Character character = FormHost.CharacterOf(form);
				character.Cyberware.Add(new Cyberware(character)
				{
					Name = "Invoked Memory Stimulator", ESS = "7", Capacity = "0", Cost = "0", Avail = "0",
					Grade = GlobalOptions.CyberwareGrades.GetGrade("Standard"),
				});
				FormHost.Click(form, "mnuSpecialCyberzombie_Click");
			} },
		};

		private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
		{
			{ "spell", "Manabolt" },
			{ "designed spell", "Homemade" },
			{ "martial art", "Boxing" },
			{ "maneuver", "Clinch" },
			{ "advantage", "+1 DV on Club attacks" },
			{ "metamagic", "Quickening" },
			{ "lifestyle", "Low" },
			{ "advanced lifestyle", "Own" },
			{ "bolt hole", "Own" },
			{ "safehouse", "Own" },
			{ "cyberzombie", "Dual Natured, Immunity (Normal Weapons), Cyberzombie Lifestyle Addition" },
		};

		// One open form for all ways: opening it takes most of the time.
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnAddedItemLooksAsAfterReopening(string fixture)
		{
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>(Ways);
			Dictionary<string, string> pinned = new Dictionary<string, string>(Names);
			// The career form has no paste for a lifestyle.
			if (fixture == Creation)
			{
				ways.Add("pasted lifestyle", form => CopyAndPaste(form, "treLifestyles",
					FormHost.CharacterOf(form).Lifestyles.First(lifestyle => lifestyle.Name == "Low").InternalId));
				pinned.Add("pasted lifestyle", "Low");
			}

			AssertAdded(fixture, pinned, ways, Answer);
		}

		[Theory]
		[InlineData(Fixtures.TechnomancerInCreation)]
		[InlineData(Fixtures.Technomancer)]
		public void AnAddedComplexFormOrPowerLooksAsAfterReopening(string fixture)
		{
			string power = null;
			Action<Form, string> addPower = (form, name) =>
			{
				power = name;
				FormHost.Click(form, "cmdAddCritterPower_Click");
			};
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "complex form", form => FormHost.Click(form, "cmdAddComplexForm_Click") },
				{ "option", form =>
				{
					KarmaPurchaseTests.OpenAndPick(form, "treComplexForms",
						FormHost.CharacterOf(form).TechPrograms.Single(program => program.Name == "Knowsoft").InternalId);
					FormHost.Click(form, "tsAddComplexFormOption_Click");
				} },
				{ "rated power", form => addPower(form, "Armor (Ballistic)") },
				{ "weakness", form => addPower(form, "Allergy") },
				{ "infected", form => FormHost.Click(form, "cmdAddQuality_Click") },
				{ "free sprite", form =>
				{
					FormHost.Click(form, "mnuSpecialConvertToFreeSprite_Click");
					Assert.False(FormHost.CharacterOf(form).CritterPowers.Single(entry => entry.Name == "Denial").CountTowardsLimit);
				} },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "complex form", "Knowsoft (Rating 1) (Test)" },
				{ "option", "Limitation (Test)" },
				{ "rated power", "Armor (Ballistic) (2)" },
				{ "weakness", "Allergy (Test)" },
				{ "infected", "Allergy (Sunlight, Mild), Dietary Requirement (Metahuman Flesh), Dual Natured, "
					+ "Enhanced Senses (Hearing, Smell), Natural Weapon (Claws: (STR/2+1)P, AP 0), "
					+ "Reduced Senses (Blind), Distinctive Style, Infected: Ghoul" },
				{ "free sprite", "Denial" },
			};

			AssertAdded(fixture, pinned, ways, dialog =>
				LearningForm.PickProgram(dialog, "Knowsoft")
				|| FormHost.Pick<frmSelectProgramOption>(dialog, "lstOptions", "Limitation")
				|| FormHost.Confirm<frmSelectCritterPower>(dialog, () => PickPower(dialog, power))
				|| KarmaPurchaseTests.PickQuality(dialog, "Infected: Ghoul", "Positive")
				|| FormHost.EnterText(dialog));
		}

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnAddedArmorOrModLooksAsAfterReopening(string fixture)
		{
			Selection wanted = new Selection();
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "helmet with mods and gear", form =>
					wanted.Click(form, "cmdAddArmor_Click", "Helmets and Shields", "Bunker Gear Helmet") },
				{ "armor", form => wanted.Click(form, "cmdAddArmor_Click", "Military Grade Armor", "Light Military Armor") },
				{ "mod with a weapon", form => wanted.Click(form, "tsAddArmorMod_Click", null, "Integrated Weapon: Light Pistol") },
				{ "mod with a choice", form => wanted.Click(form, "tsAddArmorMod_Click", null, "Feywear (Inspired)") },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "helmet with mods and gear", "Bunker Gear Helmet, Chemical Protection (Rating 4), "
					+ "Fire Resistance (Rating 6), Flare Compensation, Gas Mask, Low Light, Thermographic" },
				{ "armor", "Light Military Armor, Biomonitor" },
				{ "mod with a weapon", "Integrated Weapon: Light Pistol, Light Pistol, Smartgun System" },
				{ "mod with a choice", "Feywear (Inspired) (Test)" },
			};

			AssertAdded(fixture, pinned, ways, dialog =>
				EquipmentForm.PickArmor(dialog, wanted.Category, wanted.Item, true)
				|| EquipmentForm.PickArmorMod(dialog, wanted.Item, true)
				|| FormHost.EnterText(dialog));
		}

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnAddedImplantLooksAsAfterReopening(string fixture)
		{
			Selection wanted = new Selection();
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "eyes with a built-in part", form => wanted.Click(form, "cmdAddCyberware_Click", "Eyeware", "Cybereyes Basic System") },
				{ "plugin", form => wanted.Click(form, "tsCyberwareAddAsPlugin_Click", "Eyeware", "Eye Laser Designator") },
				{ "implant with a weapon", form => wanted.Click(form, "cmdAddCyberware_Click", "Bodyware", "Bone Lacing (Aluminum)") },
				{ "implant with a choice", form => wanted.Click(form, "cmdAddCyberware_Click", "Cyberlimb", "Obvious Full Arm") },
				{ "bioware", form => wanted.Click(form, "cmdAddBioware_Click", "Basic", "Orthoskin") },
				{ "suite", form => FormHost.Click(form, "mnuSpecialAddCyberwareSuite_Click") },
				{ "drone", form => FormHost.Click(form, "cmdAddVehicle_Click") },
				{ "weapon in its arm", form =>
				{
					FormHost.Pick(form, "treVehicles", FormHost.CharacterOf(form).Vehicles.Last().Mods
						.First(mod => mod.Name == "Mechanical Arm").InternalId);
					wanted.Click(form, "tsVehicleAddCyberware_Click", "Cyberweapon", "Spur");
				} },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "eyes with a built-in part", "Cybereyes Basic System (Rating 1), Eye Recording Unit, Image Link" },
				{ "plugin", "Eye Laser Designator" },
				{ "implant with a weapon", "Bone Lacing (Aluminum), Aluminum Bone Lacing" },
				{ "implant with a choice", "Obvious Full Arm (Left)" },
				{ "bioware", "Orthoskin (Rating 1)" },
				{ "suite", "Auto-Injector (Reusable) (Rating 6), Biomonitor, Cybereyes Basic System (Rating 3), "
					+ "Muscle Replacement (Rating 1), Reaction Enhancers (Rating 1), Spur, Spur, Eye Recording Unit, "
					+ "Flare Compensation, Image Link, Low-Light Vision, Smartlink, Thermographic Vision, "
					+ "Vision Enhancement (Rating 2), Vision Magnification, Spur, Spur" },
				{ "drone", "Ford LEBD-1 (Medium), Improved Takeoff and Landing Level 2, Mechanical Arm, "
					+ "Medium Drone Sensor, Weapon Mount (Normal, External, Fixed, Remote)" },
				{ "weapon in its arm", "Spur, Spur" },
			};

			AssertAdded(fixture, pinned, ways, dialog =>
				EquipmentForm.PickCyberware(dialog, wanted.Category, wanted.Item, true)
				|| EquipmentForm.PickDrone(dialog)
				|| NuyenPurchaseTests.PickSuite(dialog, "Urban Kshatriya Alpha")
				|| EquipmentForm.AcceptSide(dialog), "treCyberware", "treVehicles");
		}

		// - no shipped quality brings another one that has a weapon
		// - no shipped gear for an accessory has one either
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AWeaponFromGearOrAQualityLooksAsAfterReopening(string fixture)
		{
			Selection wanted = new Selection();
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "grenade", form => wanted.Click(form, "cmdAddGear_Click", "Ammunition", "Grenade: Fragmentation") },
				{ "gear with a modded weapon", form => wanted.Click(form, "cmdAddGear_Click", "B&E Gear", "Monofilament Chainsaw") },
				{ "quality", form => wanted.Click(form, "cmdAddQuality_Click", "Positive", "Fangs") },
				{ "forced quality", form => wanted.Click(form, "cmdAddQuality_Click", "Positive", "Probe Beak") },
				{ "gear in an accessory", form =>
				{
					wanted.Click(form, "cmdAddWeapon_Click", "Heavy Pistols", "Ares Predator IV");
					FormHost.Pick(form, "treWeapons", FormHost.CharacterOf(form).Weapons.Last().InternalId);
					wanted.Click(form, "tsWeaponAddAccessory_Click", null, "Smartgun System, External");
					FormHost.Pick(form, "treWeapons",
						FormHost.CharacterOf(form).Weapons.Last().WeaponAccessories.Last().InternalId);
					wanted.Click(form, "tsWeaponAccessoryAddGear_Click", "Vision Enhancements", "Probe Scope");
				} },
				{ "plugin in armor gear", form =>
				{
					wanted.Click(form, "cmdAddArmor_Click", "Military Grade Armor", "Light Military Armor");
					Armor armor = FormHost.CharacterOf(form).Armor.Last();
					FormHost.Pick(form, "treArmor", armor.InternalId);
					wanted.Click(form, "tsAddArmorGear_Click", "Commlink", "Meta Link");
					FormHost.Pick(form, "treArmor", armor.Gear.Last().InternalId);
					wanted.Click(form, "tsArmorGearAddAsPlugin_Click", "Commlink Option", "Stun Gas Deployment");
				} },
				{ "natural weapon", form => FormHost.Click(form, "tsCreateNaturalWeapon_Click") },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "grenade", "Grenade: Fragmentation" },
				{ "gear with a modded weapon", "Monofilament Chainsaw, DP Penalty (Rating 2)" },
				{ "quality", "Fangs, Fangs" },
				{ "forced quality", "Probe Beak, Raptor Beak, Raptor Beak" },
				{ "gear in an accessory", "Ares Predator IV, Monofilament Chainsaw, DP Penalty (Rating 2), "
					+ "Smartgun System, Smartgun System, External, Probe Scope" },
				{ "plugin in armor gear", "Light Military Armor, Biomonitor, Meta Link, Stun Gas Deployment, Commlink: Stun Gas Deployment" },
				{ "natural weapon", "Probe Claws" },
			};
			if (fixture == Creation)
			{
				Func<Form, string> chainsaw = form =>
					FormHost.CharacterOf(form).Gear.Last(gear => gear.Name == "Monofilament Chainsaw").InternalId;
				ways.Add("pasted gear with a weapon", form => CopyAndPaste(form, "treGear", chainsaw(form)));
				ways.Add("the same into an armor", form => CopyAndPaste(form, "treGear", chainsaw(form),
					"treArmor", FormHost.CharacterOf(form).Armor.Last().InternalId));
				ways.Add("the same into an accessory", form =>
				{
					WeaponAccessory holder = FormHost.CharacterOf(form).Weapons.Last(weapon => weapon.Name == "Ares Predator IV")
						.WeaponAccessories.Last();
					CopyAndPaste(form, "treWeapons", holder.Gear.Single().InternalId, "treWeapons", holder.InternalId);
				});
				pinned.Add("pasted gear with a weapon", "Monofilament Chainsaw, DP Penalty (Rating 2)");
				pinned.Add("the same into an armor", "Monofilament Chainsaw, Monofilament Chainsaw, DP Penalty (Rating 2)");
				pinned.Add("the same into an accessory", "Monofilament Chainsaw, DP Penalty (Rating 2), Probe Scope");
			}
			// Only career mode swaps, and it takes the weapon of the old quality away.
			if (fixture == Career)
			{
				Action<Form, string, string> swap = (form, old, chosen) =>
				{
					FormHost.Pick(form, "treQualities",
						FormHost.CharacterOf(form).Qualities.Single(quality => quality.Name == old).InternalId);
					wanted.Click(form, "cmdSwapQuality_Click", "Positive", chosen);
				};
				ways.Add("swapped quality", form =>
				{
					swap(form, "Fangs", "Probe Horns");
					Assert.DoesNotContain(FormHost.CharacterOf(form).Weapons, weapon => weapon.Name == "Fangs");
				});
				ways.Add("swapped for a quality with a weapon", form => swap(form, "Probe Horns", "Retractable Claws"));
				pinned.Add("swapped quality", "Goring Horns, Probe Horns, Goring Horns");
				pinned.Add("swapped for a quality with a weapon", "Retractable Claws, Retractable Claws");
			}

			Func<string, string, string> forcing = (name, forced) => "<quality><name>" + name + "</name><bp>5</bp>"
				+ "<category>Positive</category><bonus /><addqualities><addquality>" + forced + "</addquality></addqualities>"
				+ "<source>SR4</source><page>1</page></quality>";
			string scope = "<gear><name>Probe Scope</name><category>Vision Enhancements</category><rating>0</rating>"
				+ "<capacity>0</capacity><avail>0</avail><cost>0</cost><addweapon>Monofilament Chainsaw</addweapon>"
				+ "<source>SR4</source><page>1</page></gear>";
			KitForm.With(forcing("Probe Beak", "Raptor Beak"), beak => KitForm.With(forcing("Probe Horns", "Goring Horns"), horns =>
				KitForm.With(scope, gear => AssertAdded(fixture, pinned, ways, dialog =>
					EquipmentForm.PickGear(dialog, wanted.Category, wanted.Item, true)
					|| EquipmentForm.PickArmor(dialog, wanted.Category, wanted.Item, true)
					|| EquipmentForm.PickWeapon(dialog, wanted.Category, wanted.Item, true)
					|| EquipmentForm.PickWeaponAccessory(dialog, wanted.Item, true)
					|| FormHost.Confirm<frmNaturalWeapon>(dialog,
						() => FormHost.ControlField<TextBox>(dialog, "txtName").Text = "Probe Claws")
					|| KarmaPurchaseTests.PickQuality(dialog, wanted.Item, wanted.Category)), "gear.xml", "/chummer/gears"),
				"qualities.xml", "/chummer/qualities"), "qualities.xml", "/chummer/qualities");
		}

		// The programs bring plugins along: these get the menu and the text as well.
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnAddedGearLooksAsAfterReopening(string fixture)
		{
			Selection wanted = new Selection();
			bool hacked = false;
			const string analyze = "Analyze (Rating 1), Copy Protection (Rating 1), Registration";
			Action<Form, string, string, string, string, string> to = (form, tree, holder, handler, category, item) =>
			{
				FormHost.Pick(form, tree, holder);
				wanted.Click(form, handler, category, item);
			};
			Func<Form, Vehicle> vehicle = form => FormHost.CharacterOf(form).Vehicles.Last();
			Func<Form, Cyberware> head = form => FormHost.CharacterOf(form).Cyberware.Last();
			Func<Form, Weapon> mounted = form => WeaponAdditionTests.MountedWeapon(FormHost.CharacterOf(form));
			Func<Weapon, WeaponAccessory> smartgun = weapon => weapon.WeaponAccessories.Last();
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "program", form => wanted.Click(form, "cmdAddGear_Click", "Matrix Programs", "Analyze") },
				{ "hacked program", form =>
				{
					hacked = true;
					wanted.Click(form, "cmdAddGear_Click", "Matrix Programs", "Stealth");
					hacked = false;
				} },
				{ "commlink", form => wanted.Click(form, "cmdAddGear_Click", "Commlink", "Meta Link") },
				{ "plugin", form => to(form, "treGear", FormHost.CharacterOf(form).Gear.Last().InternalId,
					"tsGearAddAsPlugin_Click", "Matrix Programs", "Edit") },
				{ "vehicle", form => wanted.Click(form, "cmdAddVehicle_Click", "Drones: Medium", "Ford LEBD-1 (Medium)") },
				{ "vehicle gear", form => to(form, "treVehicles", vehicle(form).InternalId,
					"tsVehicleAddGear_Click", "Commlink", "Meta Link") },
				{ "vehicle gear plugin", form => to(form, "treVehicles", vehicle(form).Gear.Last().InternalId,
					"tsVehicleSensorAddAsPlugin_Click", "Matrix Programs", "Analyze") },
				{ "implant", form => wanted.Click(form, "cmdAddCyberware_Click", "Headware", "Commlink") },
				{ "implant gear", form => to(form, "treCyberware", head(form).InternalId,
					"tsCyberwareAddGear_Click", "Commlink", "Meta Link") },
				{ "implant gear plugin", form => to(form, "treCyberware", head(form).Gear.Last().InternalId,
					"tsCyberwareGearMenuAddAsPlugin_Click", "Matrix Programs", "Analyze") },
				{ "plugin in that plugin", form => to(form, "treCyberware", head(form).Gear.Last().Children.Last().InternalId,
					"tsCyberwareGearMenuAddAsPlugin_Click", "Program Options", "Ergonomic") },
				{ "weapon", form => wanted.Click(form, "cmdAddWeapon_Click", "Heavy Pistols", "Ares Predator IV") },
				{ "accessory", form => to(form, "treWeapons", FormHost.CharacterOf(form).Weapons.Last().InternalId,
					"tsWeaponAddAccessory_Click", null, "Smartgun System, External") },
				{ "accessory gear", form => to(form, "treWeapons", smartgun(FormHost.CharacterOf(form).Weapons.Last()).InternalId,
					"tsWeaponAccessoryAddGear_Click", "Vision Enhancements", "Low Light") },
				{ "accessory gear plugin", form => to(form, "treWeapons",
					smartgun(FormHost.CharacterOf(form).Weapons.Last()).Gear.Last().InternalId,
					"tsWeaponAccessoryGearMenuAddAsPlugin_Click", "Vision Enhancements", "Smartlink") },
				{ "mounted weapon", form => to(form, "treVehicles",
					vehicle(form).Mods.First(mod => mod.Name.StartsWith("Weapon Mount")).InternalId,
					"tsVehicleAddWeaponWeapon_Click", "Heavy Pistols", "Ares Predator IV") },
				{ "its accessory", form => to(form, "treVehicles", mounted(form).InternalId,
					"tsVehicleAddWeaponAccessory_Click", null, "Smartgun System, External") },
				{ "its gear", form => to(form, "treVehicles", smartgun(mounted(form)).InternalId,
					"tsVehicleWeaponAccessoryAddGear_Click", "Vision Enhancements", "Low Light") },
				{ "its gear plugin", form => to(form, "treVehicles", smartgun(mounted(form)).Gear.Last().InternalId,
					"tsVehicleWeaponAccessoryGearMenuAddAsPlugin_Click", "Vision Enhancements", "Smartlink") },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "program", analyze },
				{ "hacked program", "Stealth (Rating 1) (Hacked)" },
				{ "commlink", "Meta Link" },
				{ "plugin", "Edit (Rating 1), Copy Protection (Rating 1), Registration" },
				{ "vehicle", "Ford LEBD-1 (Medium), Improved Takeoff and Landing Level 2, Mechanical Arm, "
					+ "Medium Drone Sensor, Weapon Mount (Normal, External, Fixed, Remote)" },
				{ "vehicle gear", "Meta Link" },
				{ "vehicle gear plugin", analyze },
				{ "implant", "Commlink, Headware: Commlink" },
				{ "implant gear", "Meta Link" },
				{ "implant gear plugin", analyze },
				{ "plugin in that plugin", "Ergonomic" },
				{ "weapon", "Ares Predator IV, Smartgun System" },
				{ "accessory", "Smartgun System, External" },
				{ "accessory gear", "Low Light" },
				{ "accessory gear plugin", "Smartlink" },
				{ "mounted weapon", "Ares Predator IV, Smartgun System" },
				{ "its accessory", "Smartgun System, External" },
				{ "its gear", "Low Light" },
				{ "its gear plugin", "Smartlink" },
			};

			AssertAdded(fixture, pinned, ways, dialog =>
				EquipmentForm.PickGear(dialog, wanted.Category, wanted.Item, true,
					() => FormHost.ControlField<CheckBox>(dialog, "chkHacked").Checked = hacked)
				|| EquipmentForm.PickVehicle(dialog, wanted.Category, wanted.Item, true)
				|| EquipmentForm.PickCyberware(dialog, wanted.Category, wanted.Item, true)
				|| EquipmentForm.PickWeapon(dialog, wanted.Category, wanted.Item, true)
				|| EquipmentForm.PickWeaponAccessory(dialog, wanted.Item, true), "treGear", "treVehicles", "treCyberware");
		}

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnAddedWeaponOrVehicleLooksAsAfterReopening(string fixture)
		{
			Selection wanted = new Selection();
			Weapon mounted = null;
			// Each part goes to the item named here, whatever the last way has selected.
			Action<Form, string, string, string, string, string> to = (form, tree, holder, handler, category, item) =>
			{
				FormHost.Pick(form, tree, holder);
				wanted.Click(form, handler, category, item);
			};
			Func<Form, string> weapon = form => FormHost.CharacterOf(form).Weapons.Last().InternalId;
			Func<Form, Vehicle> vehicle = form => FormHost.CharacterOf(form).Vehicles.Last();
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "weapon with parts", form => wanted.Click(form, "cmdAddWeapon_Click", "Assault Rifles", "HK XM30") },
				{ "accessory", form => to(form, "treWeapons", weapon(form), "tsWeaponAddAccessory_Click", null, "Imaging Scope") },
				{ "mod with a rating", form => to(form, "treWeapons", weapon(form), "tsWeaponAddModification_Click", null, "Powered Slide Mount") },
				{ "underbarrel weapon", form => to(form, "treWeapons", weapon(form), "tsWeaponAddUnderbarrel_Click", "Assault Rifles", "Ares HVAR") },
				{ "vehicle with rockets", form => wanted.Click(form, "cmdAddVehicle_Click", Military, "BMP-5 IFV (Battle Tank)") },
				{ "vehicle", form => wanted.Click(form, "cmdAddVehicle_Click", Military, "M-2A4 Bradley (Infantry Fighting Vehicle)") },
				{ "retrofit", form => to(form, "treVehicles", vehicle(form).Mods.Single(mod => mod.Name == "Obsolete").InternalId,
					"cmdDeleteVehicle_Click", null, null) },
				{ "vehicle mod with a choice", form =>
					to(form, "treVehicles", vehicle(form).InternalId, "tsVehicleAddMod_Click", null, "Extreme Environment Mod") },
				{ "mounted weapon", form =>
				{
					VehicleMod mount = vehicle(form).Mods.First(mod => mod.Name.StartsWith("Weapon Mount") && mod.Weapons.Count == 0);
					to(form, "treVehicles", mount.InternalId, "tsVehicleAddWeaponWeapon_Click", "Assault Rifles", "Ares HVAR");
					mounted = mount.Weapons.Single();
				} },
				{ "its accessory", form =>
					to(form, "treVehicles", mounted.InternalId, "tsVehicleAddWeaponAccessory_Click", null, "Imaging Scope") },
				{ "its mod with a rating", form =>
					to(form, "treVehicles", mounted.InternalId, "tsVehicleAddWeaponModification_Click", null, "Powered Slide Mount") },
				{ "its underbarrel weapon", form =>
					to(form, "treVehicles", mounted.InternalId, "tsVehicleAddUnderbarrelWeapon_Click", "Assault Rifles", "HK XM30 Shotgun") },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "weapon with parts", "HK XM30, HK XM30 Grenade Launcher, Shock Pad, Smartgun System, Stock, Smartgun System" },
				{ "accessory", "Imaging Scope" },
				{ "mod with a rating", "Powered Slide Mount (Rating 1)" },
				{ "underbarrel weapon", "Ares HVAR, Shock Pad, Smartgun System, Stock" },
				{ "vehicle with rockets", "BMP-5 IFV (Battle Tank), Amphibious Operation Level 1, Armor, Smart (Rating 1), "
					+ "Obsolete, Tracked Vehicle, Permanent, Vehicle Sensor, Weapon Mount (Normal, "
					+ "External, Turret, Remote), Weapon Mount (Reinforced, External, Heavy Turret, "
					+ "Armored), 30mm Auto Cannon, Missile: Khrizantema (AT-15 Springer), "
					+ "Missile: Khrizantema (AT-15 Springer), Missile: Khrizantema (AT-15 Springer), "
					+ "Missile: Khrizantema (AT-15 Springer)" },
				{ "vehicle", "M-2A4 Bradley (Infantry Fighting Vehicle), Life Support Level 1, Obsolete, "
					+ "Tracked Vehicle, Permanent, Vehicle Sensor, Weapon Mount (Normal, Internal, Turret, "
					+ "Armored), Weapon Mount (Reinforced, External, Heavy Turret, Armored), "
					+ "Weapon Mount (Reinforced, External, Turret, Remote), 30mm Auto Cannon, M-240" },
				{ "retrofit", "Retrofit" },
				{ "vehicle mod with a choice", "Extreme Environment Mod (Test)" },
				{ "mounted weapon", "Ares HVAR, Shock Pad, Smartgun System, Stock" },
				{ "its accessory", "Imaging Scope" },
				{ "its mod with a rating", "Powered Slide Mount (Rating 1)" },
				{ "its underbarrel weapon", "HK XM30 Shotgun, Shock Pad, Smartgun System, Stock" },
			};
			// Only creation can paste.
			if (fixture == Creation)
			{
				ways.Add("gear in the accessory", form => to(form, "treWeapons",
					FormHost.CharacterOf(form).Weapons.Last().WeaponAccessories.Last().InternalId,
					"tsWeaponAccessoryAddGear_Click", "Vision Enhancements", "Low Light"));
				ways.Add("weapon pasted into a mount", form => CopyAndPaste(form, "treWeapons", weapon(form), "treVehicles",
					vehicle(form).Mods.First(mod => mod.Name.StartsWith("Weapon Mount")).InternalId));
				ways.Add("pasted weapon", form => CopyAndPaste(form, "treWeapons", weapon(form)));
				ways.Add("pasted vehicle", form => CopyAndPaste(form, "treVehicles", vehicle(form).InternalId));
				pinned.Add("pasted vehicle", "M-2A4 Bradley (Infantry Fighting Vehicle), Extreme Environment Mod (Test), Life Support "
					+ "Level 1, Retrofit, Tracked Vehicle, Permanent, Vehicle Sensor, Weapon Mount (Normal, "
					+ "Internal, Turret, Armored), Weapon Mount (Reinforced, External, Heavy Turret, Armored), "
					+ "Weapon Mount (Reinforced, External, Turret, Remote), 30mm Auto Cannon, Ares HVAR, HK "
					+ "XM30, M-240, Ares HVAR, HK XM30 Grenade Launcher, HK XM30 Shotgun, Imaging Scope, "
					+ "Imaging Scope, Powered Slide Mount (Rating 1), Powered Slide Mount (Rating 1), Shock "
					+ "Pad, Shock Pad, Smartgun System, Smartgun System, Stock, Stock, Low Light, Shock Pad, "
					+ "Shock Pad, Smartgun System, Smartgun System, Smartgun System, Stock, Stock");
				pinned.Add("gear in the accessory", "Low Light");
				pinned.Add("weapon pasted into a mount", "HK XM30, Ares HVAR, HK XM30 Grenade Launcher, Imaging Scope, "
					+ "Powered Slide Mount (Rating 1), Shock Pad, Smartgun System, Stock, Low Light, Shock Pad, "
					+ "Smartgun System, Smartgun System, Stock");
				pinned.Add("pasted weapon", pinned["weapon pasted into a mount"]);
			}

			AssertAdded(fixture, pinned, ways, dialog =>
				EquipmentForm.PickWeapon(dialog, wanted.Category, wanted.Item, true)
				|| EquipmentForm.PickWeaponAccessory(dialog, wanted.Item, true)
				|| EquipmentForm.PickGear(dialog, wanted.Category, wanted.Item, true)
				|| EquipmentForm.PickMod(dialog, wanted.Item, true)
				|| EquipmentForm.PickVehicle(dialog, wanted.Category, wanted.Item, true)
				|| EquipmentForm.EnterNumber(dialog, 10)
				|| FormHost.EnterText(dialog), "treVehicles");
		}

		// Reopening uses the same builder: it does not show a menu that both sides have wrong.
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AWeaponAndAVehicleHaveTheirOwnMenus(string fixture)
		{
			string[] lines = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) => lines = Lines(form, "treVehicles"), loaded: character =>
			{
				Vehicle vehicle = CreateBaseline.NewVehicle(
					CreateBaseline.Record("vehicles", "Marder IV (Infantry Fighting Vehicle)"), character);
				vehicle.Locations.Add("Trunk");
				character.Vehicles.Clear();
				character.Vehicles.Add(vehicle);
				character.Weapons.Clear();
				character.Weapons.Add(ArmedWeapon(character));
				vehicle.Weapons.Add(ArmedWeapon(character));
			});

			Dictionary<string, string> menus = lines.Where(line => Regex.IsMatch(line, "^tre(Weapons|Vehicles) [1-9]"))
				.Select(line => Regex.Match(line, "^(tre\\w+) \\d '(.*?)'.*<(.*?)>"))
				.GroupBy(match => match.Groups[1].Value + " " + match.Groups[2].Value)
				.ToDictionary(group => group.Key, group => string.Join(", ", group.Select(match => match.Groups[3].Value).Distinct()));
			PinnedLines.AssertEqual("menus", new Dictionary<string, string>
			{
				{ "treVehicles 35mm Auto Cannon", "cmsVehicleWeapon" },
				{ "treVehicles Ammo Bins", "cmsVehicle" },
				{ "treVehicles Copy Protection (Rating 1)", "cmsVehicleGear" },
				{ "treVehicles ECCM (Rating 1)", "cmsVehicleGear" },
				{ "treVehicles HK XM30 Grenade Launcher", "cmsVehicleWeapon" },
				{ "treVehicles HK XM30", "cmsVehicleWeapon" },
				{ "treVehicles Marder IV (Infantry Fighting Vehicle)", "cmsVehicle" },
				{ "treVehicles Medkit", "cmsVehicleWeaponAccessoryGear" },
				{ "treVehicles Obsolete", "cmsVehicle" },
				{ "treVehicles Registration", "cmsVehicleGear" },
				{ "treVehicles Shock Pad", "cmsVehicleWeaponAccessory" },
				{ "treVehicles Smartgun System", "cmsVehicleWeaponMod" },
				{ "treVehicles Stock", "cmsVehicleWeaponAccessory" },
				{ "treVehicles Tracked Vehicle, Permanent", "cmsVehicle" },
				{ "treVehicles Trunk", "cmsVehicleLocation" },
				{ "treVehicles Vehicle Sensor", "cmsVehicleGear" },
				{ "treVehicles Weapon Mount (Reinforced, External, Turret, Remote)", "cmsVehicle" },
				{ "treWeapons HK XM30 Grenade Launcher", "cmsWeapon" },
				{ "treWeapons HK XM30", "cmsWeapon" },
				{ "treWeapons Medkit", "cmsWeaponAccessoryGear" },
				{ "treWeapons Shock Pad", "cmsWeaponAccessory" },
				{ "treWeapons Smartgun System", "cmsWeaponMod" },
				{ "treWeapons Stock", "cmsWeaponAccessory" },
			}, menus);
		}

		// It comes with accessories, a mod and an underbarrel weapon.
		private static Weapon ArmedWeapon(Character character)
		{
			Weapon weapon = ProbeObjects.NewWeapon(character, CreateBaseline.Record("weapons", "HK XM30"), true);
			weapon.WeaponAccessories[0].Gear.Add(ProbeObjects.NewGear(character, CreateBaseline.Record("gear", "Medkit")));
			return weapon;
		}

		// - an Image Link can also be bought alone: nothing holds it, so it is not grey
		// - the first suite has one of its own, the second one only parts inside other parts
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void OnlyAPartInsideAnotherOneIsGrey(string fixture)
		{
			string suite = null, notes = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Func<string, string[]> colours = name => FormHost.Nodes(FormHost.ControlField<TreeView>(form, "treCyberware").Nodes)
					.Where(node => node.Text == name).Select(node => node.Level + " " + node.ForeColor.Name).ToArray();
				Action<string> note = text =>
				{
					notes = text;
					FormHost.Click(form, "tsCyberwareNotes_Click");
				};

				suite = "Evo Aquanaut Basic";
				FormHost.Click(form, "mnuSpecialAddCyberwareSuite_Click");
				string alone = character.Cyberware.Last(ware => ware.Name == "Image Link").InternalId;
				Assert.Equal(new[] { "1 0" }, colours("Image Link"));

				FormHost.Pick(form, "treCyberware", alone);
				note("mine");
				Assert.Equal(new[] { "1 SaddleBrown" }, colours("Image Link"));
				Assert.Equal("mine", FormHost.Node(form, "treCyberware", alone).ToolTipText);
				note("");
				Assert.Equal(new[] { "1 0" }, colours("Image Link"));

				suite = "Urban Kshatriya Alpha";
				FormHost.Click(form, "mnuSpecialAddCyberwareSuite_Click");
				Cyberware eyes = character.Cyberware.Last(ware => ware.Name == "Cybereyes Basic System");
				Assert.Contains("2 GrayText", colours("Image Link"));
				FormHost.Pick(form, "treCyberware", eyes.Children.First(ware => ware.Name == "Image Link").InternalId);
				note("mine");
				Assert.Contains("2 SaddleBrown", colours("Image Link"));
				note("");
				Assert.DoesNotContain("2 SaddleBrown", colours("Image Link"));
				Assert.Contains("2 GrayText", colours("Image Link"));

				// Removed from the eyes as well, not only from the tree.
				FormHost.Pick(form, "treCyberware", eyes.Children.Single(ware => ware.Name == "Flare Compensation").InternalId);
				FormHost.Click(form, "cmdDeleteCyberware_Click");
				Assert.Empty(colours("Flare Compensation"));
				Assert.DoesNotContain(eyes.Children, ware => ware.Name == "Flare Compensation");
			}, dialog => NuyenPurchaseTests.PickSuite(dialog, suite) || Annotate(dialog, () => notes) || Answer(dialog),
				Prepare, new[] { FormHost.IDYES, FormHost.IDOK });
		}

		// - reopening uses the same builder: only the place itself shows a wrong list or menu
		// - no bioware suite is in the data, a user can write one
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnImplantIsShownInItsList(string fixture)
		{
			string category = null, item = null, suite = "Probe Suite";
			KitForm.With("<suites><suite><name>" + suite + "</name><grade>Standard</grade><biowares><bioware>"
				+ "<name>Synthacardium</name><rating>1</rating></bioware></biowares></suite></suites>", bioware =>
				FormHost.Shared.OpenChecked(fixture, (form, character) =>
				{
					Func<string, string> place = name =>
					{
						TreeNode node = FormHost.Node(form, "treCyberware",
							AllOf(character.Cyberware).Last(ware => ware.Name == name).InternalId);
						string menu = new[] { "cmsCyberware", "cmsBioware" }.Single(field =>
							FormHost.ControlField<ContextMenuStrip>(form, field) == node.ContextMenuStrip);
						return (node.Level == 1 ? "list " + node.Parent.Index : "in " + node.Parent.Text) + " " + menu;
					};

					category = "Eyeware";
					item = "Cybereyes Basic System";
					FormHost.Click(form, "cmdAddCyberware_Click");
					Assert.Equal("list 0 cmsCyberware", place(item));

					item = "Eye Laser Designator";
					FormHost.Click(form, "tsCyberwareAddAsPlugin_Click");
					Assert.Equal("in Cybereyes Basic System (Rating 1) cmsCyberware", place(item));

					category = "Basic";
					item = "Orthoskin";
					FormHost.Click(form, "cmdAddBioware_Click");
					Assert.Equal("list 1 cmsBioware", place(item));

					FormHost.Click(form, "mnuSpecialAddBiowareSuite_Click");
					Assert.Equal("list 1 cmsBioware", place("Synthacardium"));

					suite = "Saeder-Krupp Höllensturm Artillery Suite";
					int before = character.Cyberware.Count;
					FormHost.Click(form, "mnuSpecialAddCyberwareSuite_Click");
					Assert.Equal(new[] { "Left", "Right" }, character.Cyberware.Skip(before)
						.Where(ware => ware.Name == "Obvious Full Arm").Select(ware => ware.Location));
				}, dialog => EquipmentForm.PickCyberware(dialog, category, item, true)
					|| NuyenPurchaseTests.PickSuite(dialog, suite) || Answer(dialog),
					Prepare, new[] { FormHost.IDYES, FormHost.IDOK }), "bioware.xml", "/chummer");
		}

		private static IEnumerable<Cyberware> AllOf(IEnumerable<Cyberware> ware)
		{
			return ware.SelectMany(piece => AllOf(piece.Children).Prepend(piece));
		}

		// Closing this dialog accepts it.
		private static bool Annotate(Form dialog, Func<string> notes)
		{
			if (!(dialog is frmNotes))
				return false;
			dialog.BeginInvoke((Action)(() =>
			{
				((frmNotes)dialog).Notes = notes();
				dialog.Close();
			}));
			return true;
		}

		private static void PickPower(Form dialog, string name)
		{
			FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = name == "Allergy" ? "Weakness" : "Mundane";
			FormHost.Pick(dialog, "trePowers", name);
			FormHost.ControlField<NumericUpDown>(dialog, "nudCritterPowerRating").Value = 2;
		}

		// The preview throws on some of these entries: the kit gets them once it is selected.
		[Fact]
		public void TheItemsOfAKitLookAsAfterReopening()
		{
			string head = "<name>" + Kit + "</name><category>" + KitCategory + "</category>";
			string entries = "<qualities><positive><quality>Fangs</quality></positive>"
				+ "<negative><quality>Sensitive System</quality></negative></qualities>"
				+ "<selectmartialart rating=\"2\" />"
				+ "<martialarts><martialart><name>Aikido</name><rating>1</rating>"
				+ "<advantages><advantage>+1 die for Full Dodge</advantage></advantages></martialart>"
				+ "<maneuver>Clinch</maneuver></martialarts>"
				+ "<spells><spell>Clout</spell></spells>"
				+ "<programs><program select=\"Music\"><name>Knowsoft</name><rating>4</rating><options>"
				+ "<option select=\"Weekends\"><name>Limitation</name></option>"
				+ "<option><name>Armor Piercing</name><rating>2</rating></option></options></program></programs>"
				+ "<armors><armor><name>Light Military Armor</name>"
				+ "<mods><mod><name>Integrated Weapon: Light Pistol</name></mod></mods>"
				+ "<gears><gear><name>Low Light</name></gear></gears></armor></armors>"
				+ "<cyberwares><cyberware><name>Cybereyes Basic System</name><rating>2</rating><grade>Standard</grade>"
				+ "<cyberwares><cyberware><name>Eye Laser Designator</name></cyberware></cyberwares></cyberware>"
				+ "<cyberware><name>Bone Lacing (Aluminum)</name><grade>Standard</grade></cyberware></cyberwares>"
				+ "<biowares><bioware><name>Orthoskin</name><rating>1</rating><grade>Standard</grade></bioware></biowares>"
				+ "<lifestyles><lifestyle><name>Low</name><months>1</months></lifestyle>"
				+ "<lifestyle><name>Den</name><months>1</months><cost>1000</cost><dice>3</dice><multiplier>50</multiplier>"
				+ "<comforts>Low</comforts><entertainment>Low</entertainment><necessities>Low</necessities>"
				+ "<neighborhood>Low</neighborhood><security>Low</security></lifestyle></lifestyles>"
				+ "<gears><gear><name>Monofilament Chainsaw</name></gear>"
				+ "<gear><name>Meta Link</name><gears><gear><name>Renraku Ichi</name>"
				+ "<gears><gear><name>Response 5</name></gear></gears></gear></gears></gear></gears>"
				+ "<weapons><weapon><name>Ares HVAR</name>"
				+ "<accessories><accessory><name>Imaging Scope</name><mount>Top</mount><gears><gear><name>Low Light</name></gear></gears></accessory></accessories>"
				+ "<mods><mod><name>Laser Sight</name></mod></mods><underbarrel>HK XM30 Shotgun</underbarrel></weapon></weapons>"
				+ "<vehicles><vehicle><name>Dodge Scoot (Scooter)</name>"
				+ "<mods><mod><name>Weapon Mount (Normal, External, Fixed, Remote)</name></mod></mods>"
				+ "<gears><gear><name>Medkit</name><rating>2</rating><gears><gear><name>Low Light</name></gear></gears></gear></gears>"
				+ "<weapons><weapon><name>Ares HVAR</name>"
				+ "<accessories><accessory><name>Imaging Scope</name><mount>Top</mount></accessory></accessories>"
				+ "<mods><mod><name>Laser Sight</name></mod></mods></weapon></weapons></vehicle></vehicles>";
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "kit", form =>
				{
					((frmCreate)form).AddPACKSKit();
					Cyberware eyes = FormHost.CharacterOf(form).Cyberware.Single(ware => ware.Name == "Cybereyes Basic System");
					Assert.All(eyes.Children, part => Assert.Same(eyes, part.Parent));
					Assert.Equal("Ares HVAR", FormHost.CharacterOf(form).Vehicles.Last().Mods
						.Single(mod => mod.Name.StartsWith("Weapon Mount")).Weapons.Single().Name);
					Assert.All(new[] { "Bone Lacing (Aluminum)", "Orthoskin" }, name =>
					{
						Cyberware ware = FormHost.CharacterOf(form).Cyberware.Single(piece => piece.Name == name);
						Assert.Contains(FormHost.CharacterOf(form).Improvements, bonus => bonus.SourceName == ware.InternalId);
					});
				} },
			};

			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "kit", "Light Military Armor, Biomonitor, Integrated Weapon: Light Pistol, Low Light, "
					+ "Knowsoft (Rating 4) (Music), Armor Piercing (Rating 2), Limitation (Weekends), "
					+ "Bone Lacing (Aluminum), Cybereyes Basic System (Rating 2), Orthoskin (Rating 1), "
					+ "Eye Laser Designator, Eye Recording Unit, Image Link, Meta Link, Monofilament Chainsaw, "
					+ "Renraku Ichi, Response 5, Den, Low, Aikido, Boxing, Clinch, "
					+ "+1 die for Full Dodge, Fangs, Sensitive System, Clout, Dodge Scoot (Scooter), Improved Economy, "
					+ "Medkit (Rating 2), Vehicle Sensor, Weapon Mount (Normal, External, Fixed, Remote), "
					+ "Ares HVAR, Low Light, Imaging Scope, Laser Sight, Shock Pad, Smartgun System, Stock, "
					+ "Aluminum Bone Lacing, Ares HVAR, Fangs, Light Pistol, Monofilament Chainsaw, "
					+ "DP Penalty (Rating 2), HK XM30 Shotgun, Imaging Scope, Laser Sight, Shock Pad, "
					+ "Smartgun System, Smartgun System, Stock, Low Light, Shock Pad, Smartgun System, Stock" },
			};

			KitForm.With("<pack>" + head + "</pack>", kit => AssertAdded(Creation, pinned, ways,
				dialog => Answer(dialog) || FormHost.Confirm<frmSelectPACKSKit>(dialog, () =>
				{
					KitForm.Select(dialog, KitCategory, Kit);
					kit.InnerXml = head + entries;
				}), "treGear", "treCyberware", "treVehicles"));
		}

		[Fact]
		public void ANewMetatypeLooksAsAfterReopening()
		{
			string category = null, metatype = null;
			Action<Form> changeTo(string newCategory, string newMetatype) => form =>
			{
				category = newCategory;
				metatype = newMetatype;
				((frmCreate)form).ChangeMetatype();
			};
			AssertAdded(Creation, new Dictionary<string, string>
			{
				{ "qualities", "Thermographic Vision" },
				{ "critter powers", "Allergy (Silver, Severe), Dual Natured, Enhanced Senses (Hearing, Low Light Vision, Smell, Taste), "
					+ "Natural Weapon (Claws/Bite: DV STR/2 + 2, AP 0), Regeneration, Sapience, Shift (Human), Vulnerability (Silver), "
					+ "Distinctive Style" },
			}, new Dictionary<string, Action<Form>>
			{
				{ "qualities", changeTo("Metahuman", "Dwarf") },
				{ "critter powers", changeTo("Shapeshifter", "Wolf Shapeshifter") },
			}, dialog => FormHost.Confirm<frmMetatype>(dialog, () => MetatypeForm.Select(dialog, category, metatype, "None")),
				"treCritterPowers");
		}

		// Finishing the creation without a lifestyle.
		[Fact]
		public void TheStreetLifestyleLooksAsAfterReopening()
		{
			string[] added = null;
			string path = NewFile();

			FinishProbe.Finish(character => { }, after: (form, character) =>
			{
				Assert.Equal("Street", character.Lifestyles.Single().Name);
				// The probe takes these from the character only.
				added = Lines(form).Where(line => !line.Contains("'Low'")
					&& !Regex.IsMatch(line, "^tre(Armor|Weapons|Qualities) [1-9]")).ToArray();
				Fixtures.Save(character, path);
			});

			AssertReopened(added, path);
		}

		// Pastes into the selected item, or into another one.
		private static void CopyAndPaste(Form form, string tree, string item, string toTree = null, string to = null)
		{
			KarmaPurchaseTests.OpenAndPick(form, tree, item);
			FormHost.Click(form, "mnuEditCopy_Click");
			if (toTree != null)
				KarmaPurchaseTests.OpenAndPick(form, toTree, to);
			FormHost.Click(form, "mnuEditPaste_Click");
		}

		// What the dialog behind the clicked button is to pick.
		private sealed class Selection
		{
			internal string Category;
			internal string Item;

			internal void Click(Form form, string handler, string category, string item)
			{
				Category = category;
				Item = item;
				FormHost.Click(form, handler);
			}
		}

		// The names are pinned: a nameless item looks the same before and after.
		private static void AssertAdded(string fixture, Dictionary<string, string> pinned,
			Dictionary<string, Action<Form>> ways, Func<Form, bool> answer, params string[] moreTrees)
		{
			Dictionary<string, string> names = new Dictionary<string, string>();
			string[] added = null;
			string path = NewFile();

			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				added = Lines(form, moreTrees);
				foreach (string way in ways.Keys)
				{
					string[] before = added;
					ways[way](form);
					added = Lines(form, moreTrees);
					names.Add(way, string.Join(", ", added.Except(before).Select(line => Regex.Match(line, "'(.*?)'").Groups[1].Value)));
				}
				Fixtures.Save(character, path);
			}, answer, Prepare, new[] { FormHost.IDYES, FormHost.IDOK });

			PinnedLines.AssertEqual("names", pinned, names);
			AssertReopened(added, path, moreTrees);
		}

		private static void AssertReopened(string[] added, string path, params string[] moreTrees)
		{
			string[] reopened = null;
			FormHost.Shared.OpenChecked(path, (form, character) => reopened = Lines(form, moreTrees));

			PinnedLines.AssertEqual("differences", new string[0], added.Except(reopened).Select(line => "only before: " + line)
				.Concat(reopened.Except(added).Select(line => "only after: " + line)));
		}

		private static string NewFile()
		{
			return Path.Combine(Scratch.Fresh("AddedNodes"), "added.chum");
		}

		// Karma, Nuyen and grade for every way.
		private static void Prepare(Character character)
		{
			character.Karma = 1000;
			character.Nuyen = 1000000;
			character.Options.ConfirmKarmaExpense = false;
			character.IgnoreRules = true;
			character.Spells.Clear();
			character.InitiateGrade = 3;
			LearnedItems.AddMartialArt(character, 2);
		}

		private static bool Answer(Form dialog)
		{
			return LearningForm.PickSpell(dialog, "Manabolt")
				|| FormHost.Pick<frmSelectMartialArt>(dialog, "lstMartialArts", "Boxing")
				|| FormHost.Pick<frmSelectMartialArtManeuver>(dialog, "lstManeuvers", "Clinch")
				|| FormHost.Pick<frmSelectMartialArtAdvantage>(dialog, "lstAdvantages", "+1 DV on Club attacks")
				|| FormHost.Pick<frmSelectMetamagic>(dialog, "lstMetamagic", "Quickening")
				|| FormHost.Pick<frmSelectLifestyle>(dialog, "lstLifestyles", "Low")
				|| FormHost.Confirm<frmSelectAdvancedLifestyle>(dialog,
					() => FormHost.ControlField<TextBox>(dialog, "txtLifestyleName").Text = "Own")
				|| LearningForm.DesignSpell(dialog, "Homemade")
				|| FormHost.Confirm<frmDiceHits>(dialog, () => { });
		}

		// - sorted: adding an item sorts its tree, opening the character does not
		// - a menu goes by its field: three of them are named cmsWeapon in the designer
		private static string[] Lines(Form form, params string[] moreTrees)
		{
			// The host opens a subclass, which does not see the private fields.
			Dictionary<ContextMenuStrip, string> menus = form.GetType().BaseType
				.GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
				.Where(field => field.FieldType == typeof(ContextMenuStrip))
				.ToDictionary(field => (ContextMenuStrip)field.GetValue(form), field => field.Name);
			return Trees.Concat(moreTrees).SelectMany(tree => FormHost.Nodes(FormHost.ControlField<TreeView>(form, tree).Nodes)
				.Select(node => string.Join(" ", tree, node.Level, "'" + node.Text + "'",
					node.Tag == null ? "no tag" : "#" + node.Tag,
					"<" + (node.ContextMenuStrip == null ? "" : menus[node.ContextMenuStrip]) + ">", node.ForeColor.Name,
					"'" + node.ToolTipText + "'", node.Nodes.Count > 0 && !node.IsExpanded ? "closed" : "").TrimEnd()))
				.OrderBy(line => line, StringComparer.Ordinal).ToArray();
		}
	}
}
