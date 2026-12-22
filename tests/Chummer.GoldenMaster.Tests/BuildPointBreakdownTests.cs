using System.Linq;
using System.Reflection;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class BuildPointBreakdownTests
	{
		private static readonly string[] NotSpent = { "Budget", "Metatype", "NotRefunded", "FreestyleMinimum", "FreeKnowledgeSkillPointsLeft" };

		internal static PropertyInfo[] Items()
		{
			return typeof(BuildPointBreakdown).GetProperties()
				.Where(property => property.CanWrite && !NotSpent.Contains(property.Name)).ToArray();
		}

		// An item missing from the sum would silently give its points back.
		[Fact]
		public void EveryItemCountsOnceAsSpent()
		{
			PropertyInfo[] items = Items();

			Assert.Equal(17, items.Length);
			Assert.All(items, item =>
			{
				BuildPointBreakdown points = new BuildPointBreakdown { Budget = 400 };
				item.SetValue(points, 7);
				Assert.Equal(7, points.Spent);
				Assert.Equal(393, points.Remaining);
			});
		}

		[Fact]
		public void MetatypeAndLostPointsLowerOnlyTheRest()
		{
			BuildPointBreakdown points = new BuildPointBreakdown
			{
				Budget = 400, Metatype = 30, NegativeQualities = -50, NotRefunded = 15,
			};

			Assert.Equal(-50, points.Spent);
			Assert.Equal(405, points.Remaining);
		}
	}
}
