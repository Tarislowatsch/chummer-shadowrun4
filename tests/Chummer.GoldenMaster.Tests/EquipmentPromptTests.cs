using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What new equipment asks the user for, and what it makes of the answer.
	[Collection(AppHost.Collection)]
	public class EquipmentPromptTests
	{
		private sealed class Kind
		{
			internal Kind(string list, string record, Func<XmlNode, object> create)
			{
				List = list;
				Record = record;
				Create = create;
			}

			internal string List { get; }

			internal string Record { get; }

			// Returns the cost.
			internal Func<XmlNode, object> Create { get; }
		}

		private static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>
		{
			{ "armor", new Kind("armor", "Clothing", node =>
				CreateBaseline.NewArmor(node, new Character(), new TreeNode()).Cost) },
			{ "cyberware", new Kind("cyberware", "Fiberoptic Hair", node =>
				CreateBaseline.NewCyberware(node, new Character(), Improvement.ImprovementSource.Cyberware, new TreeNode(),
					new List<Weapon>(), new List<TreeNode>()).Cost) },
			{ "gear", new Kind("gear", "Sim Recording", node => NewGear(node).Cost) },
			{ "vehicle mod", new Kind("vehicle-mods", "Generic Mod", node =>
				CreateBaseline.NewVehicleMod(node, new Character(), new TreeNode()).Cost) },
		};

		// - without a range nothing is asked: what stays as the cost differs per class
		// - the user cannot cancel, a closed window counts as 0
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{ "armor | 70", "nothing asked -> 70" },
			{ "armor | Variable(0+)", "nothing asked -> 0" },
			{ "armor | Variable(0-50)", "frmSelectNumber 'Select a Cost for Clothing.' 0 to 50 -> 7" },
			{ "armor | Variable(20+)", "frmSelectNumber 'Select a Cost for Clothing.' 20 to 1000000 -> 27" },
			{ "armor | Variable(20-100)", "frmSelectNumber 'Select a Cost for Clothing.' 20 to 100 -> 27" },
			{ "armor | closed", "frmSelectNumber 'Select a Cost for Clothing.' 20 to 100 -> 0" },
			{ "cyberware | 70", "nothing asked -> 70" },
			{ "cyberware | Variable(0+)", "nothing asked -> Variable(0+)" },
			{ "cyberware | Variable(0-50)", "frmSelectNumber 'Select a Cost for Fiberoptic Hair.' 0 to 50 -> 7" },
			{ "cyberware | Variable(20+)", "frmSelectNumber 'Select a Cost for Fiberoptic Hair.' 20 to 1000000 -> 27" },
			{ "cyberware | Variable(20-100)", "frmSelectNumber 'Select a Cost for Fiberoptic Hair.' 20 to 100 -> 27" },
			{ "cyberware | closed", "frmSelectNumber 'Select a Cost for Fiberoptic Hair.' 20 to 100 -> 0" },
			{ "gear | 70", "nothing asked -> 70" },
			{ "gear | Variable(0+)", "nothing asked -> Variable(0+)" },
			{ "gear | Variable(0-50)", "frmSelectNumber 'Select a Cost for Sim Recording.' 0 to 50 -> 7" },
			{ "gear | Variable(20+)", "frmSelectNumber 'Select a Cost for Sim Recording.' 20 to 1000000 -> 27" },
			{ "gear | Variable(20-100)", "frmSelectNumber 'Select a Cost for Sim Recording.' 20 to 100 -> 27" },
			{ "gear | closed", "frmSelectNumber 'Select a Cost for Sim Recording.' 20 to 100 -> 0" },
			{ "vehicle mod | 70", "nothing asked -> 70" },
			{ "vehicle mod | Variable(0+)", "nothing asked -> " },
			{ "vehicle mod | Variable(0-50)", "frmSelectNumber 'Select a Cost for Generic Mod.' 0 to 50 -> 7" },
			{ "vehicle mod | Variable(20+)", "frmSelectNumber 'Select a Cost for Generic Mod.' 20 to 1000000 -> 27" },
			{ "vehicle mod | Variable(20-100)", "frmSelectNumber 'Select a Cost for Generic Mod.' 20 to 100 -> 27" },
			{ "vehicle mod | closed", "frmSelectNumber 'Select a Cost for Generic Mod.' 20 to 100 -> 0" },
		};

		[Fact]
		public void TheUserPicksAVariableCost()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>();
			foreach (KeyValuePair<string, Kind> kind in Kinds)
			{
				foreach (string cost in new[] { "Variable(20-100)", "Variable(20+)", "Variable(0-50)", "Variable(0+)", "70" })
					actual.Add(kind.Key + " | " + cost, Outcome(kind.Value, cost, true));
				actual.Add(kind.Key + " | closed", Outcome(kind.Value, "Variable(20-100)", false));
			}

			PinnedLines.AssertEqual("Variable costs differ from the pin", Pinned, actual);
		}

		private static string Outcome(Kind kind, string cost, bool answered)
		{
			XmlNode node = CreateBaseline.Record(kind.List, kind.Record).CloneNode(true);
			node["cost"].InnerText = cost;
			string asked = "nothing asked";
			string kept = SelectionPromptTests.Run(kind.Record, dialog =>
			{
				NumericUpDown number = FormHost.ControlField<NumericUpDown>(dialog, "nudNumber");
				asked = SelectionPromptTests.Question(dialog) + " " + number.Minimum + " to " + number.Maximum
					+ (FormHost.ControlField<Button>(dialog, "cmdCancel").Enabled || dialog.ControlBox ? ", can be cancelled" : "");
				return answered ? FormHost.Confirm<frmSelectNumber>(dialog, () => number.Value = number.Minimum + 7)
					: FormHost.CancelIfLeftOpen(dialog);
			}, () => Convert.ToString(kind.Create(node)));
			return asked + " -> " + kept;
		}

		// - a category given by the caller is taken without the user
		// - unless the window does not know it
		[Theory]
		[InlineData("Blades", null, "'Blades' 10 Ammo: Regular Ammo (Blades)")]
		[InlineData("Cyberware", null, "'Cyberware' 10 Ammo: Regular Ammo (Cyberware)")]
		[InlineData("Gear", "Heavy Pistols", "'Heavy Pistols' 10 Ammo: Regular Ammo (Heavy Pistols)")]
		[InlineData("", "Heavy Pistols", "'Heavy Pistols' 10 Ammo: Regular Ammo (Heavy Pistols)")]
		[InlineData("", null, "'' 10 Ammo: Regular Ammo")]
		public void AmmunitionIsForACategory(string forced, string answer, string expected)
		{
			string asked = "nothing asked";
			string kept = SelectionPromptTests.Run("ammunition", dialog =>
			{
				asked = SelectionPromptTests.Question(dialog);
				return answer == null ? FormHost.CancelIfLeftOpen(dialog) : FormHost.Confirm<frmSelectWeaponCategory>(dialog,
					() => ChooseCategory(dialog, answer));
			}, () =>
			{
				TreeNode node = new TreeNode();
				Gear gear = new Gear(new Character());
				gear.Create(CreateBaseline.Record("gear", "Ammo: Regular Ammo"), new Character(), node, 0, new List<Weapon>(), new List<TreeNode>(), forced);
				return "'" + gear.Extra + "' " + node.Text;
			});

			Assert.Equal((answer != null || forced == "" ? "" : "hidden ") + "frmSelectWeaponCategory '" + LanguageManager.Instance.GetString("String_SelectWeaponCategoryAmmo") + "'", asked);
			Assert.Equal(expected, kept);
		}

		// A grenade is a weapon of the category Gear, which the window does not offer.
		[Fact]
		public void AmmunitionForAGrenadeAsksForTheCategory()
		{
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				FormHost.Click(form, "cmdAddGear_Click");
				KarmaUndoTests.Pick(form, "treWeapons", character.Weapons.Last().InternalId);

				FormHost.Click(form, "cmdWeaponBuyAmmo_Click");

				Assert.Equal("Heavy Pistols", character.Gear.Single(gear => gear.Name == "Ammo: Regular Ammo").Extra);
			}, dialog => FormHost.Confirm<frmSelectGear>(dialog, () =>
			{
				bool armed = KarmaUndoTests.Of(dialog.Owner).Weapons.Any(weapon => weapon.Name == "Grenade: Fragmentation");
				EquipmentForm.Pick(dialog, "lstGear", "Ammunition", armed ? "Ammo: Regular Ammo" : "Grenade: Fragmentation", 0, false);
			}) || FormHost.Confirm<frmSelectWeaponCategory>(dialog, () => ChooseCategory(dialog, "Heavy Pistols")),
			character => character.Nuyen = 10000);
		}

		private static void ChooseCategory(Form dialog, string category)
		{
			FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = category;
		}

		private static Gear NewGear(XmlNode node)
		{
			return CreateBaseline.NewGear(node, new Character(), new TreeNode(), new List<Weapon>(), new List<TreeNode>());
		}

		[Theory]
		[InlineData("frmSelectArmor", "lstArmor", "Clothing", "Clothing", "20-100,000¥")]
		[InlineData("frmSelectCyberware", "lstCyberware", "Cosmetic Implant", "Fiberoptic Hair", "450¥+")]
		[InlineData("frmSelectGear", "lstGear", "Simsense", "Sim Recording", "5-200¥")]
		[InlineData("frmSelectGear", "lstGear", "Animals", "Dog", "100¥+")]
		[InlineData("frmSelectVehicleMod", "lstMod", null, "Generic Mod", "0-999,999¥")]
		public void AShopWindowShowsTheRange(string window, string list, string category, string item, string expected)
		{
			string shown = null;
			FormHost.Result result = FormHost.Shared.Run(window, run =>
			{
				using (Form form = NewWindow(window))
				{
					FormHost.ShowQuietly(form, run);
					if (category != null)
						FormHost.ControlField<ComboBox>(form, "cboCategory").SelectedValue = category;
					FormHost.ControlField<ListBox>(form, list).SelectedValue = item;
					shown = FormHost.ControlField<Label>(form, "lblCost").Text;
				}
				return null;
			});

			Assert.Null(result.Error);
			Assert.Equal(expected, shown);
		}

		private static Form NewWindow(string name)
		{
			Character character = new Character();
			switch (name)
			{
				case "frmSelectArmor":
					return new frmSelectArmor(character);
				case "frmSelectCyberware":
					return new frmSelectCyberware(character);
				case "frmSelectGear":
					return new frmSelectGear(character);
				default:
					return new frmSelectVehicleMod(character);
			}
		}
	}
}
