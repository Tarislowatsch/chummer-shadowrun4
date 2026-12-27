using System;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No form here: the mutation job runs this class once per mutant.
	[Collection(AppHost.Collection)]
	public class CareerStartTests
	{
		// The multiplier decides, a lifestyle without one gives nothing.
		[Theory]
		[InlineData("", 500, "0D6 + 0 x 0")]
		[InlineData("4/0", 500, "0D6 + 0 x 0")]
		[InlineData("4/100 3/500 5/200", 0, "3D6 + 0 x 500")]
		[InlineData("3/50", 99, "3D6 + 0 x 50")]
		[InlineData("3/50", 100, "3D6 + 1 x 50")]
		[InlineData("3/50", 5000, "3D6 + 9 x 50")]
		[InlineData("3/50", -50, "3D6 + -1 x 50")]
		[InlineData("3/50", -5000, "3D6 + -50 x 50")]
		public void TheBestLifestyleAndTheRestGiveTheRoll(string lifestyles, int nuyen, string expected)
		{
			Character character = new Character();
			foreach (string[] lifestyle in lifestyles.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
				.Select(entry => entry.Split('/')))
				character.Lifestyles.Add(new Lifestyle(character)
					{ Dice = int.Parse(lifestyle[0]), Multiplier = int.Parse(lifestyle[1]) });

			CareerStart start = new CareerStart(character, nuyen);

			Assert.Equal(expected, start.Dice + "D6 + " + start.Bonus + " x " + start.Multiplier);
		}

		[Theory]
		[InlineData(CharacterBuildMethod.Karma, 6, true)]
		[InlineData(CharacterBuildMethod.Karma, 5, false)]
		[InlineData(CharacterBuildMethod.BP, 6, false)]
		public void OnlyKarmaAboveTheCarryoverIsLost(CharacterBuildMethod method, int left, bool lost)
		{
			Character character = new Character { BuildMethod = method };
			character.Options.KarmaCarryover = 5;

			Assert.Equal(lost, CareerStart.LosesKarma(character, left));
		}

		[Fact]
		public void OnlyACharacterWithoutALifestyleGetsTheStreet()
		{
			Character character = new Character();

			Lifestyle street = CareerStart.AddStreetLifestyle(character);

			Assert.Equal("Street", street.Name);
			Assert.Same(street, Assert.Single(character.Lifestyles));
			Assert.Null(CareerStart.AddStreetLifestyle(character));
			Assert.Single(character.Lifestyles);
		}

		// Any lifestyle keeps the street away, only the same one keeps another.
		[Fact]
		public void ANamedLifestyleIsAddedOnce()
		{
			Character character = new Character();
			character.Lifestyles.Add(new Lifestyle(character) { Name = "Low" });

			Assert.Null(CareerStart.AddStreetLifestyle(character));
			Lifestyle added = Lifestyle.AddIfMissing(character, "Street");

			Assert.Equal("Street", added.Name);
			Assert.Null(Lifestyle.AddIfMissing(character, "Street"));
			Assert.Equal(new[] { "Low", "Street" }, character.Lifestyles.Select(lifestyle => lifestyle.Name));
		}

		// The rating stays, and a group broken before stays broken.
		[Theory]
		[InlineData(300, 2, false, 300, "2")]
		[InlineData(-1, 3, false, 0, "2 broken")]
		[InlineData(0, 2, true, 0, "2 broken")]
		public void TheCareerStartsWithNuyenAndBrokenGroups(int starting, int rating, bool broken, int nuyen, string group)
		{
			Character character = new Character { Nuyen = 88 };
			SkillGroup stealth = SkillGroupRules.Find(character, "Stealth");
			stealth.Rating = 2;
			stealth.Broken = broken;
			foreach (Skill skill in SkillGroupRules.Members(character, "Stealth"))
				skill.Rating = 2;
			SkillGroupRules.Members(character, "Stealth").Last().Rating = rating;
			SkillGroupRules.Members(character, "Athletics").First().Rating = 5;

			CareerStart.Begin(character, starting);

			Assert.Equal(nuyen + ", " + group, character.Nuyen + ", " + stealth.Rating + (stealth.Broken ? " broken" : ""));
		}
	}
}
