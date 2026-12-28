using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - each way to add a simple item, then the same character opened again: both trees must agree
	// - a pinned line shows only until ("before") or only after the character is opened again ("after")
	[Collection(AppHost.Collection)]
	public class AddedNodeTests
	{
		private const string Creation = DeleteButtonTests.MagicianInCreation;
		private const string Career = KarmaRaiseTests.Magician;
		private const string Kit = "Probe Kit";
		private const string KitCategory = "Gear Kits";

		private static readonly string[] Trees = { "treSpells", "treMartialArts", "treMetamagic", "treLifestyles",
			"treComplexForms", "treCritterPowers" };

		private static readonly Dictionary<string, Action<Form>> Ways = new Dictionary<string, Action<Form>>
		{
			{ "spell", form => FormHost.Click(form, "cmdAddSpell_Click") },
			{ "designed spell", form => FormHost.Click(form, "tsCreateSpell_Click") },
			{ "martial art", form => FormHost.Click(form, "cmdAddMartialArt_Click") },
			{ "maneuver", form => FormHost.Click(form, "cmdAddManeuver_Click") },
			{ "advantage", form =>
			{
				KarmaUndoTests.Pick(form, "treMartialArts", "Arnis De Mano");
				FormHost.Click(form, "tsMartialArtsAddAdvantage_Click");
			} },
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

			AssertAdded(fixture, pinned, ways, Answer,
				"before: treCritterPowers 1 'Dual Natured' #id <> 0 ''",
				"before: treCritterPowers 1 'Immunity (Normal Weapons)' #id <> 0 ''",
				"after: treCritterPowers 1 'Dual Natured' #id <cmsCritterPowers> 0 ''",
				"after: treCritterPowers 1 'Immunity (Normal Weapons)' #id <cmsCritterPowers> 0 ''");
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
				{ "free sprite", form => FormHost.Click(form, "mnuSpecialConvertToFreeSprite_Click") },
			};
			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "complex form", "Knowsoft (Rating 1) (Test)" },
				{ "option", "Limitation (Test) (Test)" },
				{ "rated power", "Armor (Ballistic)" },
				{ "weakness", "Allergy (Test)" },
				{ "infected", "Allergy (Sunlight, Mild), Dietary Requirement (Metahuman Flesh), Dual Natured, "
					+ "Enhanced Senses (Hearing, Smell), Natural Weapon (Claws: (STR/2+1)P, AP 0), Reduced Senses (Blind)" },
				{ "free sprite", "Denial" },
			};

			AssertAdded(fixture, pinned, ways, dialog =>
				FormHost.Confirm<frmSelectProgram>(dialog, () => KarmaUndoTests.Pick(dialog, "trePrograms", "Knowsoft"))
				|| KarmaUndoTests.Pick<frmSelectProgramOption>(dialog, "lstOptions", "Limitation")
				|| FormHost.Confirm<frmSelectCritterPower>(dialog, () => PickPower(dialog, power))
				|| KarmaPurchaseTests.PickQuality(dialog, "Infected: Ghoul", "Positive")
				|| FormHost.Confirm<frmSelectText>(dialog, () => TypeIfEmpty(dialog)),
				"before: treComplexForms 1 'Knowsoft (Rating 1) (Test)' #id <cmsComplexForm> 0 ''",
				"before: treCritterPowers 1 'Allergy (Sunlight, Mild)' #id <> 0 ''",
				"before: treCritterPowers 1 'Armor (Ballistic)' #id <cmsCritterPowers> 0 ''",
				"before: treCritterPowers 1 'Dietary Requirement (Metahuman Flesh)' #id <> 0 ''",
				"before: treCritterPowers 1 'Dual Natured' #id <> 0 ''",
				"before: treCritterPowers 1 'Enhanced Senses (Hearing, Smell)' #id <> 0 ''",
				"before: treCritterPowers 1 'Natural Weapon (Claws: (STR/2+1)P, AP 0)' #id <> 0 ''",
				"before: treCritterPowers 1 'Reduced Senses (Blind)' #id <> 0 ''",
				"after: treComplexForms 1 'Knowsoft (Rating 1) (Test) (Test)' #id <cmsComplexForm> 0 ''",
				"after: treCritterPowers 1 'Allergy (Sunlight, Mild)' #id <cmsCritterPowers> 0 ''",
				"after: treCritterPowers 1 'Armor (Ballistic) (2)' #id <cmsCritterPowers> 0 ''",
				"after: treCritterPowers 1 'Dietary Requirement (Metahuman Flesh)' #id <cmsCritterPowers> 0 ''",
				"after: treCritterPowers 1 'Dual Natured' #id <cmsCritterPowers> 0 ''",
				"after: treCritterPowers 1 'Enhanced Senses (Hearing, Smell)' #id <cmsCritterPowers> 0 ''",
				"after: treCritterPowers 1 'Natural Weapon (Claws: (STR/2+1)P, AP 0)' #id <cmsCritterPowers> 0 ''",
				"after: treCritterPowers 1 'Reduced Senses (Blind)' #id <cmsCritterPowers> 0 ''");
		}

		// A power of a quality brings its text along.
		private static void TypeIfEmpty(Form dialog)
		{
			TextBox text = FormHost.ControlField<TextBox>(dialog, "txtValue");
			if (text.Text == "")
				text.Text = "Test";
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
			string entries = "<selectmartialart rating=\"2\" />"
				+ "<martialarts><martialart><name>Aikido</name><rating>1</rating>"
				+ "<advantages><advantage>+1 die for Full Dodge</advantage></advantages></martialart>"
				+ "<maneuver>Clinch</maneuver></martialarts>"
				+ "<spells><spell>Clout</spell></spells>"
				+ "<programs><program select=\"Music\"><name>Knowsoft</name><rating>4</rating><options>"
				+ "<option select=\"Weekends\"><name>Limitation</name></option>"
				+ "<option><name>Armor Piercing</name><rating>2</rating></option></options></program></programs>"
				+ "<lifestyles><lifestyle><name>Low</name><months>1</months></lifestyle>"
				+ "<lifestyle><name>Den</name><months>1</months><cost>1000</cost><dice>3</dice><multiplier>50</multiplier>"
				+ "<comforts>Low</comforts><entertainment>Low</entertainment><necessities>Low</necessities>"
				+ "<neighborhood>Low</neighborhood><security>Low</security></lifestyle></lifestyles>";
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "kit", form => ((frmCreate)form).AddPACKSKit() },
			};

			Dictionary<string, string> pinned = new Dictionary<string, string>
			{
				{ "kit", "Knowsoft (Rating 1) (Music), Armor Piercing (Rating 1), "
					+ "Limitation (Weekends) (Weekends), Den, Low, Aikido, Boxing, Clinch, +1 die for Full Dodge, Clout" },
			};

			KitForm.With("<pack>" + head + "</pack>", kit => AssertAdded(Creation, pinned, ways,
				dialog => Answer(dialog) || FormHost.Confirm<frmSelectPACKSKit>(dialog, () =>
				{
					KitForm.Select(dialog, KitCategory, Kit);
					kit.InnerXml = head + entries;
				}),
				"before: treComplexForms 1 'Knowsoft (Rating 1) (Music)' #id <> 0 ''",
				"before: treComplexForms 2 'Armor Piercing (Rating 1)' #id <cmsComplexFormPlugin> 0 ''",
				"before: treComplexForms 2 'Limitation (Weekends) (Weekends)' #id <cmsComplexFormPlugin> 0 ''",
				"after: treComplexForms 1 'Knowsoft (Rating 4) (Music) (Music)' #id <cmsComplexForm> 0 ''",
				"after: treComplexForms 2 'Armor Piercing (Rating 2)' #id <cmsComplexFormPlugin> 0 ''",
				"after: treComplexForms 2 'Limitation (Weekends) (Music)' #id <cmsComplexFormPlugin> 0 ''"));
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
				// The probe takes this one from the character only.
				added = Lines(form).Where(line => !line.Contains("'Low'")).ToArray();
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

		// The names are pinned: a nameless item looks the same before and after.
		private static void AssertAdded(string fixture, Dictionary<string, string> pinned,
			Dictionary<string, Action<Form>> ways, Func<Form, bool> answer, params string[] differences)
		{
			Dictionary<string, string> names = new Dictionary<string, string>();
			string[] added = null;
			string path = NewFile();

			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				added = Lines(form);
				foreach (string way in ways.Keys)
				{
					string[] before = added;
					ways[way](form);
					added = Lines(form);
					names.Add(way, string.Join(", ", added.Except(before).Select(line => Regex.Match(line, "'(.*?)'").Groups[1].Value)));
				}
				Fixtures.Save(character, path);
			}, answer, Prepare, new[] { FormHost.IDYES, FormHost.IDOK });

			PinnedLines.AssertEqual("names", pinned, names);
			AssertReopened(added, path, differences);
		}

		private static void AssertReopened(string[] added, string path, params string[] differences)
		{
			string[] reopened = null;
			FormHost.Shared.OpenChecked(path, (form, character) => reopened = Lines(form));

			PinnedLines.AssertEqual("nodes", differences, added.Except(reopened).Select(line => "before: " + line)
				.Concat(reopened.Except(added).Select(line => "after: " + line))
				.Select(line => Regex.Replace(line, "#[0-9a-f-]{36}", "#id")));
		}

		private static string NewFile()
		{
			return Path.Combine(Scratch.Fresh("AddedNodes"), "added.chum");
		}

		// Karma, Nuyen and grade for every way.
		private static void Prepare(Character character)
		{
			character.Karma = 1000;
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

		// Sorted: adding an item sorts its tree, opening the character does not.
		private static string[] Lines(Form form)
		{
			return Trees.SelectMany(tree => FormHost.Nodes(FormHost.ControlField<TreeView>(form, tree).Nodes)
				.Select(node => string.Join(" ", tree, node.Level, "'" + node.Text + "'",
					node.Tag == null ? "no tag" : "#" + node.Tag, "<" + node.ContextMenuStrip?.Name + ">", node.ForeColor.Name,
					"'" + node.ToolTipText + "'", node.Nodes.Count > 0 && !node.IsExpanded ? "closed" : "").TrimEnd()))
				.OrderBy(line => line, StringComparer.Ordinal).ToArray();
		}
	}
}
