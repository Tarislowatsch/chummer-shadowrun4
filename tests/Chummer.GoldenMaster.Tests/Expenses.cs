using System;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	internal static class Expenses
	{
		// - exactly one entry more, and it is the last
		// - a null object id means the entry has no undo
		internal static ExpenseLogEntry Booked(Character character, int entries, ExpenseType type, int amount,
			string objectId)
		{
			Assert.Equal(entries + 1, character.ExpenseEntries.Count);
			ExpenseLogEntry entry = character.ExpenseEntries.Last();
			Assert.Equal(amount, entry.Amount);
			Assert.Equal(type, entry.Type);
			if (objectId == null)
				Assert.Null(entry.Undo);
			else
			{
				Assert.NotNull(entry.Undo);
				Assert.Equal(objectId, entry.Undo.ObjectId);
			}
			return entry;
		}

		// A null undo means a purchase that cannot be undone.
		internal static ExpenseLogEntry Book(Character character, ExpenseType type, int amount, string reason,
			DateTime date, ExpenseUndo undo)
		{
			ExpenseLogEntry entry = new ExpenseLogEntry();
			entry.Create(amount, reason, type, date);
			entry.Undo = undo;
			character.ExpenseEntries.Add(entry);
			return entry;
		}

		internal static ExpenseUndo Undo(KarmaExpenseType type, string objectId)
		{
			ExpenseUndo undo = new ExpenseUndo();
			undo.CreateKarma(type, objectId);
			return undo;
		}

		internal static ExpenseUndo Undo(NuyenExpenseType type, string objectId, int qty = 0)
		{
			ExpenseUndo undo = new ExpenseUndo();
			undo.CreateNuyen(type, objectId, qty);
			return undo;
		}

		// For test data that names the type of either currency.
		internal static ExpenseUndo Undo(ExpenseType type, string kind, string objectId = "", int qty = 0)
		{
			return type == ExpenseType.Nuyen
				? Undo((NuyenExpenseType)Enum.Parse(typeof(NuyenExpenseType), kind), objectId, qty)
				: Undo((KarmaExpenseType)Enum.Parse(typeof(KarmaExpenseType), kind), objectId);
		}

		internal static void Enter(Form dialog, int amount, string reason)
		{
			FormHost.ControlField<NumericUpDown>(dialog, "nudAmount").Value = amount;
			FormHost.ControlField<TextBox>(dialog, "txtDescription").Text = reason;
		}

		internal static void Select(Form form, ExpenseLogEntry entry)
		{
			((frmCareer)form).PopulateExpenseList();
			ExpenseListTests.VisibleList(form, "lst" + entry.Type).Items.Cast<ListViewItem>()
				.Single(item => item.SubItems[3].Text == entry.InternalId).Selected = true;
		}

		internal static void UndoLastExpense(Form form, Character character)
		{
			UndoExpense(form, character.ExpenseEntries.Last());
		}

		internal static void UndoExpense(Form form, ExpenseLogEntry entry)
		{
			Expenses.Select(form, entry);
			FormHost.Click(form, "tsUndo" + entry.Type + "Expense_Click");
		}
	}
}
