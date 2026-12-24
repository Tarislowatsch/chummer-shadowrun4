using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Undoing a skill or skill group raise in career mode.
	[Collection(AppHost.Collection)]
	public class SkillUndoTests
	{
		private const string Group = "Electronics";
		private const string Member = "Computer";
		private const int Karma = 500;

		public enum Break { Raise, Specialization }

		// - the group raise is part of what the member was raised from
		// - printing sorts the log: the later purchase then comes first
		[Theory]
		[InlineData(Break.Raise, false)]
		[InlineData(Break.Raise, true)]
		[InlineData(Break.Specialization, false)]
		public void AGroupRaiseStaysWhileItsBreakDoes(Break by, bool sorted)
		{
			FormHost.Result result = Run(KarmaRaiseTests.Technomancer, character => { }, (form, character) =>
			{
				ExpenseLogEntry raise = RaiseGroup(form, character);
				BreakGroup(form, by);
				if (sorted)
					character.ExpenseEntries.Sort(ExpenseLogEntry.CompareDate);
				int karma = character.Karma;
				string before = Members(character);

				KarmaUndoTests.UndoExpense(form, raise);

				Assert.Equal(karma, character.Karma);
				Assert.Contains(raise, character.ExpenseEntries);
				Assert.Equal(before, Members(character));
				Assert.True(KarmaRaiseTests.Group(character, Group).Broken);
			});
			Assert.Contains(Group, result.DialogTexts.Last());
			Assert.DoesNotContain(KarmaRaiseTests.Title("Message_UndoExpense"), result.DialogTexts.Last());
		}

		// Without the regrouping option the group is still marked as broken then.
		[Theory]
		[InlineData(Break.Raise, false)]
		[InlineData(Break.Raise, true)]
		[InlineData(Break.Specialization, false)]
		public void AGroupRaiseIsUndoneOnceItsBreakIs(Break by, bool regroup)
		{
			Run(KarmaRaiseTests.Technomancer, character => character.Options.AllowSkillRegrouping = regroup, (form, character) =>
			{
				string before = Members(character);
				ExpenseLogEntry raise = RaiseGroup(form, character);
				BreakGroup(form, by);
				KarmaUndoTests.UndoLastExpense(form, character);
				Assert.Equal(!regroup, KarmaRaiseTests.Group(character, Group).Broken);

				KarmaUndoTests.UndoExpense(form, raise);

				Assert.Equal(Karma, character.Karma);
				Assert.DoesNotContain(raise, character.ExpenseEntries);
				Assert.Equal(before, Members(character));
				Assert.False(KarmaRaiseTests.Group(character, Group).Broken);
				Assert.Equal(3, KarmaRaiseTests.Group(character, Group).Rating);
				Assert.Equal("3", Text(KarmaRaiseTests.GroupControl(form, Group), "lblGroupRating"));
				Assert.Equal("3", Text(KarmaRaiseTests.Active(form, Member), "lblSkillRating"));
				Assert.True(KarmaRaiseTests.GroupControl(form, Group).IsEnabled);
			});
		}

		// Chemistry is both an active and a knowledge skill in the data.
		[Theory]
		[InlineData(true, false, 3)]
		[InlineData(true, false, 0)]
		[InlineData(true, true, 3)]
		[InlineData(false, false, 3)]
		[InlineData(false, true, 3)]
		public void ANamesakeKeepsItsRating(bool knowledge, bool specialize, int active)
		{
			Run(KarmaRaiseTests.Magician, character =>
			{
				Skill skill = KarmaRaiseTests.Skill(character, "Chemistry");
				skill.Rating = active;
				skill.Specialization = "Old";
				character.Skills.Add(new Skill(character)
				{
					Name = "Chemistry", KnowledgeSkill = true, SkillCategory = "Academic", Attribute = "LOG",
					Rating = 2, Specialization = "Older",
				});
			}, (form, character) =>
			{
				string before = Chemistry(character);
				SkillControl raised = knowledge
					? KarmaRaiseTests.Knowledge(form, "Chemistry") : KarmaRaiseTests.Active(form, "Chemistry");
				if (specialize)
					KarmaRaiseTests.Specialize(raised, "New");
				else
					FormHost.Click(raised, "cmdImproveSkill_Click");
				Assert.NotEqual(before, Chemistry(character));

				KarmaUndoTests.UndoLastExpense(form, character);

				Assert.Equal(before, Chemistry(character));
				Assert.Equal(Karma, character.Karma);
				Assert.Equal(raised.SkillRating.ToString(), Text(raised, "lblSkillRating"));
				Assert.Equal(raised.SkillSpec, FormHost.ControlField<ComboBox>(raised, "cboSpec").Text);
			});
		}

		// - no purchase in the log explains the break: the skills themselves decide
		// - a purchase before the group raise is no reason to refuse
		[Theory]
		[InlineData(4, 4, false, false, false)]
		[InlineData(4, 5, false, false, true)]
		[InlineData(4, 4, true, false, true)]
		[InlineData(4, 4, false, true, false)]
		[InlineData(0, 0, false, false, false)]
		public void OnlyAStandingBreakRefuses(int rating, int member, bool purchaseAfter, bool purchaseBefore, bool refused)
		{
			Character character = Fixtures.Load(KarmaRaiseTests.Technomancer, new RecordingMugshotStore());
			SkillGroup group = KarmaRaiseTests.Group(character, Group);
			SkillGroupRules.Restore(character, group, rating);
			SkillGroupRules.Break(character, Group);
			KarmaRaiseTests.Skill(character, Member).Rating = member;
			ExpenseLogEntry raise = Book(character, KarmaExpenseType.ImproveSkillGroup, Group, 0);
			if (purchaseAfter)
				Book(character, KarmaExpenseType.ImproveSkill, Member, 1);
			if (purchaseBefore)
				Book(character, KarmaExpenseType.ImproveSkill, Member, -1);

			Assert.Equal(refused ? group : null, KarmaUndo.BrokenSince(character, raise));
			if (refused)
				return;
			KarmaUndo.TakeBack(character, new ImprovementManager(character), raise);

			Assert.Equal(rating == 0, group.Broken);
			Assert.Equal(Math.Max(rating - 1, 0), group.Rating);
			Assert.All(SkillGroupRules.Members(character, Group), skill =>
			{
				Assert.Equal(Math.Max(rating - 1, 0), skill.Rating);
				Assert.Equal(rating > 0, skill.IsGrouped);
			});
		}

		// - an old entry does not say which skill of the name it means
		// - the active one goes first, unless it has nothing to take back
		[Theory]
		[InlineData(KarmaExpenseType.ImproveSkill, false, 3, "", "False|2| True|2|Old")]
		[InlineData(KarmaExpenseType.ImproveSkill, false, 0, "", "False|0| True|1|Old")]
		[InlineData(KarmaExpenseType.ImproveSkill, true, 3, "", "False|3| True|1|Old")]
		[InlineData(KarmaExpenseType.SkillSpec, false, 3, "New", "False|3|Before True|2|Old")]
		[InlineData(KarmaExpenseType.SkillSpec, false, 3, "", "False|3| True|2|Before")]
		[InlineData(KarmaExpenseType.SkillSpec, true, 3, "New", "False|3|New True|2|Before")]
		public void AnEntryFindsItsSkill(KarmaExpenseType type, bool knowledge, int active, string specialization, string expected)
		{
			Character character = Fixtures.Load(KarmaRaiseTests.Magician, new RecordingMugshotStore());
			Skill skill = KarmaRaiseTests.Skill(character, "Chemistry");
			skill.Rating = active;
			skill.Specialization = specialization;
			// The knowledge skill comes first: the order of the list must not decide.
			character.Skills.Insert(0, new Skill(character)
				{ Name = "Chemistry", KnowledgeSkill = true, Attribute = "LOG", Rating = 2, Specialization = "Old" });
			ExpenseLogEntry entry = Book(character, type, "Chemistry", 0);
			entry.Undo.Extra = "Before";
			entry.Undo.Knowledge = knowledge;

			KarmaUndo.TakeBack(character, new ImprovementManager(character), Reloaded(entry));

			Assert.Equal(expected, string.Join(" ", Chemistry(character).Split(' ').OrderBy(line => line)));
		}

		// Saved only where it says something: other entries stay as they were.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void TheKnowledgeMarkIsSavedWhereItIsSet(bool knowledge)
		{
			ExpenseUndo undo = new ExpenseUndo { Knowledge = knowledge };
			Assert.Equal(knowledge, Saved(undo)["knowledge"] != null);
		}

		// - a knowledge skill is free to be called anything, also Exotic
		// - an exotic active skill is told apart by its specialization
		[Theory]
		[InlineData(true, "Exotic Animals")]
		[InlineData(false, "Exotic Animals (Cats)")]
		public void OnlyAnActiveSkillIsExotic(bool knowledge, string expected)
		{
			Skill skill = new Skill(null) { Name = "Exotic Animals", KnowledgeSkill = knowledge, Specialization = "Cats" };
			Assert.Equal(expected, KarmaUndo.SkillId(skill));
		}

		// A whole group can be disabled for another reason than its break, such as a trait.
		[Fact]
		public void ARaiseLeavesOtherGroupsDisabled()
		{
			Run(KarmaRaiseTests.Technomancer, character => { }, (form, character) =>
			{
				KarmaRaiseTests.GroupControl(form, Group).IsEnabled = false;

				FormHost.Click(KarmaRaiseTests.Active(form, "Perception"), "cmdImproveSkill_Click");

				Assert.False(KarmaRaiseTests.GroupControl(form, Group).IsEnabled);
			});
		}

		// In creation the group's spinner sets its skills.
		[Fact]
		public void InCreationTheSkillsFollowTheirGroup()
		{
			FormHost.Shared.OpenChecked(DeleteButtonTests.TechnomancerInCreation, (form, character) =>
			{
				NumericUpDown spinner = FormHost.ControlField<NumericUpDown>(KarmaRaiseTests.GroupControl(form, Group), "nudSkill");
				foreach (int rating in new[] { 2, 3, 0 })
				{
					spinner.Value = rating;
					Assert.All(SkillGroupRules.Members(character, Group), skill =>
					{
						Assert.Equal(rating, skill.Rating);
						Assert.Equal(rating > 0, skill.IsGrouped);
						SkillControl shown = KarmaRaiseTests.Active(form, skill.Name);
						Assert.Equal(rating, FormHost.ControlField<NumericUpDown>(shown, "nudSkill").Value);
						Assert.Equal(rating == 0, FormHost.ControlField<NumericUpDown>(shown, "nudSkill").Enabled);
					});
				}
			});
		}

		private static ExpenseLogEntry Book(Character character, KarmaExpenseType type, string id, int minutes)
		{
			ExpenseLogEntry entry = new ExpenseLogEntry();
			entry.Create(-1, "", ExpenseType.Karma, new DateTime(2080, 1, 1).AddMinutes(minutes));
			entry.Undo = new ExpenseUndo();
			entry.Undo.CreateKarma(type, id);
			character.ExpenseEntries.Add(entry);
			return entry;
		}

		private static ExpenseLogEntry Reloaded(ExpenseLogEntry entry)
		{
			ExpenseUndo undo = new ExpenseUndo();
			undo.Load(Saved(entry.Undo));
			entry.Undo = undo;
			return entry;
		}

		private static XmlElement Saved(ExpenseUndo undo)
		{
			using (MemoryStream stream = new MemoryStream())
			{
				XmlTextWriter writer = new XmlTextWriter(stream, Encoding.UTF8);
				undo.Save(writer);
				writer.Flush();
				stream.Position = 0;
				XmlDocument document = new XmlDocument();
				document.Load(stream);
				return document.DocumentElement;
			}
		}

		private static FormHost.Result Run(string fixture, Action<Character> prepare, Action<Form, Character> act)
		{
			return FormHost.Shared.OpenChecked(fixture, act, dialog => false, character =>
			{
				KarmaRaiseTests.Prepare(character, KarmaRaiseTests.Setup.None);
				character.Options.ConfirmKarmaExpense = false;
				character.Options.AllowSkillRegrouping = false;
				character.Karma = Karma;
				foreach (SkillGroup group in character.SkillGroups.Where(group => group.Name == Group && group.Rating > 0))
					SkillGroupRules.Restore(character, group, 3);
				prepare(character);
			}, new[] { FormHost.IDYES, FormHost.IDOK });
		}

		private static ExpenseLogEntry RaiseGroup(Form form, Character character)
		{
			FormHost.Click(KarmaRaiseTests.GroupControl(form, Group), "cmdImproveSkill_Click");
			Assert.Equal(4, KarmaRaiseTests.Group(character, Group).Rating);
			return character.ExpenseEntries.Last();
		}

		private static void BreakGroup(Form form, Break by)
		{
			SkillControl member = KarmaRaiseTests.Active(form, Member);
			if (by == Break.Raise)
			{
				FormHost.Click(member, "cmdImproveSkill_Click");
				Assert.Equal(5, member.SkillRating);
			}
			else
				KarmaRaiseTests.Specialize(member, "Astral");
		}

		private static string Members(Character character)
		{
			return string.Join(" ", character.Skills.Where(skill => skill.SkillGroup == Group)
				.Select(skill => skill.Name + skill.Rating + skill.Specialization + skill.IsGrouped));
		}

		private static string Chemistry(Character character)
		{
			return string.Join(" ", character.Skills.Where(skill => skill.Name == "Chemistry")
				.Select(skill => skill.KnowledgeSkill + "|" + skill.Rating + "|" + skill.Specialization));
		}

		private static string Text(Control control, string label)
		{
			return FormHost.ControlField<Label>(control, label).Text;
		}
	}
}
