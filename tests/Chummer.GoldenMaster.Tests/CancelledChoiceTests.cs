using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - an entry that comes with a metatype, kit or suite stays when the user cancels its choice
	// - it needs an id of its own: in the print, in the save and on its tree node
	[Collection(AppHost.Collection)]
	public class CancelledChoiceTests
	{
		private const string Creation = @"examples\Combat Mage.chum";
		private const string Career = @"Horizon Adventures\Fistful of Credsticks\Bandril.chum";
		private const string KitCategory = "Gear Kits";
		private const string KitOfEveryKind = "Probe Kit";

		[Theory]
		[InlineData("metatypes.xml", "Metahuman", "Elf", "Xapiri Thëpë",
			new[] { "Allergy (Uncommon, Mild)", "Allergy (Uncommon, Mild)" })]
		[InlineData("critters.xml", "Insect Spirits", "Nymph Spirit", "None", new[] { "Innate Spell" })]
		public void AMetatypesEntriesGetIds(
			string file, string category, string metatype, string metavariant, string[] kept)
		{
			Character character = new Character();
			FormHost.Result result = ChooseMetatype(character, file, category, metatype, metavariant);

			Assert.Null(result.Error);
			Assert.NotEmpty(result.DialogTexts);
			string[] names = character.Qualities.Select(quality => quality.Name)
				.Concat(character.CritterPowers.Select(power => power.Name)).ToArray();
			Assert.Equal(kept, names.Where(kept.Contains));
			AssertEveryIdIsItsOwn(character);
		}

		internal static FormHost.Result ChooseMetatype(
			Character character, string file, string category, string metatype, string metavariant)
		{
			return FormHost.Shared.Run(metatype, run =>
			{
				using (frmMetatype form = new frmMetatype(character))
				{
					form.XmlFile = file;
					FormHost.ShowQuietly(form, run);
					FormHost.ControlField<ComboBox>(form, "cboCategory").SelectedValue = category;
					FormHost.ControlField<ListBox>(form, "lstMetatypes").SelectedValue = metatype;
					FormHost.ControlField<ComboBox>(form, "cboMetavariant").SelectedValue = metavariant;
					FormHost.Click(form, "cmdOK_Click");
				}
				return null;
			});
		}

		[Theory]
		[InlineData("Attribute Kits", "Wise Shaman", 1)]
		[InlineData(KitCategory, "Forging Kit", 3)]
		public void AKitsEntriesGetIds(string category, string kit, int cancelled)
		{
			AddCancelled(Creation, cancelled, form => ((frmCreate)form).AddPACKSKit(),
				dialog => FormHost.Confirm<frmSelectPACKSKit>(dialog,
					() => KitSpiritTests.SelectKit(dialog, category, kit)));
		}

		// - a user's own kit can hold any item that asks for a choice
		// - no kit in the data has one of every kind
		[Fact]
		public void EveryKindOfKitEntryGetsAnId()
		{
			XmlNode packs = XmlManager.Instance.Load("packs.xml").SelectSingleNode("/chummer/packs");
			XmlDocumentFragment kit = packs.OwnerDocument.CreateDocumentFragment();
			kit.InnerXml = "<pack><name>" + KitOfEveryKind + "</name><category>" + KitCategory + "</category>"
				+ "<qualities><positive><quality>Aptitude</quality></positive>"
				+ "<negative><quality>Allergy (Uncommon, Mild)</quality></negative></qualities>"
				+ "<programs><program><name>Knowsoft</name><rating>1</rating>"
				+ "<options><option><name>Limitation</name><rating>1</rating></option></options></program></programs>"
				+ "<spells><spell>Corrode [Object]</spell></spells>"
				+ "<armors><armor><name>Armor Jacket</name>"
				+ "<mods><mod><name>Feywear (Inspired)</name></mod></mods></armor></armors>"
				+ "<cyberwares><cyberware><name>Obvious Full Arm</name><grade>Standard</grade>"
				+ "<cyberwares><cyberware><name>Single Cybereye</name><rating>1</rating></cyberware></cyberwares>"
				+ "</cyberware></cyberwares>"
				+ "<biowares><bioware><name>Chemical Gland</name><grade>Standard</grade></bioware></biowares>"
				+ "<gears><gear><name>Maneuver</name></gear></gears>"
				+ "<vehicles><vehicle><name>Steel Lynx (Large)</name>"
				+ "<gears><gear><name>Maneuver</name></gear></gears></vehicle></vehicles></pack>";
			XmlNode added = packs.AppendChild(kit.FirstChild);
			try
			{
				// 11 choices, the gland's cost and the drone's own preset choice.
				AKitsEntriesGetIds(KitCategory, KitOfEveryKind, 13);
			}
			finally
			{
				packs.RemoveChild(added);
			}
		}

		[Theory]
		[InlineData(Creation)]
		[InlineData(Career)]
		public void ASuitesEntriesGetIds(string fixture)
		{
			AddCancelled(fixture, 1, form => FormHost.Click(form, "mnuSpecialAddCyberwareSuite_Click"),
				dialog => FormHost.Confirm<frmSelectCyberwareSuite>(dialog,
					() => FormHost.ControlField<ListBox>(dialog, "lstCyberware").SelectedItem
						= "Ares Bodyguard"));
		}

		// A quality kept without its choice asks again when its removal is undone.
		[Fact]
		public void AQualityBroughtBackByAnUndoGetsAnId()
		{
			AddCancelled(Career, 1, form =>
			{
				ExpenseUndo undo = new ExpenseUndo();
				undo.CreateKarma(KarmaExpenseType.RemoveQuality, "Allergy (Uncommon, Mild)");
				ExpenseLogEntry removal = new ExpenseLogEntry { Type = ExpenseType.Karma, Undo = undo };
				FormHost.ControlField<Character>(form, "_objCharacter").ExpenseEntries.Add(removal);
				((frmCareer)form).PopulateExpenseList();
				// Without its handle the list on the hidden tab reports no selection.
				ListView list = FormHost.ControlField<ListView>(form, "lstKarma");
				Assert.NotEqual(IntPtr.Zero, list.Handle);
				list.Items.Cast<ListViewItem>().Single(item => item.SubItems[3].Text == removal.InternalId).Selected = true;
				FormHost.Click(form, "tsUndoKarmaExpense_Click");
			}, dialog => false, new[] { FormHost.IDYES });
		}

		// - an old save names its qualities only: Load creates them, and those of the metatype
		// - no metatype in the data asks in all four of its lists
		[Fact]
		public void QualitiesOfAnOldSaveGetIds()
		{
			XmlNode metatypes = XmlManager.Instance.Load("metatypes.xml")
				.SelectSingleNode("/chummer/metatypes");
			XmlDocumentFragment probe = metatypes.OwnerDocument.CreateDocumentFragment();
			probe.InnerXml = "<metatype><name>Probe</name><source>SR4</source><page>1</page>"
				+ "<qualities><positive><quality>Aptitude</quality></positive>"
				+ "<negative><quality>Allergy (Uncommon, Mild)</quality></negative></qualities>"
				+ "<metavariants><metavariant><name>Probe Variant</name><source>SR4</source><page>1</page>"
				+ "<qualities><positive><quality>Black Market Pipeline</quality></positive>"
				+ "<negative><quality>Allergy (Common, Mild)</quality></negative></qualities>"
				+ "</metavariant></metavariants></metatype>";
			XmlDocument save = new XmlDocument();
			save.Load(Path.Combine(Fixtures.CharactersDir, Creation));
			save.SelectSingleNode("/character/metatype").InnerText = "Probe";
			save.SelectSingleNode("/character/metavariant").InnerText = "Probe Variant";
			save.SelectSingleNode("/character/qualities").InnerXml = "<quality>Codeslinger [10 BP]</quality>";
			string path = Path.Combine(Scratch.Fresh("CancelledChoice"), "old.chum");
			save.Save(path);

			Character character = null;
			XmlNode added = metatypes.AppendChild(probe.FirstChild);
			try
			{
				FormHost.Result result = FormHost.Shared.Run("old save", run =>
				{
					character = Fixtures.LoadFile(path, new RecordingMugshotStore());
					return null;
				});
				Assert.Null(result.Error);
				Assert.Equal(5, result.DialogTexts.Length);
				Assert.Equal(5, character.Qualities.Count);
				AssertEveryIdIsItsOwn(character);
			}
			finally
			{
				metatypes.RemoveChild(added);
			}
		}

		// The bonuses of an entry name it by its id: a new one would orphan them.
		[Fact]
		public void AnEntryWithAnIdKeepsIt()
		{
			Quality quality = new Quality(new Character());
			string id = quality.InternalId;
			TreeNode node = new TreeNode { Tag = id };

			quality.KeepWithoutChoice(node);

			Assert.NotEqual(Guid.Empty.ToString(), id);
			Assert.Equal(id, quality.InternalId);
			Assert.Equal(id, node.Tag);
		}

		// Older versions saved the empty id after a cancelled choice.
		[Theory]
		[InlineData(@"examples\Combat Mage.chum")]
		[InlineData(@"examples\Drone Rigger.chum")]
		[InlineData(@"constructed\Technomancer (complex form option).chum")]
		[InlineData(@"10 Mercs\New Assets\Azadeh.chum")]
		public void AnEmptyIdInASaveIsReplaced(string fixture)
		{
			XmlDocument save = new XmlDocument();
			save.Load(Path.Combine(Fixtures.CharactersDir, fixture));
			XmlNodeList ids = save.SelectNodes("//*[self::quality or self::spell or self::techprogram"
				+ " or self::programoption or self::gear or self::cyberware or self::armor or self::armormod"
				+ " or self::critterpower or self::metamagic]/guid");
			Assert.True(ids.Count > 1);
			foreach (XmlNode id in ids)
				id.InnerText = Guid.Empty.ToString();
			string path = Path.Combine(Scratch.Fresh("CancelledChoice"), "empty ids.chum");
			save.Save(path);

			AssertEveryIdIsItsOwn(Fixtures.LoadFile(path, new RecordingMugshotStore()));
		}

		// Every dialog without an answer is cancelled.
		private static void AddCancelled(string fixture, int cancelled, Action<Form> add,
			Func<Form, bool> answer, int[] buttons = null)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				character.Nuyen = 10000000;
				HashSet<string> before = new HashSet<string>(Ids(Print(character)));
				add(form);
				string[] added = AssertEveryIdIsItsOwn(character).Where(id => !before.Contains(id)).ToArray();

				// The form takes the tab of this tree out for anyone but a technomancer.
				TreeView complexForms = FormHost.ControlField<TreeView>(form, "treComplexForms");
				string[] tags = Trees(form).Concat(new[] { complexForms })
					.SelectMany(tree => Tags(tree.Nodes)).ToArray();
				Assert.True(added.Length >= cancelled);
				Assert.Empty(added.Except(tags));
			}, answer, buttons: buttons);

			Assert.Equal(cancelled, result.DialogTexts.Count(text => text.EndsWith("-> WM_CLOSE")));
		}

		// Returns the ids of the print.
		private static string[] AssertEveryIdIsItsOwn(Character character)
		{
			XmlDocument print = Print(character);
			character.FileName = Path.Combine(Scratch.Fresh("CancelledChoice"), "saved.chum");
			character.Save();
			XmlDocument save = new XmlDocument();
			save.Load(character.FileName);

			foreach (XmlDocument document in new[] { print, save })
			{
				Assert.Empty(document.SelectNodes("//*[guid = '" + Guid.Empty + "']").Cast<XmlNode>()
					.Select(entry => entry.Name + " " + entry["name"]?.InnerText));
				string[] ids = Ids(document);
				Assert.NotEmpty(ids);
				Assert.Equal(ids.Distinct(), ids);
			}
			return Ids(print);
		}

		private static XmlDocument Print(Character character)
		{
			XmlDocument print = new XmlDocument();
			print.LoadXml(Fixtures.PrintLoaded(character));
			return print;
		}

		// An expense has no tree node.
		private static string[] Ids(XmlDocument document)
		{
			return document.SelectNodes("//*[not(self::expense)]/guid").Cast<XmlNode>()
				.Select(id => id.InnerText).ToArray();
		}

		private static IEnumerable<TreeView> Trees(Control control)
		{
			return control.Controls.Cast<Control>().SelectMany(Trees)
				.Concat(control.Controls.OfType<TreeView>());
		}

		private static IEnumerable<string> Tags(TreeNodeCollection nodes)
		{
			return nodes.Cast<TreeNode>().SelectMany(node =>
				Tags(node.Nodes).Concat(new[] { (node.Tag ?? "").ToString() }));
		}
	}
}
