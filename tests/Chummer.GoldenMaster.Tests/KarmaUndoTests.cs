using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Raising something for karma in career mode, then undoing it from the karma list.
	[Collection(AppHost.Collection)]
	public class KarmaUndoTests
	{
		private const string Magician = KarmaRaiseTests.Magician;
		// Two echoes at grade 2: the next one costs karma.
		private const string Technomancer = KarmaRaiseTests.Technomancer;
		private const int Karma = 200;
		private const string Ungrouped = "Perception";
		private const string Exotic = "Exotic Melee Weapon";
		internal const string Stacked = @"constructed\Thomas McAllister (stacked focus).chum";

		// Two exotic skills of one name: only the specialization tells them apart.
		[Theory]
		[InlineData(Ungrouped, "")]
		[InlineData(Exotic, "Garrote")]
		[InlineData(Exotic, "Whip")]
		public void AnUndoneSkillRaiseDropsBack(string name, string specialization)
		{
			Undo(Magician, character =>
			{
				character.Skills.Single(skill => skill.Name == Ungrouped).Rating = 2;
				foreach (string exotic in new[] { "Garrote", "Whip" })
					character.Skills.Add(new Skill(character)
					{
						Name = Exotic, SkillCategory = "Combat Active", ExoticSkill = true,
						Attribute = "AGI", Rating = 2, Specialization = exotic,
					});
			}, form =>
			{
				SkillControl raised = Skills(form).Single(skill => skill.SkillName == name
					&& (specialization == "" || skill.SkillSpec == specialization));
				FormHost.Click(raised, "cmdImproveSkill_Click");
				Assert.Equal(3, raised.SkillRating);
			}, (form, character) =>
			{
				Assert.Equal(2, Rating(form, Ungrouped, ""));
				Assert.Equal(2, Rating(form, Exotic, "Garrote"));
				Assert.Equal(2, Rating(form, Exotic, "Whip"));
			});
		}

		// From scratch: the undo must leave no grade bonus at all.
		[Theory]
		[InlineData(Magician, false)]
		[InlineData(Magician, true)]
		[InlineData(Technomancer, false)]
		[InlineData(Technomancer, true)]
		public void AnUndoneGradeTakesBackItsMaximum(string fixture, bool fromScratch)
		{
			int grade = 0;
			int maximum = 0;
			string[] grades = null;
			Undo(fixture, character =>
			{
				if (!fromScratch)
					return;
				character.InitiationGrades.Clear();
				character.InitiateGrade = 0;
				character.SubmersionGrade = 0;
				character.Improvements.RemoveAll(improvement => IsGradeBonus(improvement));
			}, form =>
			{
				Character character = Of(form);
				grade = Grade(character);
				maximum = Maximum(character);
				grades = Grades(form);
				FormHost.Click(form, "cmdImproveInitiation_Click");
				Assert.Equal(grades.Length + 1, Grades(form).Length);
				Assert.Equal(grade + 1, Grade(character));
				Assert.Equal(maximum + 1, Maximum(character));
			}, (form, character) =>
			{
				Assert.Equal(grade, Grade(character));
				Assert.Equal(maximum, Maximum(character));
				Assert.Equal(grades, Grades(form));
				Assert.Equal(grade.ToString(), FormHost.ControlField<Label>(form, "lblInitiateGrade").Text);
			});
		}

		[Theory]
		[InlineData(Magician, "Quickening")]
		[InlineData(Technomancer, "System Upgrade")]
		public void AnUndoneMetamagicTakesItsBonusAlong(string fixture, string metamagic)
		{
			Undo(fixture, character => { }, form =>
			{
				FormHost.Click(form, "cmdAddMetamagic_Click");
				Character character = Of(form);
				Assert.Contains(metamagic, character.Metamagics.Select(entry => entry.Name));
			}, (form, character) =>
			{
				Assert.DoesNotContain(metamagic, character.Metamagics.Select(entry => entry.Name));
			}, dialog => Pick<frmSelectMetamagic>(dialog, "lstMetamagic", metamagic));
		}

		// Biowire grants its grade: the undone submersion lowers the bonus with it.
		[Fact]
		public void AnUndoneGradeLowersAnEchoThatFollowsIt()
		{
			Metamagic biowire = null;
			Undo(Technomancer, character =>
			{
				XmlNode echo = Data("echoes.xml", "/chummer/echoes/echo", "Biowire");
				biowire = new Metamagic(character);
				biowire.Create(echo, character, Improvement.ImprovementSource.Echo);
				character.Metamagics.Add(biowire);
				character.Metamagics.Add(WithoutBonus(character));
				Follow(character, biowire);
			}, form =>
			{
				FormHost.Click(form, "cmdImproveInitiation_Click");
				AssertFollows(Of(form), biowire);
			}, (form, character) => AssertFollows(character, biowire));
		}

		// Its natural weapon goes with it.
		[Fact]
		public void AnUndoneQualityTakesItsWeaponAlong()
		{
			string[] weapons = null;
			Undo(Magician, character => weapons = character.Weapons.Select(weapon => weapon.Name).ToArray(),
				form =>
				{
					FormHost.Click(form, "cmdAddQuality_Click");
					Assert.Contains("Goring Horns", Of(form).Weapons.Select(weapon => weapon.Name));
				}, (form, character) =>
				{
					Assert.DoesNotContain("Goring Horns", QualityNames(character));
					Assert.Equal(weapons, character.Weapons.Select(weapon => weapon.Name));
				}, dialog => Pick<frmSelectQuality>(dialog, "lstQualities", "Goring Horns"));
		}

		[Fact]
		public void AnUndoneQualityTakesItsBonusAlong()
		{
			Undo(Magician, character => { }, form =>
			{
				FormHost.Click(form, "cmdAddQuality_Click");
				Quality added = Of(form).Qualities.Last();
				Assert.Equal("Toughness", added.Name);
				Assert.Contains(Of(form).Improvements, entry => entry.SourceName == added.InternalId);
			}, (form, character) =>
				Assert.DoesNotContain("Toughness", QualityNames(character)),
			dialog => Pick<frmSelectQuality>(dialog, "lstQualities", "Toughness"));
		}

		// Rituals hang on the last node of the tree.
		[Theory]
		[InlineData("Manabolt")]
		[InlineData("Ley Sight")]
		public void AnUndoneSpellIsForgotten(string name)
		{
			Undo(Magician, character => character.Spells.Clear(), form =>
			{
				FormHost.Click(form, "cmdAddSpell_Click");
				Assert.Equal(name, Of(form).Spells.Single().Name);
			}, (form, character) => Assert.Empty(character.Spells),
			dialog => PickSpell(dialog, name));
		}

		// - a translated tree shows another text than the name the undo entry holds
		// - an advantage picked since the purchase goes with its art
		[Theory]
		[InlineData(false, false)]
		[InlineData(true, false)]
		[InlineData(false, true)]
		public void AnUndoneMartialArtIsForgotten(bool translated, bool advantage)
		{
			Undo(Magician, character => character.MartialArts.Clear(), form =>
			{
				FormHost.Click(form, "cmdAddMartialArt_Click");
				MartialArt art = Of(form).MartialArts.Single();
				if (translated)
					Node(form, "treMartialArts", art.Name).Text = "Translated";
				if (advantage)
					AddAdvantage(Of(form), art);
			}, (form, character) => Assert.Empty(character.MartialArts),
			dialog => Pick<frmSelectMartialArt>(dialog, "lstMartialArts", "Arnis De Mano"));
		}

		// The label shows the selected art only.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AnUndoneMartialArtRaiseDropsBack(bool selected)
		{
			Undo(Magician, character => AddMartialArt(character, 1), form =>
			{
				Pick(form, "treMartialArts", "Arnis De Mano");
				FormHost.Click(form, "cmdImproveMartialArtsRating_Click");
				Assert.Equal(2, Of(form).MartialArts.Single().Rating);
				if (!selected)
					FormHost.ControlField<TreeView>(form, "treMartialArts").SelectedNode = null;
			}, (form, character) =>
			{
				Assert.Equal(1, character.MartialArts.Single().Rating);
				Assert.Equal(selected ? "1" : "2",
					FormHost.ControlField<Label>(form, "lblMartialArtsRating").Text);
			});
		}

		[Fact]
		public void AnUndoneManeuverIsForgotten()
		{
			Undo(Magician, character =>
			{
				AddMartialArtWithManeuvers(character, 1, 0);
			}, form =>
			{
				FormHost.Click(form, "cmdAddManeuver_Click");
				Assert.Equal("Clinch", Of(form).MartialArtManeuvers.Single().Name);
			}, (form, character) => Assert.Empty(character.MartialArtManeuvers),
			dialog => Pick<frmSelectMartialArtManeuver>(dialog, "lstManeuvers", "Clinch"));
		}

		// Its bonus goes with it.
		[Fact]
		public void AnUndoneComplexFormIsForgotten()
		{
			Undo(Technomancer, character => character.TechPrograms.Clear(), form =>
			{
				FormHost.Click(form, "cmdAddComplexForm_Click");
				Assert.Equal("Empathy Software", Of(form).TechPrograms.Single().Name);
			}, (form, character) => Assert.Empty(character.TechPrograms),
			dialog => PickProgram(dialog, "Empathy Software"));
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void AnUndoneComplexFormRaiseDropsBack(bool option)
		{
			Undo(Technomancer, character => AddComplexForm(character, true), form =>
			{
				TechProgram program = Of(form).TechPrograms.Single();
				Pick(form, "treComplexForms",
					option ? program.Options.Single().InternalId : program.InternalId);
				FormHost.Click(form, "cmdImproveComplexForm_Click");
				Assert.Equal(option ? 4 : 5, program.Rating);
				Assert.Equal(option ? 2 : 1, program.Options.Single().Rating);
			}, (form, character) =>
			{
				TechProgram program = character.TechPrograms.Single();
				Assert.Equal(4, program.Rating);
				Assert.Equal(1, program.Options.Single().Rating);
				Assert.Equal(option ? "1" : "4",
					FormHost.ControlField<Label>(form, "lblComplexFormRating").Text);
			});
		}

		// Limitation asks for a text and keeps it as an improvement.
		[Theory]
		[InlineData("Armor Piercing")]
		[InlineData("Limitation")]
		public void AnUndoneComplexFormOptionIsForgotten(string name)
		{
			Undo(Technomancer, character => AddComplexForm(character, false), form =>
			{
				ClickAddOption(form);
				Assert.Equal(name, Of(form).TechPrograms.Single().Options.Single().Name);
			}, (form, character) => Assert.Empty(character.TechPrograms.Single().Options),
			dialog => Pick<frmSelectProgramOption>(dialog, "lstOptions", name)
				|| EnterText(dialog));
		}

		// Without a form: there, unchecking the node unbinds as well.
		[Fact]
		public void TheDomainAloneFreesAFocus()
		{
			Character character = Fixtures.Load(Magician, new RecordingMugshotStore());
			Gear focus = AddFocus(character);
			string[] before = Improvements(character);
			int foci = character.Foci.Count;
			character.Foci.Add(new Focus { GearId = focus.InternalId, Rating = 1 });
			focus.Bonded = true;
			ImprovementManager manager = new ImprovementManager(character);
			manager.CreateImprovements(Improvement.ImprovementSource.Gear, focus.InternalId, focus.Bonus, false, 1, focus.Name);
			manager.Commit();
			Assert.NotEqual(before, Improvements(character));
			ExpenseLogEntry entry = new ExpenseLogEntry { Undo = new ExpenseUndo() };
			entry.Undo.CreateKarma(KarmaExpenseType.BindFocus, focus.InternalId);

			KarmaUndo.TakeBack(character, manager, entry);

			Assert.False(focus.Bonded);
			Assert.Equal(foci, character.Foci.Count);
			Assert.Equal(before, Improvements(character));
		}

		// Unchecked by hand, the binding is lost without a refund.
		[Fact]
		public void AnUncheckedFocusIsFreed()
		{
			Gear focus = null;
			FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				string[] before = Improvements(character);
				int foci = character.Foci.Count;
				Node(form, "treFoci", focus.InternalId).Checked = true;
				Assert.True(focus.Bonded);
				int karma = character.Karma;

				Node(form, "treFoci", focus.InternalId).Checked = false;

				Assert.False(focus.Bonded);
				Assert.Equal(foci, character.Foci.Count);
				Assert.Equal(before, Improvements(character));
				Assert.Equal(karma, character.Karma);
			}, dialog => false, character =>
			{
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = Karma;
				focus = AddFocus(character);
			}, new[] { FormHost.IDYES });
		}

		// Unbinding takes the bonus: the undo leaves the gear itself.
		[Fact]
		public void AnUndoneBindingFreesTheFocus()
		{
			Gear focus = null;
			int foci = 0;
			Undo(Magician, character =>
			{
				focus = AddFocus(character);
				foci = character.Foci.Count;
			}, form =>
			{
				Node(form, "treFoci", focus.InternalId).Checked = true;
				Assert.True(focus.Bonded);
				Assert.Equal(foci + 1, Of(form).Foci.Count);
				Assert.Contains(Of(form).Improvements, entry => entry.SourceName == focus.InternalId);
			}, (form, character) =>
			{
				Assert.False(focus.Bonded);
				Assert.Equal(foci, character.Foci.Count);
				Assert.Contains(focus, character.Gear);
			});
		}

		[Fact]
		public void AnUndoneBindingFreesTheStackedFocus()
		{
			StackedFocus stack = null;
			Undo(Stacked, character =>
			{
				stack = character.StackedFoci.Single();
				stack.Gear[0].Bonus = Data("gear.xml", "/chummer/gears/gear", "Power Focus")["bonus"];
			}, form =>
			{
				Node(form, "treFoci", stack.InternalId).Checked = true;
				Assert.True(stack.Bonded);
				Assert.Contains(Of(form).Improvements, entry => entry.SourceName == stack.InternalId);
			}, (form, character) =>
			{
				Assert.False(stack.Bonded);
				Assert.Contains(stack, character.StackedFoci);
			});
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AnUndoneGroupChangeRestoresTheMembership(bool join)
		{
			Undo(Magician, character => character.GroupMember = !join, form =>
			{
				FormHost.ControlField<CheckBox>(form, "chkJoinGroup").Checked = join;
				Assert.Equal(join, Of(form).GroupMember);
			}, (form, character) =>
			{
				Assert.Equal(!join, character.GroupMember);
				Assert.Equal(!join, FormHost.ControlField<CheckBox>(form, "chkJoinGroup").Checked);
			});
		}

		// The refund does not depend on what became of the purchase.
		[Theory]
		[InlineData(Magician, "Spell", "treSpells", "Manabolt")]
		[InlineData(Magician, "MartialArt", "treMartialArts", "Arnis De Mano")]
		[InlineData(Technomancer, "ComplexForm", "treComplexForms", "Empathy Software")]
		[InlineData(Technomancer, "Metamagic", "treMetamagic", "System Upgrade")]
		public void APurchaseDeletedSinceIsStillRefunded(string fixture, string kind, string tree, string name)
		{
			Undo(fixture, character => character.MartialArts.Clear(), form =>
			{
				string[] before = Improvements(Of(form));
				string[] trees = Trees(form);
				FormHost.Click(form, "cmdAdd" + kind + "_Click");
				Pick(form, tree, Of(form).ExpenseEntries.Last().Undo.ObjectId);
				if (kind == "MartialArt")
					AddAdvantage(Of(form), Of(form).MartialArts.Single());

				FormHost.Click(form, "cmdDelete" + kind + "_Click");

				Assert.Equal(before, Improvements(Of(form)));
				Assert.Equal(trees, Trees(form));
			}, (form, character) => { }, dialog =>
				PickSpell(dialog, name)
				|| Pick<frmSelectMartialArt>(dialog, "lstMartialArts", name)
				|| PickProgram(dialog, name)
				|| Pick<frmSelectMetamagic>(dialog, "lstMetamagic", name));
		}

		// - an id nobody has: the purchase is gone since
		// - an attribute cannot be gone, a group change has no id
		[Fact]
		public void AnUnknownPurchaseIsOnlyRefunded()
		{
			Character character = Fixtures.Load(Technomancer, new RecordingMugshotStore());
			AddComplexForm(character, true);
			string before = Fixtures.PrintLoaded(character);
			string[] improvements = Improvements(character);
			int saved = character.Karma, karma = saved;
			foreach (KarmaExpenseType type in Enum.GetValues(typeof(KarmaExpenseType)).Cast<KarmaExpenseType>()
				.Except(new[] { KarmaExpenseType.ImproveAttribute, KarmaExpenseType.JoinGroup, KarmaExpenseType.LeaveGroup }))
			{
				ExpenseLogEntry entry = new ExpenseLogEntry { Type = ExpenseType.Karma, Amount = -7, Undo = new ExpenseUndo() };
				entry.Undo.CreateKarma(type, Guid.NewGuid().ToString());
				character.ExpenseEntries.Add(entry);

				Assert.Empty(KarmaUndo.TakeBack(character, new ImprovementManager(character), entry));

				Assert.Equal(karma += 7, character.Karma);
				Assert.DoesNotContain(entry, character.ExpenseEntries);
			}
			character.Karma = saved;
			Assert.Equal(improvements, Improvements(character));
			Assert.Equal(before, Fixtures.PrintLoaded(character));
		}

		// - a cancelled choice rolls back what its manager has not committed
		// - not reachable via the form: UpdateCharacterInfo commits after every handler
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AGradeBonusOutlastsALaterCancelledChoice(bool magic)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				ImprovementManager manager = new ImprovementManager(character);
				manager.SetGradeBonus(magic, 1);
				string[] before = Improvements(character);
				XmlNode choice = XmlManager.Instance.Load("powers.xml").SelectSingleNode(
					"/chummer/powers/power[name = \"Improved Ability (Combat)\"]/bonus");

				Assert.False(manager.CreateImprovements(
					Improvement.ImprovementSource.Power, "cancelled", choice));

				Assert.Equal(before, Improvements(character));
			}, dialog => false);

			Assert.Single(result.DialogTitles, "Choose a Skill");
		}

		// - answers every message box with Yes: the undo asks first
		// - the improvements and every tree must be as before the purchase
		private static void Undo(string fixture, Action<Character> prepare, Action<Form> raise,
			Action<Form, Character> check, Func<Form, bool> answer = null)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string[] before = Improvements(character);
				string[] trees = Trees(form);
				raise(form);
				Assert.True(character.Karma < Karma);

				UndoLastExpense(form, character);

				Assert.Equal(Karma, character.Karma);
				Assert.Equal(before, Improvements(character));
				Assert.Equal(trees, Trees(form));
				check(form, character);
				Assert.False(FormHost.ControlField<bool>(form, "_blnSkipRefresh"));
			}, answer ?? (dialog => false),
			character =>
			{
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = Karma;
				prepare(character);
			}, new[] { FormHost.IDYES });

			string undo = LanguageManager.Instance.GetString("MessageTitle_UndoExpense");
			Assert.Single(result.DialogTitles, undo);
			// The undo itself asks nothing else.
			Assert.Equal(undo, result.DialogTitles.Last());
		}

		internal static Character Of(Form form)
		{
			return FormHost.ControlField<Character>(form, "_objCharacter");
		}

		internal static XmlNode Data(string file, string path, string name)
		{
			return XmlManager.Instance.Load(file).SelectSingleNode(path + "[name = \"" + name + "\"]");
		}

		internal static void Follow(Character character, Metamagic echo)
		{
			ImprovementManager manager = new ImprovementManager(character);
			manager.RemoveImprovements(echo.SourceType, echo.InternalId);
			manager.CreateImprovements(echo.SourceType, echo.InternalId, echo.Bonus, false,
				Grade(character), echo.DisplayNameShort);
			manager.Commit();
		}

		// The follower's bonus is the grade itself.
		internal static void AssertFollows(Character character, Metamagic follower)
		{
			Improvement granted = character.Improvements.Single(entry => entry.SourceName == follower.InternalId);
			Assert.Equal(follower.SourceType, granted.ImproveSource);
			Assert.Equal(Grade(character), granted.Value);
		}

		internal static Metamagic WithoutBonus(Character character)
		{
			Metamagic echo = new Metamagic(character);
			echo.Create(Data("echoes.xml", "/chummer/echoes/echo", "Blur"), character,
				Improvement.ImprovementSource.Echo);
			Assert.Null(echo.Bonus);
			return echo;
		}

		internal static Gear AddFocus(Character character, int force = 1)
		{
			Gear focus = new Gear(character);
			focus.Create(Data("gear.xml", "/chummer/gears/gear", "Power Focus"), character,
				new TreeNode(), force, new List<Weapon>(), new List<TreeNode>(), "", false, false, false);
			character.Gear.Add(focus);
			return focus;
		}

		private static string[] Grades(Form form)
		{
			return FormHost.ControlField<ListBox>(form, "lstInitiation").Items.Cast<string>().ToArray();
		}

		internal static Quality AddQuality(Character character, string name,
			QualitySource source = QualitySource.Selected, string text = "")
		{
			Quality quality = new Quality(character);
			quality.Create(Data("qualities.xml", "/chummer/qualities/quality", name), character, source,
				new TreeNode(), new List<Weapon>(), new List<TreeNode>(), text);
			character.Qualities.Add(quality);
			return quality;
		}

		internal static Spell AddSpell(Character character)
		{
			Spell spell = new Spell(character);
			spell.Create(Data("spells.xml", "/chummer/spells/spell", "Manabolt"), character);
			character.Spells.Clear();
			character.Spells.Add(spell);
			return spell;
		}

		internal static void AddMartialArt(Character character, int rating, string name = "Arnis De Mano")
		{
			MartialArt art = new MartialArt(character);
			art.Create(Data("martialarts.xml", "/chummer/martialarts/martialart", name), character);
			art.Rating = rating;
			character.MartialArts.Clear();
			character.MartialArts.Add(art);
		}

		internal static void AddMartialArtWithManeuvers(Character character, int rating, int maneuvers)
		{
			AddMartialArt(character, rating);
			SetManeuvers(character, maneuvers);
		}

		internal static void SetManeuvers(Character character, int count)
		{
			character.MartialArtManeuvers.Clear();
			character.MartialArtManeuvers.AddRange(Enumerable.Range(0, count).Select(i => new MartialArtManeuver(character)));
		}

		internal static void SetAdvantages(Character character, MartialArt art, int count)
		{
			art.Advantages.Clear();
			art.Advantages.AddRange(Enumerable.Range(0, count).Select(i => new MartialArtAdvantage(character)));
		}

		// To the art of AddMartialArt, always the first one.
		internal static void ClickAddAdvantage(Form form)
		{
			Pick(form, "treMartialArts", Of(form).MartialArts.First().Name);
			FormHost.Click(form, "tsMartialArtsAddAdvantage_Click");
		}

		// To the only complex form.
		internal static void ClickAddOption(Form form)
		{
			Pick(form, "treComplexForms", Of(form).TechPrograms.Single().InternalId);
			FormHost.Click(form, "tsAddComplexFormOption_Click");
		}

		private static void AddAdvantage(Character character, MartialArt art)
		{
			MartialArtAdvantage advantage = new MartialArtAdvantage(character);
			advantage.Create(Data("martialarts.xml", "/chummer/martialarts/martialart/advantages/advantage",
				"+1 DV on Club attacks"), character);
			art.Advantages.Add(advantage);
			Assert.Contains(character.Improvements, entry => entry.SourceName == advantage.InternalId);
		}

		internal static void AddComplexForm(Character character, bool withOption)
		{
			TechProgram program = new TechProgram(character);
			program.Create(Data("programs.xml", "/chummer/programs/program", "Attack"), character);
			program.Rating = 4;
			character.TechPrograms.Clear();
			character.TechPrograms.Add(program);
			if (!withOption)
				return;
			TechProgramOption option = new TechProgramOption(character);
			option.Create(Data("programs.xml", "/chummer/options/option", "Armor Piercing"), character);
			option.Rating = 1;
			program.Options.Add(option);
		}

		internal static void Choose(Form dialog, string list, string name)
		{
			FormHost.ControlField<ListBox>(dialog, list).SelectedValue = name;
		}

		internal static bool Pick<T>(Form dialog, string list, string name) where T : Form
		{
			return FormHost.Confirm<T>(dialog, () => Choose(dialog, list, name));
		}

		// A power of a quality brings its text along.
		internal static bool EnterText(Form dialog)
		{
			return FormHost.Confirm<frmSelectText>(dialog, () =>
			{
				TextBox text = FormHost.ControlField<TextBox>(dialog, "txtValue");
				if (text.Text == "")
					text.Text = "Test";
			});
		}

		internal static bool PickProgram(Form dialog, string name)
		{
			return FormHost.Confirm<frmSelectProgram>(dialog, () => Pick(dialog, "trePrograms", name));
		}

		internal static bool PickSpell(Form dialog, string name)
		{
			return FormHost.Confirm<frmSelectSpell>(dialog, () => Pick(dialog, "treSpells", name));
		}

		// A health spell: a combat spell needs more choices.
		internal static bool DesignSpell(Form dialog, string name)
		{
			return FormHost.Confirm<frmCreateSpell>(dialog, () =>
			{
				FormHost.ControlField<TextBox>(dialog, "txtName").Text = name;
				FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = "Health";
			});
		}

		internal static void Pick(Form dialog, string tree, string tag)
		{
			FormHost.ControlField<TreeView>(dialog, tree).SelectedNode = Node(dialog, tree, tag);
		}

		internal static TreeNode Node(Form form, string tree, string tag)
		{
			return FormHost.Nodes(FormHost.ControlField<TreeView>(form, tree).Nodes)
				.Single(node => Convert.ToString(node.Tag) == tag);
		}

		// Sorted: a purchase sorts its tree.
		private static string[] Trees(Control control)
		{
			return FormHost.Nodes(control)
				.Select(node => string.Join("|", node.TreeView.Name, node.Level, node.Tag, node.Text, node.Checked))
				.OrderBy(line => line, StringComparer.Ordinal).ToArray();
		}

		internal static void UndoLastExpense(Form form, Character character)
		{
			UndoExpense(form, character.ExpenseEntries.Last());
		}

		internal static void UndoExpense(Form form, ExpenseLogEntry entry)
		{
			((frmCareer)form).PopulateExpenseList();
			ExpenseListTests.VisibleList(form, "lst" + entry.Type).Items.Cast<ListViewItem>()
				.Single(item => item.SubItems[3].Text == entry.InternalId).Selected = true;
			FormHost.Click(form, "tsUndo" + entry.Type + "Expense_Click");
		}

		private static SkillControl[] Skills(Form form)
		{
			return FormHost.ControlField<Panel>(form, "panActiveSkills").Controls
				.OfType<SkillControl>().ToArray();
		}

		private static int Rating(Form form, string name, string specialization)
		{
			return Skills(form).Single(skill => skill.SkillName == name
				&& (specialization == "" || skill.SkillSpec == specialization)).SkillRating;
		}

		internal static string[] QualityNames(Character character)
		{
			return character.Qualities.Select(quality => quality.Name).ToArray();
		}

		internal static bool IsGradeBonus(Improvement improvement)
		{
			return improvement.ImproveSource == Improvement.ImprovementSource.Initiation
				|| improvement.ImproveSource == Improvement.ImprovementSource.Submersion;
		}

		internal static int Grade(Character character)
		{
			return character.MAGEnabled ? character.InitiateGrade : character.SubmersionGrade;
		}

		internal static int Maximum(Character character)
		{
			return character.MAGEnabled ? character.MAG.TotalMaximum : character.RES.TotalMaximum;
		}

		internal static string[] Improvements(Character character)
		{
			return character.Improvements.Select(improvement => string.Join("|",
					improvement.ImproveSource, improvement.SourceName, improvement.ImproveType,
					improvement.ImprovedName, improvement.Value, improvement.Rating,
					improvement.Minimum, improvement.Maximum, improvement.Augmented,
					improvement.AugmentedMaximum))
				.OrderBy(line => line, StringComparer.Ordinal).ToArray();
		}
	}
}
