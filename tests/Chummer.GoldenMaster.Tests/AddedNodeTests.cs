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
		private const string Creation = DeleteButtonTests.MagicianInCreation;
		private const string Career = KarmaRaiseTests.Magician;
		private const string Kit = "Probe Kit";
		private const string KitCategory = "Gear Kits";

		private static readonly string[] Trees = { "treSpells", "treMartialArts", "treMetamagic", "treLifestyles",
			"treComplexForms", "treCritterPowers", "treArmor", "treWeapons" };

		private static readonly Dictionary<string, Action<Form>> Ways = new Dictionary<string, Action<Form>>
		{
			{ "spell", form => FormHost.Click(form, "cmdAddSpell_Click") },
			{ "designed spell", form => FormHost.Click(form, "tsCreateSpell_Click") },
			{ "martial art", form => FormHost.Click(form, "cmdAddMartialArt_Click") },
			{ "maneuver", form => FormHost.Click(form, "cmdAddManeuver_Click") },
			{ "advantage", KarmaUndoTests.ClickAddAdvantage },
			{ "metamagic", form => FormHost.Click(form, "cmdAddMetamagic_Click") },
			{ "lifestyle", form => FormHost.Click(form, "cmdAddLifestyle_Click") },
			{ "advanced lifestyle", form => FormHost.Click(form, "tsAdvancedLifestyle_Click") },
			{ "bolt hole", form => FormHost.Click(form, "tsBoltHole_Click") },
			{ "safehouse", form => FormHost.Click(form, "tsSafehouse_Click") },
			// Last: it leaves the character with MAG 1.
			{ "cyberzombie", form =>
			{
				Character character = KarmaUndoTests.Of(form);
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
				ways.Add("pasted lifestyle", CopyAndPaste);
				pinned.Add("pasted lifestyle", "Low");
			}

			AssertAdded(fixture, pinned, ways, Answer);
		}

		[Theory]
		[InlineData(DeleteButtonTests.TechnomancerInCreation)]
		[InlineData(KarmaRaiseTests.Technomancer)]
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
						KarmaUndoTests.Of(form).TechPrograms.Single(program => program.Name == "Knowsoft").InternalId);
					FormHost.Click(form, "tsAddComplexFormOption_Click");
				} },
				{ "rated power", form => addPower(form, "Armor (Ballistic)") },
				{ "weakness", form => addPower(form, "Allergy") },
				{ "infected", form => FormHost.Click(form, "cmdAddQuality_Click") },
				{ "free sprite", form =>
				{
					FormHost.Click(form, "mnuSpecialConvertToFreeSprite_Click");
					Assert.False(KarmaUndoTests.Of(form).CritterPowers.Single(entry => entry.Name == "Denial").CountTowardsLimit);
				} },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "complex form", "Knowsoft (Rating 1) (Test)" },
				{ "option", "Limitation (Test)" },
				{ "rated power", "Armor (Ballistic) (2)" },
				{ "weakness", "Allergy (Test)" },
				{ "infected", "Allergy (Sunlight, Mild), Dietary Requirement (Metahuman Flesh), Dual Natured, "
					+ "Enhanced Senses (Hearing, Smell), Natural Weapon (Claws: (STR/2+1)P, AP 0), Reduced Senses (Blind)" },
				{ "free sprite", "Denial" },
			};

			AssertAdded(fixture, pinned, ways, dialog =>
				KarmaUndoTests.PickProgram(dialog, "Knowsoft")
				|| KarmaUndoTests.Pick<frmSelectProgramOption>(dialog, "lstOptions", "Limitation")
				|| FormHost.Confirm<frmSelectCritterPower>(dialog, () => PickPower(dialog, power))
				|| KarmaPurchaseTests.PickQuality(dialog, "Infected: Ghoul", "Positive")
				|| KarmaUndoTests.EnterText(dialog));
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
				|| KarmaUndoTests.EnterText(dialog));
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
					KarmaUndoTests.Pick(form, "treVehicles", KarmaUndoTests.Of(form).Vehicles.Last().Mods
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
					KarmaUndoTests.Pick(form, "treWeapons", KarmaUndoTests.Of(form).Weapons.Last().InternalId);
					wanted.Click(form, "tsWeaponAddAccessory_Click", null, "Smartgun System, External");
					KarmaUndoTests.Pick(form, "treWeapons",
						KarmaUndoTests.Of(form).Weapons.Last().WeaponAccessories.Last().InternalId);
					wanted.Click(form, "tsWeaponAccessoryAddGear_Click", "Vision Enhancements", "Probe Scope");
				} },
				{ "plugin in armor gear", form =>
				{
					wanted.Click(form, "cmdAddArmor_Click", "Military Grade Armor", "Light Military Armor");
					Armor armor = KarmaUndoTests.Of(form).Armor.Last();
					KarmaUndoTests.Pick(form, "treArmor", armor.InternalId);
					wanted.Click(form, "tsAddArmorGear_Click", "Commlink", "Meta Link");
					KarmaUndoTests.Pick(form, "treArmor", armor.Gear.Last().InternalId);
					wanted.Click(form, "tsArmorGearAddAsPlugin_Click", "Commlink Option", "Stun Gas Deployment");
				} },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "grenade", "Grenade: Fragmentation" },
				{ "gear with a modded weapon", "Monofilament Chainsaw, DP Penalty (Rating 2)" },
				{ "quality", "Fangs" },
				{ "forced quality", "Raptor Beak" },
				{ "gear in an accessory", "Ares Predator IV, Monofilament Chainsaw, DP Penalty (Rating 2), "
					+ "Smartgun System, Smartgun System, External, Probe Scope" },
				{ "plugin in armor gear", "Light Military Armor, Biomonitor, Meta Link, Stun Gas Deployment, Commlink: Stun Gas Deployment" },
			};
			// Only career mode swaps, and it takes the weapon of the old quality away.
			if (fixture == Career)
			{
				Action<Form, string, string> swap = (form, old, chosen) =>
				{
					KarmaUndoTests.Pick(form, "treQualities",
						KarmaUndoTests.Of(form).Qualities.Single(quality => quality.Name == old).InternalId);
					wanted.Click(form, "cmdSwapQuality_Click", "Positive", chosen);
				};
				ways.Add("swapped quality", form =>
				{
					swap(form, "Fangs", "Probe Horns");
					Assert.DoesNotContain(KarmaUndoTests.Of(form).Weapons, weapon => weapon.Name == "Fangs");
				});
				ways.Add("swapped for a quality with a weapon", form => swap(form, "Probe Horns", "Retractable Claws"));
				pinned.Add("swapped quality", "Goring Horns");
				pinned.Add("swapped for a quality with a weapon", "Retractable Claws");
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
					|| FormHost.Confirm<frmSelectWeapon>(dialog,
						() => EquipmentForm.Pick(dialog, "lstWeapon", wanted.Category, wanted.Item, 0, true))
					|| FormHost.Confirm<frmSelectWeaponAccessory>(dialog,
						() => EquipmentForm.Pick(dialog, "lstAccessory", null, wanted.Item, 0, true))
					|| KarmaPurchaseTests.PickQuality(dialog, wanted.Item, wanted.Category)), "gear.xml", "/chummer/gears"),
				"qualities.xml", "/chummer/qualities"), "qualities.xml", "/chummer/qualities");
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

				KarmaUndoTests.Pick(form, "treCyberware", alone);
				note("mine");
				Assert.Equal(new[] { "1 SaddleBrown" }, colours("Image Link"));
				Assert.Equal("mine", KarmaUndoTests.Node(form, "treCyberware", alone).ToolTipText);
				note("");
				Assert.Equal(new[] { "1 0" }, colours("Image Link"));

				suite = "Urban Kshatriya Alpha";
				FormHost.Click(form, "mnuSpecialAddCyberwareSuite_Click");
				Cyberware eyes = character.Cyberware.Last(ware => ware.Name == "Cybereyes Basic System");
				Assert.Contains("2 GrayText", colours("Image Link"));
				KarmaUndoTests.Pick(form, "treCyberware", eyes.Children.First(ware => ware.Name == "Image Link").InternalId);
				note("mine");
				Assert.Contains("2 SaddleBrown", colours("Image Link"));
				note("");
				Assert.DoesNotContain("2 SaddleBrown", colours("Image Link"));
				Assert.Contains("2 GrayText", colours("Image Link"));

				// Removed from the eyes as well, not only from the tree.
				KarmaUndoTests.Pick(form, "treCyberware", eyes.Children.Single(ware => ware.Name == "Flare Compensation").InternalId);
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
						TreeNode node = KarmaUndoTests.Node(form, "treCyberware",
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
			KarmaUndoTests.Pick(dialog, "trePowers", name);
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
				+ "<gears><gear><name>Monofilament Chainsaw</name></gear></gears>";
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "kit", form =>
				{
					((frmCreate)form).AddPACKSKit();
					Cyberware eyes = KarmaUndoTests.Of(form).Cyberware.Single(ware => ware.Name == "Cybereyes Basic System");
					Assert.All(eyes.Children, part => Assert.Same(eyes, part.Parent));
					Assert.All(new[] { "Bone Lacing (Aluminum)", "Orthoskin" }, name =>
					{
						Cyberware ware = KarmaUndoTests.Of(form).Cyberware.Single(piece => piece.Name == name);
						Assert.Contains(KarmaUndoTests.Of(form).Improvements, bonus => bonus.SourceName == ware.InternalId);
					});
				} },
			};

			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "kit", "Light Military Armor, Biomonitor, Integrated Weapon: Light Pistol, Low Light, "
					+ "Knowsoft (Rating 4) (Music), Armor Piercing (Rating 2), Limitation (Weekends), "
					+ "Bone Lacing (Aluminum), Cybereyes Basic System (Rating 2), Orthoskin (Rating 1), Eye Laser Designator, "
					+ "Eye Recording Unit, Image Link, Den, Low, Aikido, Boxing, Clinch, +1 die for Full Dodge, Clout, "
					+ "Aluminum Bone Lacing, Fangs, Light Pistol, Monofilament Chainsaw, DP Penalty (Rating 2), "
					+ "Smartgun System" },
			};

			KitForm.With("<pack>" + head + "</pack>", kit => AssertAdded(Creation, pinned, ways,
				dialog => Answer(dialog) || FormHost.Confirm<frmSelectPACKSKit>(dialog, () =>
				{
					KitForm.Select(dialog, KitCategory, Kit);
					kit.InnerXml = head + entries;
				}), "treCyberware"));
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
					&& !Regex.IsMatch(line, "^tre(Armor|Weapons) [1-9]")).ToArray();
				Fixtures.Save(character, path);
			});

			AssertReopened(added, path);
		}

		private static void CopyAndPaste(Form form)
		{
			FormHost.ControlField<TabControl>(form, "tabCharacterTabs").SelectedTab = FormHost.ControlField<TabPage>(form, "tabStreetGear");
			FormHost.ControlField<TabControl>(form, "tabStreetGearTabs").SelectedTab = FormHost.ControlField<TabPage>(form, "tabLifestyle");
			TreeView tree = FormHost.ControlField<TreeView>(form, "treLifestyles");
			tree.SelectedNode = FormHost.Nodes(tree.Nodes).First(node => node.Text == "Low");
			FormHost.Click(form, "mnuEditCopy_Click");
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
			KarmaUndoTests.AddMartialArt(character, 2);
		}

		private static bool Answer(Form dialog)
		{
			return KarmaUndoTests.PickSpell(dialog, "Manabolt")
				|| KarmaUndoTests.Pick<frmSelectMartialArt>(dialog, "lstMartialArts", "Boxing")
				|| KarmaUndoTests.Pick<frmSelectMartialArtManeuver>(dialog, "lstManeuvers", "Clinch")
				|| KarmaUndoTests.Pick<frmSelectMartialArtAdvantage>(dialog, "lstAdvantages", "+1 DV on Club attacks")
				|| KarmaUndoTests.Pick<frmSelectMetamagic>(dialog, "lstMetamagic", "Quickening")
				|| KarmaUndoTests.Pick<frmSelectLifestyle>(dialog, "lstLifestyles", "Low")
				|| FormHost.Confirm<frmSelectAdvancedLifestyle>(dialog,
					() => FormHost.ControlField<TextBox>(dialog, "txtLifestyleName").Text = "Own")
				|| KarmaUndoTests.DesignSpell(dialog, "Homemade")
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
