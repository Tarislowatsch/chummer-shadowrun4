using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CritterFormulaTests
	{
		// - a form that is no whole number becomes 1
		// - only without a Force may the value be 0
		[Theory]
		[InlineData("F+2", 6, 0, "8")]
		[InlineData("floor(F/2)", 6, 0, "3")]
		[InlineData("F/2", 3, 0, "1")]
		[InlineData("F/2", 3, 2, "3")]
		[InlineData("6+1D6", 5, 0, "11")]
		[InlineData("2D6-1", 12, 0, "11")]
		[InlineData("F", 2, 3, "5")]
		[InlineData("F-3", 3, 0, "1")]
		[InlineData("F", 0, 0, "0")]
		[InlineData("F-3", 0, 0, "0")]
		public void AFormFollowsTheForce(string form, int force, int offset, string expected)
		{
			Assert.Equal(expected, CritterFormula.ExpressionToString(form, force, offset));
		}
	}
}
