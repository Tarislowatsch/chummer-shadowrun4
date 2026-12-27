using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class WeaponDamageTests
	{
		[Theory]
		[InlineData("Throwing Weapons", "", 2)]
		[InlineData("Blades", "Throwing Weapons", 2)]
		[InlineData("Blades", "", 0)]
		public void AThrowingBonusAddsToTheStrength(string category, string skill, int added)
		{
			Character character = new Character();
			character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.ThrowSTR, "", "", 2,
				Improvement.ImprovementSource.Quality, "arm", false));
			Weapon weapon = new Weapon(character) { Category = category, UseSkill = skill };
			weapon.Damage = character.STR.TotalValue + added + "P";
			string expected = weapon.CalculatedDamage();

			weapon.Damage = "STRP";

			Assert.Equal(expected, weapon.CalculatedDamage());
		}
	}
}
