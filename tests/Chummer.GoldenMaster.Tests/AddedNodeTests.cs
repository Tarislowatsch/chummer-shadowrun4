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

		private static readonly string[] Trees = { "treSpells", "treMartialArts", "treMetamagic", "treLifestyles" };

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
			{ "cyberzombie", form => FormHost.Click(form, "mnuSpecialCyberzombie_Click") },
		};

		// One open form for all ways: opening it takes most of the time.
		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void AnAddedItemLooksAsAfterReopening(string fixture)
		{
			AssertAdded(fixture, new[]
			{
				"before: treLifestyles 1 'Cyberzombie Lifestyle Addition' #id <> 0 ''",
				"after: treLifestyles 1 'Cyberzombie Lifestyle Addition' #id <cmsLifestyleNotes> 0 ''",
			}, Ways, Answer);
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
				+ "<lifestyles><lifestyle><name>Low</name><months>1</months></lifestyle>"
				+ "<lifestyle><name>Den</name><months>1</months><cost>1000</cost><dice>3</dice><multiplier>50</multiplier>"
				+ "<comforts>Low</comforts><entertainment>Low</entertainment><necessities>Low</necessities>"
				+ "<neighborhood>Low</neighborhood><security>Low</security></lifestyle></lifestyles>";
			Dictionary<string, Action<Form>> ways = new Dictionary<string, Action<Form>>
			{
				{ "kit", form => ((frmCreate)form).AddPACKSKit() },
			};

			string[] pinned =
			{
				"before: treLifestyles 1 'Den' no tag <cmsAdvancedLifestyle> 0 ''",
				"before: treMartialArts 1 'Aikido' #Aikido <> 0 ''",
				"after: treLifestyles 1 'Den' #id <cmsAdvancedLifestyle> 0 ''",
				"after: treMartialArts 1 'Aikido' #Aikido <cmsWeapon> 0 ''",
			};

			KitForm.With("<pack>" + head + "</pack>", kit => AssertAdded(Creation, pinned, ways,
				dialog => Answer(dialog) || FormHost.Confirm<frmSelectPACKSKit>(dialog, () =>
				{
					KitForm.Select(dialog, KitCategory, Kit);
					kit.InnerXml = head + entries;
				})));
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
				Save(character, path);
			});

			AssertReopened(new[]
			{
				"before: treLifestyles 1 'Street' #id <> 0 ''",
				"after: treLifestyles 1 'Street' #id <cmsLifestyleNotes> 0 ''",
			}, added, path);
		}

		private static void AssertAdded(string fixture, string[] pinned, Dictionary<string, Action<Form>> ways,
			Func<Form, bool> answer)
		{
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
					Assert.True(added.Except(before).Any(), way + " added nothing.");
				}
				Save(character, path);
			}, answer, Prepare, new[] { FormHost.IDYES, FormHost.IDOK });

			AssertReopened(pinned, added, path);
		}

		private static void AssertReopened(string[] pinned, string[] added, string path)
		{
			string[] reopened = null;
			FormHost.Shared.OpenChecked(path, (form, character) => reopened = Lines(form));

			PinnedLines.AssertEqual("nodes", pinned, added.Except(reopened).Select(line => "before: " + line)
				.Concat(reopened.Except(added).Select(line => "after: " + line))
				.Select(line => Regex.Replace(line, "#[0-9a-f-]{36}", "#id")));
		}

		private static string NewFile()
		{
			return Path.Combine(Scratch.Fresh("AddedNodes"), "added.chum");
		}

		private static void Save(Character character, string path)
		{
			character.FileName = path;
			character.Save();
		}

		// Karma, Nuyen and grade for every way, and what a cyberzombie needs.
		private static void Prepare(Character character)
		{
			character.Karma = 1000;
			character.Options.ConfirmKarmaExpense = false;
			character.IgnoreRules = true;
			character.Spells.Clear();
			character.InitiateGrade = 3;
			KarmaUndoTests.AddMartialArt(character, 2);
			character.Cyberware.Add(new Cyberware(character)
			{
				Name = "Invoked Memory Stimulator", ESS = "7", Capacity = "0", Cost = "0", Avail = "0",
				Grade = GlobalOptions.CyberwareGrades.GetGrade("Standard"),
			});
		}

		private static bool Answer(Form dialog)
		{
			return KarmaUndoTests.PickSpell(dialog, "Manabolt")
				|| Pick<frmSelectMartialArt>(dialog, "lstMartialArts", "Boxing")
				|| Pick<frmSelectMartialArtManeuver>(dialog, "lstManeuvers", "Clinch")
				|| Pick<frmSelectMartialArtAdvantage>(dialog, "lstAdvantages", "+1 DV on Club attacks")
				|| Pick<frmSelectMetamagic>(dialog, "lstMetamagic", "Quickening")
				|| Pick<frmSelectLifestyle>(dialog, "lstLifestyles", "Low")
				|| FormHost.Confirm<frmSelectAdvancedLifestyle>(dialog,
					() => FormHost.ControlField<TextBox>(dialog, "txtLifestyleName").Text = "Own")
				|| KarmaUndoTests.DesignSpell(dialog, "Homemade")
				|| FormHost.Confirm<frmDiceHits>(dialog, () => { });
		}

		private static bool Pick<T>(Form dialog, string list, string name) where T : Form
		{
			return FormHost.Confirm<T>(dialog, () => KarmaUndoTests.Choose(dialog, list, name));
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
