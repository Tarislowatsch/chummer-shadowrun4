using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.KarmaRaiseTests;

namespace Chummer.GoldenMaster.Tests
{
	// Grades, metamagics, foci and groups for karma in career mode.
	[Collection(AppHost.Collection)]
	public class MagicKarmaTests
	{
		// None of these is a default or a rate of KarmaRaiseTests.
		private const int MetamagicRate = 29;
		private const int JoinRate = 31;
		private const int LeaveRate = 37;
		internal const int GradeRate = 41;
		private const int PowerFocusRate = 43;
		private const int SustainingFocusRate = 47;

		// - a group and an ordeal take off 20 % each, rounded up
		// - the tooltip names the price before the raise, after it and after its undo
		[Theory]
		[InlineData(Magician, 0, false, false, 51, 92)]
		[InlineData(Magician, 1, true, false, 74, 107)]
		[InlineData(Magician, 1, false, true, 74, 107)]
		[InlineData(Magician, 4, true, true, 129, 154)]
		[InlineData(Technomancer, 0, false, false, 51, 92)]
		[InlineData(Technomancer, 1, true, false, 74, 107)]
		[InlineData(Technomancer, 1, false, true, 74, 107)]
		[InlineData(Technomancer, 4, true, true, 129, 154)]
		public void AGradeRaise(string fixture, int grade, bool group, bool ordeal, int price, int nextPrice)
		{
			string kind = fixture == Magician ? "InitiateGrade" : "SubmersionGrade";
			foreach (Outcome outcome in Enum.GetValues(typeof(Outcome)))
			{
				Form form = null;
				FormHost.Result result = Spend(fixture, outcome, price, character => SetGrade(character, grade), opened =>
				{
					form = opened;
					FormHost.ControlField<CheckBox>(form, "chkInitiationGroup").Checked = group;
					FormHost.ControlField<CheckBox>(form, "chkInitiationOrdeal").Checked = ordeal;
					Assert.Equal(Text("Tip_Improve" + kind, grade + 1, price), KarmaTooltipTests.Tooltip(form, "cmdImproveInitiation"));
					FormHost.Click(form, "cmdImproveInitiation_Click");
				}, character =>
				{
					Assert.Equal(grade + 1, KarmaUndoTests.Grade(character));
					InitiationGrade added = character.InitiationGrades.Last();
					Assert.Equal((grade + 1, group, ordeal, fixture == Technomancer),
						(added.Grade, added.Group, added.Ordeal, added.Technomancer));
					Assert.Equal(Title("String_Expense" + kind) + " " + grade + " -> " + (grade + 1), character.ExpenseEntries.Last().Reason);
					Assert.Equal(Text("Tip_Improve" + kind, grade + 2, nextPrice), KarmaTooltipTests.Tooltip(form, "cmdImproveInitiation"));
				}, character =>
				{
					Assert.Equal(grade, KarmaUndoTests.Grade(character));
					Assert.Equal(Text("Tip_Improve" + kind, grade + 1, price), KarmaTooltipTests.Tooltip(form, "cmdImproveInitiation"));
				},
				KarmaExpenseType.ImproveInitiateGrade, character => character.InitiationGrades.Last().InternalId);
				if (outcome != Outcome.NotEnoughKarma)
					AssertAsked(result, Text("Message_ConfirmKarmaExpense", Title("String_" + kind), grade + 1, price));
			}
		}

		// With an attribute of 2, the second grade is the last.
		[Theory]
		[InlineData(Magician, "CannotIncreaseInitiateGrade")]
		[InlineData(Technomancer, "CannotIncreaseSubmersionGrade")]
		public void AGradeEndsAtTheAttribute(string fixture, string message)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				FormHost.Click(form, "cmdImproveInitiation_Click");
				Assert.Equal(2, KarmaUndoTests.Grade(character));
				int karma = character.Karma;

				FormHost.Click(form, "cmdImproveInitiation_Click");

