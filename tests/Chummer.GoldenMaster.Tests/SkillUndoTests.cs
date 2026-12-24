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
			Assert.Contains(KarmaRaiseTests.Title("Message_UndoBrokenSkillGroup").Replace("{0}", Group), result.DialogTexts.Last());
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
				AddNamesake(character, "Older");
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

		// - an emptied specialization is a purchase too: its undo brings the old one back
		// - the specialized namesake is not taken for it
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void AnEmptiedSpecializationComesBack(bool namesake)
		{
			Run(KarmaRaiseTests.Magician, character =>
			{
				KarmaRaiseTests.Skill(character, "Chemistry").Specialization = "Old";
				if (namesake)
					AddNamesake(character, "Older");
			}, (form, character) =>
			{
				string before = Chemistry(character);
				KarmaRaiseTests.Specialize(KarmaRaiseTests.Active(form, "Chemistry"), "");
				Assert.True(character.Karma < Karma);
				Assert.NotEqual(before, Chemistry(character));

				KarmaUndoTests.UndoLastExpense(form, character);

				Assert.Equal(before, Chemistry(character));
				Assert.Equal(Karma, character.Karma);
			});
		}

		// - the member's raise made the group whole, then the group was raised
		// - undone first, it would break the group for good: no purchase would be left to explain the break
		[Fact]
		public void AMemberRaiseStaysWhileALaterGroupRaiseDoes()
		{
			string[] members = { "Banishing", "Binding", "Summoning" };
			FormHost.Result result = Run(KarmaRaiseTests.Magician, character =>
			{
				character.Options.AllowSkillRegrouping = true;
				foreach (string member in members)
					KarmaRaiseTests.Skill(character, member).Rating = member == "Binding" ? 3 : 4;
			}, (form, character) =>
			{
				Func<string> ratings = () => string.Join(" ", members.Select(member => KarmaRaiseTests.Skill(character, member).Rating))
					+ " " + KarmaRaiseTests.Group(character, "Conjuring").Rating + KarmaRaiseTests.Group(character, "Conjuring").Broken;
				string before = ratings();
				FormHost.Click(KarmaRaiseTests.Active(form, "Binding"), "cmdImproveSkill_Click");
				ExpenseLogEntry first = character.ExpenseEntries.Last();
				first.Date = first.Date.AddMinutes(-1);
				Assert.Equal("4 4 4 4False", ratings());
				FormHost.Click(KarmaRaiseTests.GroupControl(form, "Conjuring"), "cmdImproveSkill_Click");
				ExpenseLogEntry second = character.ExpenseEntries.Last();
				int karma = character.Karma;

				KarmaUndoTests.UndoExpense(form, first);

				Assert.Equal("5 5 5 5False", ratings());
				Assert.Equal(karma, character.Karma);
				Assert.Contains(first, character.ExpenseEntries);

				KarmaUndoTests.UndoExpense(form, second);
				KarmaUndoTests.UndoExpense(form, first);

				Assert.Equal(before, ratings());
				Assert.Equal(Karma, character.Karma);
			});
			Assert.Equal(3, result.DialogTitles.Count(title => title == KarmaRaiseTests.Title("MessageTitle_UndoExpense")));
			Assert.Single(result.DialogTexts, text => text.Contains(
				KarmaRaiseTests.Title("Message_UndoRaisedSkillGroup").Replace("{0}", "Conjuring")));
		}

		// The first raise binds the skills to their group: they are shown as grouped then.
		[Fact]
		public void TheFirstGroupRaiseGraysItsSkills()
		{
			Run(KarmaRaiseTests.Technomancer, character =>
				SkillGroupRules.Restore(character, KarmaRaiseTests.Group(character, Group), 0), (form, character) =>
			{
				Label shown = FormHost.ControlField<Label>(KarmaRaiseTests.Active(form, Member), "lblSkillRating");
				Assert.True(shown.Enabled);

				FormHost.Click(KarmaRaiseTests.GroupControl(form, Group), "cmdImproveSkill_Click");

				Assert.False(shown.Enabled);
			});
		}

		[Fact]
		public void ADeclinedUndoChangesNothing()
		{
			Run(KarmaRaiseTests.Technomancer, character => { }, (form, character) =>
			{
				ExpenseLogEntry raise = RaiseGroup(form, character);
				int karma = character.Karma;

				KarmaUndoTests.UndoExpense(form, raise);

				Assert.Equal(karma, character.Karma);
				Assert.Contains(raise, character.ExpenseEntries);
				Assert.Equal(4, KarmaRaiseTests.Group(character, Group).Rating);
			}, FormHost.IDNO);
		}

		// Losing the trait frees its groups, but not a broken one.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void ABrokenGroupStaysDisabledWithoutTheTrait(bool broken)
		{
			Run(KarmaRaiseTests.Technomancer, character =>
			{
				if (broken)
					SkillGroupRules.Break(character, Group);
			}, (form, character) =>
			{
				character.Uneducated = true;
				Assert.False(KarmaRaiseTests.GroupControl(form, Group).IsEnabled);

				character.Uneducated = false;

				SkillGroupControl group = KarmaRaiseTests.GroupControl(form, Group);
				Assert.Equal(!broken, group.IsEnabled);
				Assert.Equal(!broken, FormHost.ControlField<Control>(group, "cmdImproveSkill").Enabled);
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

		// - the skills fit: only a purchase in the log can refuse
		// - dates are saved to the second: a purchase of the same one counts as later
		[Theory]
		[InlineData(KarmaExpenseType.ImproveSkill, Member, null, 0, true)]
		[InlineData(KarmaExpenseType.SkillSpec, Member, false, 1, true)]
		[InlineData(KarmaExpenseType.ImproveSkill, Member, true, 1, false)]
		[InlineData(KarmaExpenseType.ImproveSkill, "Perception", null, 1, false)]
		[InlineData(KarmaExpenseType.ImproveAttribute, Member, null, 1, false)]
		public void OnlyAPurchaseInTheGroupBreaksIt(KarmaExpenseType type, string id, bool? knowledge, int minutes, bool refused)
		{
			Character character = Fixtures.Load(KarmaRaiseTests.Technomancer, new RecordingMugshotStore());
			SkillGroup group = KarmaRaiseTests.Group(character, Group);
			SkillGroupRules.Restore(character, group, 4);
			SkillGroupRules.Break(character, Group);
			ExpenseLogEntry raise = Book(character, KarmaExpenseType.ImproveSkillGroup, Group, 0);
			Book(character, type, id, minutes).Undo.Knowledge = knowledge;
			Book(character, KarmaExpenseType.ManualAdd, "", 1).Undo = null;

			Assert.Equal(refused ? group : null, KarmaUndo.BrokenSince(character, raise));
		}

		// A whole group goes down by its own rating, even with a skill that would not regroup.
		[Fact]
		public void AWholeGroupNeedsNoFittingSkills()
		{
			Character character = Fixtures.Load(KarmaRaiseTests.Technomancer, new RecordingMugshotStore());
			SkillGroup group = KarmaRaiseTests.Group(character, Group);
			SkillGroupRules.Restore(character, group, 4);
			KarmaRaiseTests.Skill(character, Member).Specialization = "Old";
			ExpenseLogEntry raise = Book(character, KarmaExpenseType.ImproveSkillGroup, Group, 0);

			Assert.Null(KarmaUndo.BrokenSince(character, raise));
			KarmaUndo.TakeBack(character, new ImprovementManager(character), raise);

			Assert.Equal(3, group.Rating);
			Assert.Equal(3, KarmaRaiseTests.Skill(character, Member).Rating);
		}

		// - an old entry does not say which skill of the name it means
		// - the active one goes first, unless it has nothing to take back
		[Theory]
		[InlineData(KarmaExpenseType.ImproveSkill, null, 3, "", "Old", "False|2| True|2|Old")]
		[InlineData(KarmaExpenseType.ImproveSkill, null, 0, "", "Old", "False|0| True|1|Old")]
		[InlineData(KarmaExpenseType.ImproveSkill, true, 3, "", "Old", "False|3| True|1|Old")]
		[InlineData(KarmaExpenseType.ImproveSkill, false, 0, "", "Old", "False|0| True|2|Old")]
		[InlineData(KarmaExpenseType.SkillSpec, null, 3, "New", "Old", "False|3|Before True|2|Old")]
		[InlineData(KarmaExpenseType.SkillSpec, null, 3, "", "Old", "False|3| True|2|Before")]
		[InlineData(KarmaExpenseType.SkillSpec, null, 3, "", "", "False|3|Before True|2|")]
		[InlineData(KarmaExpenseType.SkillSpec, false, 3, "", "Old", "False|3|Before True|2|Old")]
		[InlineData(KarmaExpenseType.SkillSpec, true, 3, "New", "Old", "False|3|New True|2|Before")]
		[InlineData(KarmaExpenseType.SkillSpec, true, 3, "New", "", "False|3|New True|2|Before")]
		public void AnEntryFindsItsSkill(KarmaExpenseType type, bool? knowledge, int active, string specialization, string namesake, string expected)
		{
			Character character = Fixtures.Load(KarmaRaiseTests.Magician, new RecordingMugshotStore());
			Skill skill = KarmaRaiseTests.Skill(character, "Chemistry");
			skill.Rating = active;
			skill.Specialization = specialization;
			// The knowledge skill comes first: the order of the list must not decide.
			AddNamesake(character, namesake);
			character.Skills.Reverse();
			ExpenseLogEntry entry = Book(character, type, "Chemistry", 0);
			entry.Undo.Extra = "Before";
			entry.Undo.Knowledge = knowledge;

			KarmaUndo.TakeBack(character, new ImprovementManager(character), Reloaded(entry));

			Assert.Equal(expected, string.Join(" ", Chemistry(character).Split(' ').OrderBy(line => line)));
		}

		// - the first purchase is one of a member, the raise of its group is booked at the given minute
		// - on a broken group the raise is stuck if its skills do not fit and no later purchase explains it
		[Theory]
		[InlineData(KarmaExpenseType.ImproveSkill, Member, 1, false, false, true)]
		[InlineData(KarmaExpenseType.SkillSpec, Member, 1, false, false, true)]
		[InlineData(KarmaExpenseType.ImproveSkill, Member, 0, false, false, false)]
		[InlineData(KarmaExpenseType.ImproveSkill, Member, -1, false, false, false)]
		[InlineData(KarmaExpenseType.ImproveSkill, "Perception", 1, false, false, false)]
		[InlineData(KarmaExpenseType.ImproveAttribute, Member, 1, false, false, false)]
		[InlineData(KarmaExpenseType.ImproveSkill, Member, 1, true, false, false)]
		[InlineData(KarmaExpenseType.ImproveSkill, Member, 1, true, true, true)]
		public void OnlyALaterGroupRaiseRefuses(KarmaExpenseType type, string id, int minutes, bool broken, bool purchaseAfter, bool refused)
		{
			Character character = Fixtures.Load(KarmaRaiseTests.Technomancer, new RecordingMugshotStore());
			SkillGroup group = KarmaRaiseTests.Group(character, Group);
			SkillGroupRules.Restore(character, group, 4);
			if (broken)
			{
				SkillGroupRules.Break(character, Group);
				KarmaRaiseTests.Skill(character, Member).Rating = 5;
			}
			ExpenseLogEntry purchase = Book(character, type, id, 0);
			Book(character, KarmaExpenseType.ImproveSkillGroup, Group, minutes);
			Book(character, KarmaExpenseType.ImproveSkillGroup, "Athletics", 1);
			if (purchaseAfter)
				Book(character, KarmaExpenseType.ImproveSkill, Member, 2);

			Assert.Equal(refused ? group : null, KarmaUndo.RaisedSince(character, purchase));
		}

		// Saved only where it says something: other entries stay as they were.
		[Theory]
		[InlineData(true, "True")]
		[InlineData(false, "False")]
		[InlineData(null, null)]
		public void TheKnowledgeMarkIsSavedWhereItIsSet(bool? knowledge, string expected)
		{
			XmlElement saved = Saved(new ExpenseUndo { Knowledge = knowledge });
			Assert.Equal(expected, saved["knowledge"] == null ? null : saved["knowledge"].InnerText);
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

		private static void AddNamesake(Character character, string specialization)
		{
			character.Skills.Add(new Skill(character)
			{
				Name = "Chemistry", KnowledgeSkill = true, SkillCategory = "Academic", Attribute = "LOG",
				Rating = 2, Specialization = specialization,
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

		private static FormHost.Result Run(string fixture, Action<Character> prepare, Action<Form, Character> act,
			int answer = FormHost.IDYES)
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
			}, new[] { answer, FormHost.IDOK });
		}

		private static ExpenseLogEntry RaiseGroup(Form form, Character character)
		{
			FormHost.Click(KarmaRaiseTests.GroupControl(form, Group), "cmdImproveSkill_Click");
			Assert.Equal(4, KarmaRaiseTests.Group(character, Group).Rating);
			Assert.Equal("4", Text(KarmaRaiseTests.Active(form, Member), "lblSkillRating"));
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
			Assert.Equal("0", Text(KarmaRaiseTests.GroupControl(form, Group), "lblGroupRating"));
			Assert.False(KarmaRaiseTests.GroupControl(form, Group).IsEnabled);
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
