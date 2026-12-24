using System;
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
		private const string Magician = @"Another Rainy Night\Thomas McAllister.chum";
		// Two echoes at grade 2: the next one costs karma.
		private const string Technomancer =
			@"Horizon Adventures\Columbian Subterfuge\Nahimana Three-Fires.chum";
		private const int Karma = 200;
		private const string Ungrouped = "Perception";
		private const string Exotic = "Exotic Melee Weapon";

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
				Character character = FormHost.ControlField<Character>(form, "_objCharacter");
				grade = Grade(character);
				maximum = Maximum(character);
				FormHost.Click(form, "cmdImproveInitiation_Click");
				Assert.Equal(grade + 1, Grade(character));
				Assert.Equal(maximum + 1, Maximum(character));
			}, (form, character) =>
			{
				Assert.Equal(grade, Grade(character));
				Assert.Equal(maximum, Maximum(character));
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
				Character character = FormHost.ControlField<Character>(form, "_objCharacter");
				Assert.Contains(metamagic, character.Metamagics.Select(entry => entry.Name));
			}, (form, character) =>
			{
				Assert.DoesNotContain(metamagic, character.Metamagics.Select(entry => entry.Name));
			}, metamagic);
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
		// - the improvements must be as before the purchase
		private static void Undo(string fixture, Action<Character> prepare, Action<Form> raise,
			Action<Form, Character> check, string chosen = null)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string[] before = Improvements(character);
				raise(form);
				Assert.True(character.Karma < Karma);

				UndoLastExpense(form, character);

				Assert.Equal(Karma, character.Karma);
				Assert.Equal(before, Improvements(character));
				check(form, character);
			}, dialog => chosen != null && FormHost.Confirm<frmSelectMetamagic>(dialog,
				() => FormHost.ControlField<ListBox>(dialog, "lstMetamagic").SelectedValue
					= chosen),
			character =>
			{
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = Karma;
				prepare(character);
			}, new[] { FormHost.IDYES });

			string undo = LanguageManager.Instance.GetString("MessageTitle_UndoExpense");
			Assert.Single(result.DialogTitles, undo);
		}

		internal static void UndoLastExpense(Form form, Character character)
		{
			((frmCareer)form).PopulateExpenseList();
			ExpenseLogEntry entry = character.ExpenseEntries.Last();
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

		private static bool IsGradeBonus(Improvement improvement)
		{
			return improvement.ImproveSource == Improvement.ImprovementSource.Initiation
				|| improvement.ImproveSource == Improvement.ImprovementSource.Submersion;
		}

		private static int Grade(Character character)
		{
			return character.MAGEnabled ? character.InitiateGrade : character.SubmersionGrade;
		}

		private static int Maximum(Character character)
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
