using System.Linq;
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
	}
}
