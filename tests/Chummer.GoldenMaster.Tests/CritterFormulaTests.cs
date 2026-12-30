using System.Linq;
using System.Windows.Forms;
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

		[Fact]
		public void AnAIComesWithItsPrograms()
		{
			Character character = new Character();
			ProbeObjects.EnableUnwired(character);

			FormHost.Result result = MetatypeForm.Choose(character, "critters.xml", "A.I.s", "Metasapient A.I.", "None",
				form => FormHost.ControlField<NumericUpDown>(form, "nudForce").Value = 3);

			Assert.Null(result.Error);
			Assert.Equal("Analyze 4, Armor 3, Browse 3, Command 3, Edit 3, Exploit 3, Homeground 3, Reality Filter 3, Stealth 3",
				string.Join(", ", character.Gear.Select(program => program.Name + " " + program.Rating)));
			Assert.All(character.Gear, program => Assert.Equal(0, program.TotalCost));
		}
	}
}
