using System;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - no form here: the mutation job runs this class once per mutant
	// - every handler's own price is in NuyenPurchaseTests
	[Collection(AppHost.Collection)]
	public class NuyenPriceTests
	{
		private const string ItemId = "item";

		[Theory]
		[InlineData(100, "4", 0, 100)]
		[InlineData(100, "4", 10, 110)]
		[InlineData(100, "4", -10, 90)]
		[InlineData(100, "", 10, 110)]
		[InlineData(100, "4R", 0, 300)]
		[InlineData(100, "4F", 0, 500)]
		[InlineData(100, "4R", 10, 330)]
		// Only the last letter counts.
		[InlineData(100, "R4", 0, 100)]
		// - rounded before the factor: 5.5 is 6, not 16.5
		// - a half rounds to the even number: 4.5 is 4
		[InlineData(5, "4R", 10, 18)]
		[InlineData(3, "4", 50, 4)]
		public void APrice(int cost, string avail, int markup, int price)
		{
			Assert.Equal(price, NuyenPurchase.Price(Options(true, true), cost, avail, markup));
		}

		// Each factor has its own house rule.
		[Theory]
		[InlineData(true, false, "4R", 300)]
		[InlineData(true, false, "4F", 100)]
		[InlineData(false, true, "4R", 100)]
		[InlineData(false, true, "4F", 500)]
		public void AFactorOnItsOwn(bool restricted, bool forbidden, string avail, int price)
		{
			Assert.Equal(price, NuyenPurchase.Price(Options(restricted, forbidden), 100, avail));
		}

		// German marks them E and V: the equipment shows its availability translated.
		[Fact]
		public void AGermanAvailability()
		{
			Assert.Equal(new[] { "300", "500", "100" },
				TranslatedLoad.InLanguage<Probe>("de", probe => probe.Prices("4E", "4V", "4R")));
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Prices(params string[] avails)
			{
				return avails.Select(avail =>
					NuyenPurchase.Price(Options(true, true), 100, avail).ToString()).ToArray();
			}
		}

		[Theory]
		[InlineData(100, 100)]
		[InlineData(101, 100)]
		[InlineData(0, 0)]
		public void ABooking(int nuyen, int price)
		{
			Character character = new Character { Nuyen = nuyen };
			DateTime before = DateTime.Now;

			Assert.True(NuyenPurchase.TryBook(character, price, "reason", NuyenExpenseType.AddGear, ItemId, 3));

			Assert.Equal(nuyen - price, character.Nuyen);
			ExpenseLogEntry entry = Expenses.Booked(character, 0, ExpenseType.Nuyen, -price, ItemId);
			Assert.Equal("reason", entry.Reason);
			Assert.InRange(entry.Date, before, DateTime.Now);
			Assert.Equal(NuyenExpenseType.AddGear, entry.Undo.NuyenType);
			Assert.Equal(3, entry.Undo.Qty);
		}

		[Fact]
		public void ARefusal()
		{
			Character character = new Character { Nuyen = 99 };

			Assert.False(NuyenPurchase.TryBook(character, 100, "reason", NuyenExpenseType.AddGear, ItemId));

			Assert.Equal(99, character.Nuyen);
			Assert.Empty(character.ExpenseEntries);
		}

		private static CharacterOptions Options(bool restricted, bool forbidden)
		{
			CharacterOptions options = new Character().Options;
			options.MultiplyRestrictedCost = restricted;
			options.RestrictedCostMultiplier = 3;
			options.MultiplyForbiddenCost = forbidden;
			options.ForbiddenCostMultiplier = 5;
			return options;
		}
	}
}
