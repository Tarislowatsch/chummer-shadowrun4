using System.IO;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class PaidMetamagicLoadTests
	{
		// - the first has its own expense, the second one of another kind, the third none
		// - the fourth was marked in creation, without an expense
		[Fact]
		public void TheExpenseTellsWhichOneWasPaid()
		{
			Character character = Fixtures.Load(KarmaRaiseTests.Magician, new RecordingMugshotStore());
			MagicKarmaTests.AddMetamagics(character, 3, 1);
			character.ExpenseEntries.Clear();
			character.ExpenseEntries.Add(new ExpenseLogEntry());
			character.Karma = 30;
			KarmaPurchase.TryBook(character, 15, "", KarmaExpenseType.BindFocus, character.Metamagics[1].InternalId);
			KarmaPurchase.TryBook(character, 15, "", KarmaExpenseType.AddMetamagic, character.Metamagics[0].InternalId);

			Character loaded = Fixtures.SaveAndLoad(character, Path.Combine(Scratch.Fresh("PaidMetamagicLoad"), "old.chum"));

			Assert.Equal(new[] { true, false, false, true }, loaded.Metamagics.Select(metamagic => metamagic.PaidWithKarma));
		}
	}
}
