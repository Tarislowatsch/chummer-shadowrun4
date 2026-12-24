using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// The purchase discounts on one gear, without a form.
	[Collection(AppHost.Collection)]
	public class GearDiscountTests
	{
		[Fact]
		public void DoItYourselfHalvesTheCostOnly()
		{
			Gear gear = NewGear("750", "30", "", "", "Extra");

			gear.ApplyPurchaseDiscounts(true, false);

			AssertGear(gear, "375", "30", "", "", "Extra");
		}

		[Fact]
		public void HackedCutsEveryCostToATenth()
		{
			Gear gear = NewGear("100", "30", "60", "200", "");

			gear.ApplyPurchaseDiscounts(false, true);

			AssertGear(gear, "(100) * 0.1", "(30) * 0.1", "(60) * 0.1", "(200) * 0.1", Hacked);
		}

		[Fact]
		public void HackedJoinsAnExtra()
		{
			Gear gear = NewGear("100", "", "", "", "Extra");

			gear.ApplyPurchaseDiscounts(false, true);

			Assert.Equal("Extra, " + Hacked, gear.Extra);
		}

		// An empty cost stays empty: the rating picks another one.
		[Fact]
		public void BothHalveBeforeTheTenth()
		{
			Gear gear = NewGear("100", "", "", "", "");

			gear.ApplyPurchaseDiscounts(true, true);

			AssertGear(gear, "(50) * 0.1", "", "", "", Hacked);
		}

		[Fact]
		public void NeitherChangesNothing()
		{
			Gear gear = NewGear("100", "30", "60", "200", "");

			gear.ApplyPurchaseDiscounts(false, false);

			AssertGear(gear, "100", "30", "60", "200", "");
		}

		private static string Hacked
		{
			get { return KarmaRaiseTests.Title("Label_SelectGear_Hacked"); }
		}

		private static Gear NewGear(string cost, string cost3, string cost6, string cost10,
			string extra)
		{
			Gear gear = new Gear(new Character());
			gear.Cost = cost;
			gear.Cost3 = cost3;
			gear.Cost6 = cost6;
			gear.Cost10 = cost10;
			gear.Extra = extra;
			return gear;
		}

		private static void AssertGear(Gear gear, string cost, string cost3, string cost6, string cost10,
			string extra)
		{
			Assert.Equal(cost, gear.Cost);
			Assert.Equal(cost3, gear.Cost3);
			Assert.Equal(cost6, gear.Cost6);
			Assert.Equal(cost10, gear.Cost10);
			Assert.Equal(extra, gear.Extra);
		}
	}
}
