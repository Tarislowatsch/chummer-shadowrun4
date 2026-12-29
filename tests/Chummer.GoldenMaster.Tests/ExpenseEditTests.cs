using System;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Changing an entry of the Karma or Nuyen list afterwards.
	[Collection(AppHost.Collection)]
	public class ExpenseEditTests
	{
		private const int Balance = 100;
		private static readonly DateTime Booked = new DateTime(2080, 1, 1, 12, 0, 0);
		private static readonly DateTime Moved = new DateTime(2080, 2, 3, 4, 5, 0);

		[Theory]
		[InlineData(ExpenseType.Karma, "ManualAdd", 5, 8)]
		[InlineData(ExpenseType.Karma, "ManualSubtract", -5, -9)]
		[InlineData(ExpenseType.Nuyen, "ManualAdd", 5, 2)]
		[InlineData(ExpenseType.Nuyen, "ManualSubtract", -5, 3)]
		public void AManualEntryChangesTheBalance(ExpenseType type, string kind, int amount, int changed)
		{
			AssertEdited(type, kind, amount, changed, changed);
		}

		// The field is locked: a value set past the lock is ignored.
		[Theory]
		[InlineData(ExpenseType.Karma, "AddSpell")]
		[InlineData(ExpenseType.Nuyen, "AddGear")]
		public void APurchaseKeepsItsAmount(ExpenseType type, string kind)
		{
			AssertEdited(type, kind, -5, -2, -5);
		}

		private static void AssertEdited(ExpenseType type, string kind, int amount, int entered, int kept)
		{
			FormHost.Result result = Edit(type, Undo(type, kind), amount, dialog => FormHost.Confirm<frmExpense>(dialog, () =>
			{
				NumericUpDown field = FormHost.ControlField<NumericUpDown>(dialog, "nudAmount");
				TextBox reason = FormHost.ControlField<TextBox>(dialog, "txtDescription");
				DateTimePicker date = FormHost.ControlField<DateTimePicker>(dialog, "datDate");
				Assert.Equal(amount, field.Value);
				Assert.Equal(kind.StartsWith("Manual"), field.Enabled);
				Assert.Equal("old", reason.Text);
				Assert.Equal(Booked, date.Value);
				Assert.True(FormHost.ControlField<CheckBox>(dialog, "chkRefund").Checked);
				field.Value = entered;
				reason.Text = "new";
				date.Value = Moved;
			}), (form, character, entry) =>
			{
				Assert.Equal(kept, entry.Amount);
				Assert.Equal("new", entry.Reason);
				Assert.Equal(Moved, entry.Date);
				Assert.True(entry.Refund);
				Assert.Equal(Balance + (type == ExpenseType.Karma ? kept - amount : 0), character.Karma);
				Assert.Equal(Balance + (type == ExpenseType.Nuyen ? kept - amount : 0), character.Nuyen);
				Assert.Equal(character.Karma.ToString(), Shown(form, "tssKarma"));
				Assert.Equal(character.Nuyen + "\u00a5", Shown(form, "tssNuyen"));
				Assert.Equal("new", ExpenseListTests.VisibleList(form, "lst" + type).Items[0].SubItems[2].Text);
				Assert.True(FormHost.IsDirty(form));
			});
			Assert.Equal(new[] { KarmaRaiseTests.Title("Title_Expense_" + type) }, result.DialogTitles);
		}

		[Theory]
		[InlineData(ExpenseType.Karma)]
		[InlineData(ExpenseType.Nuyen)]
		public void ACancelledChangeLeavesTheEntry(ExpenseType type)
		{
			FormHost.Result result = Edit(type, Undo(type, "ManualAdd"), 5, dialog => FormHost.Confirm<frmExpense>(dialog, () =>
			{
				FormHost.ControlField<NumericUpDown>(dialog, "nudAmount").Value = 8;
				FormHost.ControlField<TextBox>(dialog, "txtDescription").Text = "new";
			}, "cmdCancel_Click"), AssertUnchanged);
			Assert.Single(result.DialogTitles);
		}

		// No dialog opens for such an entry.
		[Theory]
		[InlineData(ExpenseType.Karma)]
		[InlineData(ExpenseType.Nuyen)]
		public void AnEntryWithoutUndoCannotBeChanged(ExpenseType type)
		{
			Edit(type, null, 5, null, AssertUnchanged);
		}

		[Theory]
		[InlineData(ExpenseType.Karma, "cmdKarmaEdit_Click")]
		[InlineData(ExpenseType.Karma, "tsUndoKarmaExpense_Click")]
		[InlineData(ExpenseType.Nuyen, "cmdNuyenEdit_Click")]
		[InlineData(ExpenseType.Nuyen, "tsUndoNuyenExpense_Click")]
		public void WithoutASelectionNothingOpens(ExpenseType type, string handler)
		{
			Open(type, Undo(type, "ManualAdd"), 5, null, (form, character, entry) =>
			{
				FormHost.Click(form, handler);
				AssertUnchanged(form, character, entry);
			});
		}

		// - without a form: the domain itself keeps the amount of a purchase
		// - the undo type of the other currency does not count
		[Theory]
		[InlineData(ExpenseType.Karma, KarmaExpenseType.ManualAdd, NuyenExpenseType.AddGear, true)]
		[InlineData(ExpenseType.Karma, KarmaExpenseType.ManualSubtract, NuyenExpenseType.AddGear, true)]
		[InlineData(ExpenseType.Karma, KarmaExpenseType.AddSpell, NuyenExpenseType.ManualAdd, false)]
		[InlineData(ExpenseType.Karma, KarmaExpenseType.AddSpell, NuyenExpenseType.ManualSubtract, false)]
		[InlineData(ExpenseType.Nuyen, KarmaExpenseType.AddSpell, NuyenExpenseType.ManualAdd, true)]
		[InlineData(ExpenseType.Nuyen, KarmaExpenseType.AddSpell, NuyenExpenseType.ManualSubtract, true)]
		[InlineData(ExpenseType.Nuyen, KarmaExpenseType.ManualAdd, NuyenExpenseType.AddGear, false)]
		[InlineData(ExpenseType.Nuyen, KarmaExpenseType.ManualSubtract, NuyenExpenseType.AddGear, false)]
		public void OnlyAManualEntryOfItsOwnCurrencyMovesTheBalance(ExpenseType type, KarmaExpenseType karma,
			NuyenExpenseType nuyen, bool manual)
		{
			AssertDomainEdit(type, new ExpenseUndo { KarmaType = karma, NuyenType = nuyen }, manual);
		}

		[Theory]
		[InlineData(ExpenseType.Karma)]
		[InlineData(ExpenseType.Nuyen)]
		public void WithoutUndoTheDomainKeepsTheAmount(ExpenseType type)
		{
			AssertDomainEdit(type, null, false);
		}

		private static void AssertDomainEdit(ExpenseType type, ExpenseUndo undo, bool manual)
		{
			Character character = new Character { Karma = Balance, Nuyen = Balance };
			ExpenseLogEntry entry = Expenses.Book(character, type, 5, "old", Booked, undo);

			entry.Edit(character, 8, "new", Moved);

			Assert.Equal(manual, entry.IsManual);
			Assert.Equal(manual ? 8 : 5, entry.Amount);
			Assert.Equal("new", entry.Reason);
			Assert.Equal(Moved, entry.Date);
			Assert.Equal(Balance + (manual && type == ExpenseType.Karma ? 3 : 0), character.Karma);
			Assert.Equal(Balance + (manual && type == ExpenseType.Nuyen ? 3 : 0), character.Nuyen);
		}

		private static void AssertUnchanged(Form form, Character character, ExpenseLogEntry entry)
		{
			Assert.Equal(5, entry.Amount);
			Assert.Equal("old", entry.Reason);
			Assert.Equal(Booked, entry.Date);
			Assert.Equal(Balance, character.Karma);
			Assert.Equal(Balance, character.Nuyen);
			Assert.False(FormHost.IsDirty(form));
		}

		private static FormHost.Result Edit(ExpenseType type, ExpenseUndo undo, int amount, Func<Form, bool> answer,
			Action<Form, Character, ExpenseLogEntry> check)
		{
			return Open(type, undo, amount, answer, (form, character, entry) =>
			{
				Expenses.Select(form, entry);
				FormHost.Click(form, "cmd" + type + "Edit_Click");
				check(form, character, entry);
			});
		}

		// Another entry before and after it: only the selected one may change.
		private static FormHost.Result Open(ExpenseType type, ExpenseUndo undo, int amount, Func<Form, bool> answer,
			Action<Form, Character, ExpenseLogEntry> act)
		{
			ExpenseLogEntry entry = null;
			ExpenseLogEntry[] others = null;
			return FormHost.Shared.OpenChecked(ExpenseListTests.Career, (form, character) =>
			{
				FormHost.SetClean(form);
				act(form, character, entry);
				Assert.All(others, other => Assert.Equal("other", other.Reason));
			}, answer, character =>
			{
				character.ExpenseEntries.Clear();
				character.Karma = Balance;
				character.Nuyen = Balance;
				ExpenseLogEntry before = Other(character, type);
				entry = Expenses.Book(character, type, amount, "old", Booked, undo);
				entry.Refund = true;
				others = new[] { before, Other(character, type) };
			});
		}

		private static ExpenseLogEntry Other(Character character, ExpenseType type)
		{
			return Expenses.Book(character, type, 1, "other", Booked.AddDays(-1), Undo(type, "ManualAdd"));
		}

		private static ExpenseUndo Undo(ExpenseType type, string kind)
		{
			ExpenseUndo undo = new ExpenseUndo();
			if (type == ExpenseType.Nuyen)
				undo.CreateNuyen((NuyenExpenseType)Enum.Parse(typeof(NuyenExpenseType), kind), "");
			else
				undo.CreateKarma((KarmaExpenseType)Enum.Parse(typeof(KarmaExpenseType), kind), "");
			return undo;
		}

		private static string Shown(Form form, string label)
		{
			return FormHost.ControlField<ToolStripStatusLabel>(form, label).Text;
		}
	}
}