				Assert.Equal(2, KarmaUndoTests.Grade(character));
				Assert.Equal(karma, character.Karma);
			}, dialog => false, character =>
			{
				Weaken(character);
				SetGrade(character, 1);
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 100;
			});

			Assert.Equal(new[] { Title("MessageTitle_" + message) }, result.DialogTitles);
			AssertAsked(result, Title("Message_" + message));
		}

		public enum Purchase { Free, NotEnoughKarma, Declined, Cancelled, Paid }

		[Theory]
		[InlineData(Magician, "Metamagic", "Quickening")]
		[InlineData(Technomancer, "Echo", "System Upgrade")]
		public void AMetamagic(string fixture, string kind, string name)
		{
			string question = Title("MessageTitle_Additional" + kind);
			string choice = Title(kind == "Echo" ? "Title_SelectMetamagic_Echo" : "Title_SelectMetamagic");
			foreach (Purchase purchase in Enum.GetValues(typeof(Purchase)))
			{
				bool added = purchase == Purchase.Free || purchase == Purchase.Paid;
				int karma = purchase == Purchase.NotEnoughKarma ? MetamagicRate - 1 : MetamagicRate;
				FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
				{
					int entries = character.ExpenseEntries.Count, known = character.Metamagics.Count;

					FormHost.Click(form, "cmdAddMetamagic_Click");

					Assert.Equal(known + (added ? 1 : 0), character.Metamagics.Count);
					if (added)
						Assert.Equal(name, character.Metamagics.Last().Name);
					if (purchase != Purchase.Paid)
					{
						Assert.Equal(karma, character.Karma);
						Assert.Equal(entries, character.ExpenseEntries.Count);
						return;
					}
					Assert.Equal(0, character.Karma);
					ExpenseLogEntry entry = Expenses.Booked(character, entries, ExpenseType.Karma, -MetamagicRate,
						character.Metamagics.Last().InternalId);
					Assert.Equal(KarmaExpenseType.AddMetamagic, entry.Undo.KarmaType);
					Assert.Equal(Title("String_ExpenseLearn" + kind) + " " + name, entry.Reason);
				}, dialog => added && Learn(dialog, name), character =>
				{
					SetGrade(character, 1);
					AddMetamagics(character, purchase == Purchase.Free ? 0 : 1);
					character.Options.KarmaMetamagic = MetamagicRate;
					character.Karma = karma;
				}, purchase == Purchase.Declined ? null : new[] { FormHost.IDYES, FormHost.IDCANCEL, FormHost.IDOK });

				Assert.Equal(purchase == Purchase.Free ? new[] { choice }
					: purchase == Purchase.Declined ? new[] { question }
					: purchase == Purchase.NotEnoughKarma ? new[] { question, Title("MessageTitle_NotEnoughKarma") }
					: new[] { question, choice }, result.DialogTitles);
				if (purchase != Purchase.Free)
					AssertAsked(result, Text("Message_Additional" + kind, MetamagicRate));
			}
		}

		// Every grade brings a free one, whatever was paid for before.
		[Theory]
		[InlineData(Magician, "Quickening", "Masking")]
		[InlineData(Technomancer, "System Upgrade", "Blur")]
		public void APaidMetamagicLeavesTheNextFreeOne(string fixture, string paid, string next)
		{
			string name = paid;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				FormHost.Click(form, "cmdAddMetamagic_Click");
				Assert.True(character.Metamagics.Last().PaidWithKarma);
				FormHost.Click(form, "cmdImproveInitiation_Click");
				Assert.Equal(2, KarmaUndoTests.Grade(character));
				int karma = character.Karma;
				name = next;

				FormHost.Click(form, "cmdAddMetamagic_Click");

				Assert.Equal(next, character.Metamagics.Last().Name);
				Assert.False(character.Metamagics.Last().PaidWithKarma);
				Assert.Equal(karma, character.Karma);
			}, dialog => Learn(dialog, name), character =>
			{
				SetGrade(character, 1);
				AddMetamagics(character, 1);
				character.Options.ConfirmKarmaExpense = false;
				character.Options.KarmaMetamagic = MetamagicRate;
				character.Karma = 200;
			}, new[] { FormHost.IDYES });
		}

		private static readonly string[] FocusNames =
		{
			"Symbolic Link Focus", "Sustaining Focus", "Counterspelling Focus", "Banishing Focus", "Binding Focus", "Weapon Focus",
			"Spellcasting Focus", "Summoning Focus", "Anchoring Focus", "Centering Focus", "Masking Focus", "Shielding Focus",
			"Power Focus", "Divining Focus", "Dowsing Focus", "Infusion Focus",
		};

		// - every kind has a rate of its own, an unknown one costs its force
		// - what stands in parentheses does not count
		[Fact]
		public void EveryKindOfFocusHasItsPrice()
		{
			Dictionary<Gear, int> prices = new Dictionary<Gear, int>();
			FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				foreach (KeyValuePair<Gear, int> price in prices)
				{
					int entries = character.ExpenseEntries.Count;
					FocusNode(form, price.Key.InternalId).Checked = true;
					Expenses.Booked(character, entries, ExpenseType.Karma, -price.Value, price.Key.InternalId);
				}
			}, dialog => false, character =>
			{
				ClearFoci(character);
				character.MAG.MetatypeMaximum = 60;
				character.MAG.Value = 60;
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 1000;
				for (int i = 0; i < FocusNames.Length; i++)
				{
					typeof(CharacterOptions).GetProperty("Karma" + FocusNames[i].Replace(" ", "")).SetValue(character.Options, i + 2);
					prices.Add(AddFocus(character, FocusNames[i], ""), 2 * (i + 2));
					prices.Add(AddFocus(character, FocusNames[i] + " (Combat)", "Air"), 2 * (i + 2));
				}
				prices.Add(AddFocus(character, "Homemade Focus", ""), 2);
			});
			Assert.Equal(33, prices.Count);
		}

		[Fact]
		public void AFocus()
		{
			foreach (Outcome outcome in Enum.GetValues(typeof(Outcome)))
			{
				Gear focus = null;
				Bind(Magician, outcome, 3 * PowerFocusRate, () => "Power Focus", character =>
				{
					ClearFoci(character);
					focus = KarmaUndoTests.AddFocus(character, 3);
				}, () => focus.InternalId, () => focus.Bonded);
			}
		}

		// Two sustaining foci of force 3 and 2, bound as one.
		[Fact]
		public void AStackedFocus()
		{
			foreach (Outcome outcome in Enum.GetValues(typeof(Outcome)))
			{
				StackedFocus stack = null;
				Bind(KarmaUndoTests.Stacked, outcome, 5 * SustainingFocusRate, () => Title("String_StackedFocus") + " " + stack.Name,
					character => stack = character.StackedFoci.Single(), () => stack.InternalId, () => stack.Bonded);
			}
		}

		// - MAG 2 bonds two foci, with a force of 10 together
		// - the stacked focus of the fixture has force 5 and stands at the given place
		[Theory]
		[InlineData(new[] { 6, 4 }, -1, null)]
		[InlineData(new[] { 6, 5 }, -1, "Message_FocusMaximumForce")]
		[InlineData(new[] { 1, 1, 1 }, -1, "Message_FocusMaximumNumber")]
		[InlineData(new[] { 5 }, 0, null)]
		[InlineData(new[] { 6 }, 0, "Message_FocusMaximumForce")]
		[InlineData(new[] { 6 }, 1, "Message_FocusMaximumForce")]
		[InlineData(new[] { 1, 1 }, 0, "Message_FocusMaximumNumber")]
		public void MagLimitsTheBondedFoci(int[] forces, int stackAt, string refusal)
		{
			List<string> ids = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(KarmaUndoTests.Stacked, (form, character) =>
			{
				foreach (string id in ids)
					FocusNode(form, id).Checked = true;
				Assert.Equal(ids.Select(id => refusal == null || id != ids.Last()), ids.Select(id => FocusNode(form, id).Checked));
				Assert.Equal(refusal == null ? ids.Count : ids.Count - 1,
					character.Foci.Count + character.StackedFoci.Count(stack => stack.Bonded));
			}, dialog => false, character =>
			{
				Weaken(character);
				ClearFoci(character);
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 1000;
				ids = forces.Select(force => KarmaUndoTests.AddFocus(character, force).InternalId).ToList();
				if (stackAt >= 0)
					ids.Insert(stackAt, character.StackedFoci.Single().InternalId);
			});

			Assert.Equal(refusal == null ? 0 : 1, result.DialogTexts.Length);
			if (refusal != null)
				Assert.Contains(Title(refusal), result.DialogTexts.Single());
		}

		// - using up a focus leaves its entry in the list
		// - a bonded one must not stop the next, one never bonded stays unchecked
		[Fact]
		public void AFocusThatIsGone()
		{
			Gear bonded = null, unbonded = null, next = null;
			FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				FocusNode(form, bonded.InternalId).Checked = true;
				foreach (Gear focus in new[] { bonded, unbonded })
				{
					KarmaUndoTests.Pick(form, "treGear", focus.InternalId);
					FormHost.Click(form, "cmdGearReduceQty_Click");
					Assert.DoesNotContain(focus, character.Gear);
				}

				FocusNode(form, next.InternalId).Checked = true;
				Assert.True(next.Bonded);
				int karma = character.Karma;

				FocusNode(form, unbonded.InternalId).Checked = true;
				Assert.False(FocusNode(form, unbonded.InternalId).Checked);
				Assert.Equal(karma, character.Karma);
			}, dialog => false, character =>
			{
				ClearFoci(character);
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 1000;
				bonded = KarmaUndoTests.AddFocus(character);
				unbonded = KarmaUndoTests.AddFocus(character);
				next = KarmaUndoTests.AddFocus(character);
			}, new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData(true, JoinRate, KarmaExpenseType.JoinGroup)]
		[InlineData(false, LeaveRate, KarmaExpenseType.LeaveGroup)]
		public void AGroup(bool join, int price, KarmaExpenseType type)
		{
			foreach (Outcome outcome in Enum.GetValues(typeof(Outcome)))
			{
				CheckBox member = null;
				ToolStripStatusLabel karma = null;
				FormHost.Result result = Spend(Magician, outcome, price, character =>
				{
					SetGroupRates(character);
					character.GroupMember = !join;
				}, form =>
				{
					member = FormHost.ControlField<CheckBox>(form, "chkJoinGroup");
					karma = FormHost.ControlField<ToolStripStatusLabel>(form, "tssKarma");
					member.Checked = join;
				}, character =>
				{
					Assert.Equal(join, character.GroupMember);
					Assert.Equal("0", karma.Text);
					Assert.Equal(Title("String_Expense" + type), character.ExpenseEntries.Last().Reason);
				}, character =>
				{
					Assert.Equal(!join, character.GroupMember);
					Assert.Equal(!join, member.Checked);

					// A refusal must not leave the box dead.
					character.Options.ConfirmKarmaExpense = false;
					character.Karma = price;
					member.Checked = join;
					Assert.Equal(join, character.GroupMember);
				}, type, character => "");
				if (outcome != Outcome.NotEnoughKarma)
					AssertAsked(result, Text("Message_ConfirmKarmaExpense" + type, price));
			}
		}

		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void ANetworkIsFree(bool join)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Technomancer, (form, character) =>
			{
				int entries = character.ExpenseEntries.Count;
				FormHost.ControlField<CheckBox>(form, "chkJoinGroup").Checked = join;
				Assert.Equal(join, character.GroupMember);
				Assert.Equal(0, character.Karma);
				Assert.Equal(entries, character.ExpenseEntries.Count);
			}, dialog => false, character =>
			{
				SetGroupRates(character);
				character.GroupMember = !join;
				character.Karma = 0;
			});

			Assert.Empty(result.DialogTitles);
		}

		private static void Bind(string fixture, Outcome outcome, int price, Func<string> shown, Action<Character> prepare,
			Func<string> id, Func<bool> bonded)
		{
			Form form = null;
			FormHost.Result result = Spend(fixture, outcome, price, character =>
			{
				character.Options.KarmaPowerFocus = PowerFocusRate;
				character.Options.KarmaSustainingFocus = SustainingFocusRate;
				prepare(character);
			}, opened =>
			{
				form = opened;
				FocusNode(form, id()).Checked = true;
			}, character =>
			{
				Assert.True(bonded());
				Assert.True(FocusNode(form, id()).Checked);
				Assert.Equal(Title("String_ExpenseBound") + " " + shown(), character.ExpenseEntries.Last().Reason);
			}, character =>
			{
				Assert.False(bonded());
				Assert.False(FocusNode(form, id()).Checked);
			}, KarmaExpenseType.BindFocus, character => id());
			if (outcome != Outcome.NotEnoughKarma)
				AssertAsked(result, Text("Message_ConfirmKarmaExpenseFocus", price, shown()));
		}

		private static void SetGrade(Character character, int grade)
		{
			bool magic = character.MAGEnabled;
			character.Options.KarmaInitiation = GradeRate;
			character.InitiationGrades.Clear();
			for (int i = 1; i <= grade; i++)
			{
				InitiationGrade earlier = new InitiationGrade(character);
				earlier.Create(i, !magic, false, false);
				character.InitiationGrades.Add(earlier);
			}
			character.InitiateGrade = magic ? grade : 0;
			character.SubmersionGrade = magic ? 0 : grade;
			new ImprovementManager(character).FollowGrade(magic);
		}

		// - MAG or RES of 2, by its value alone
		// - spirits above the new limit would be reported on opening
		internal static void Weaken(Character character)
		{
			character.Improvements.Clear();
			character.Spirits.Clear();
			Attribute attribute = character.GetAttribute(character.MAGEnabled ? "MAG" : "RES");
			attribute.MetatypeMinimum = 1;
			attribute.MetatypeMaximum = 6;
			attribute.Value = 2;
		}

		internal static void AddMetamagics(Character character, int unmarked, int paid = 0)
		{
			character.Metamagics.Clear();
			for (int i = 0; i < unmarked + paid; i++)
				character.Metamagics.Add(new Metamagic(character) { PaidWithKarma = i >= unmarked });
		}

		private static bool Learn(Form dialog, string name)
		{
			return FormHost.Confirm<frmSelectMetamagic>(dialog, () => KarmaUndoTests.Choose(dialog, "lstMetamagic", name));
		}

		private static void SetGroupRates(Character character)
		{
			character.Options.KarmaJoinGroup = JoinRate;
			character.Options.KarmaLeaveGroup = LeaveRate;
		}

		private static void ClearFoci(Character character)
		{
			character.Foci.Clear();
			character.Gear.RemoveAll(gear => gear.Category == "Foci" || gear.Category == "Metamagic Foci");
		}

		private static Gear AddFocus(Character character, string name, string extra)
		{
			Gear focus = new Gear(character) { Name = name, Category = "Foci", Extra = extra, MaxRating = 2, Rating = 2 };
			character.Gear.Add(focus);
			return focus;
		}

		private static TreeNode FocusNode(Form form, string id)
		{
			return KarmaUndoTests.Node(form, "treFoci", id);
		}

		private static string Text(string key, params object[] values)
		{
			return string.Format(Title(key), values);
		}
	}
}
