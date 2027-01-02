using System.Linq;
using Xunit;
using static Chummer.GoldenMaster.Tests.CritterPowerTests;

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

			MetatypeForm.ChooseCritter(character, "A.I.s", "Metasapient A.I.", 3);

			Assert.Equal("Analyze 4, Armor 3, Browse 3, Command 3, Edit 3, Exploit 3, Homeground 3, Reality Filter 3, Stealth 3",
				string.Join(", ", character.Gear.Select(program => program.Name + " " + program.Rating)));
			Assert.All(character.Gear, program => Assert.Equal(0, program.TotalCost));
		}

		// No critter in the data has gear without a rating or with a choice.
		[Fact]
		public void GrantedGearTakesItsChoiceFromTheEntry()
		{
			Character character = Grant("<gears><gear select=\"Weekends\">Custom Autosoft</gear><gear rating=\"F-2\">Medkit</gear></gears>",
				(added, owner) => Gear.AddGranted(added, owner, 6));

			Assert.Equal(new[] { "Custom Autosoft 0 Weekends", "Medkit 4 " },
				character.Gear.Select(gear => gear.Name + " " + gear.Rating + " " + gear.Extra));
			Assert.All(character.Gear, gear => Assert.Equal(0, gear.TotalCost));
		}
	}
}
