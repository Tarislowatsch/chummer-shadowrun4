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

		internal static void Select(Form form, ExpenseLogEntry entry)
		{
			((frmCareer)form).PopulateExpenseList();
			ExpenseListTests.VisibleList(form, "lst" + entry.Type).Items.Cast<ListViewItem>()
				.Single(item => item.SubItems[3].Text == entry.InternalId).Selected = true;
		}
	}
}
