using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CreationEditorTests
	{
		// - all attributes 1 to 6 at 1, 40 of the 80 BP may go into attributes
		// - the result reads: value, BP for primary attributes, limits
		[Theory]
		[InlineData("AGI", 4, "4 30 ")]
		[InlineData("AGI", 5, "5 40 ")]
		[InlineData("AGI", 6, "5 40 AttributePoints")]
		[InlineData("AGI", 99, "5 40 AttributeBounds, AttributePoints")]
		[InlineData("AGI", 1, "1 0 ")]
		[InlineData("AGI", 0, "1 0 AttributeBounds")]
		[InlineData("EDG", 6, "6 0 ")]
		[InlineData("EDG", 7, "6 0 AttributeBounds")]
		public void ReturnsEveryLimitOfAChange(string name, int wanted, string expected)
		{
			Assert.Equal(expected, Change(NewCharacter(), name, wanted));
		}

		[Theory]
		[InlineData("Fault Sprite", "BOD", 2, "1 0 AttributeLocked")]
		[InlineData("Fault Sprite", "WIL", 2, "1 0 AttributeLocked")]
		[InlineData("Fault Sprite", "LOG", 2, "2 10 ")]
		[InlineData("Metasapient A.I.", "AGI", 2, "1 0 AttributeLocked")]
		[InlineData("Metasapient A.I.", "WIL", 2, "2 10 ")]
		[InlineData("Human", "BOD", 2, "2 10 ")]
		[InlineData("Human", "MAG", 2, "1 0 AttributeLocked")]
		[InlineData("Human", "RES", 2, "1 0 AttributeLocked")]
		public void ALockedAttributeCannotRise(string metatype, string name, int wanted, string expected)
		{
			Character character = NewCharacter();
			character.Metatype = metatype;

			Assert.Equal(expected, Change(character, name, wanted));
		}

		[Fact]
		public void OnlyTheEnabledSpecialAttributeRises()
		{
			Character character = NewCharacter();
			character.MAGEnabled = true;
			Assert.Equal("3 0 ", Change(character, "MAG", 3));
			Assert.Equal("1 0 AttributeLocked", Change(character, "RES", 3));

			character = NewCharacter();
			character.RESEnabled = true;
			Assert.Equal("1 0 AttributeLocked", Change(character, "MAG", 3));
			Assert.Equal("3 0 ", Change(character, "RES", 3));
		}

		[Theory]
		[InlineData(3, "3 0 ")]
		[InlineData(2, "2 0 ")]
		[InlineData(1, "1 0 ")]
		public void ALockedAttributeCanFall(int wanted, string expected)
		{
			Character character = NewCharacter();
			character.MAG.Value = 3;

			Assert.Equal(expected, Change(character, "MAG", wanted));
		}

		[Fact]
		public void TheMaximaOfAFreeSpiritFollowMagic()
		{
			Character character = NewCharacter();
			character.Metatype = "Free Spirit";
			character.MAGEnabled = true;
			character.MAG.Value = 6;
			character.BOD.Value = 5;

			Assert.Equal("4 45 ", Change(character, "MAG", 4));
			Assert.Equal("4 4", character.BOD.MetatypeMaximum + " " + character.BOD.Value);
		}

		[Fact]
		public void TheDependentValuesFollow()
		{
			Character character = NewCharacter();

			Change(character, "INT", 4);

			Assert.Equal(15, character.KnowledgeSkillPoints);
		}

		// - INT 4 stands above its new maximum of 3, and 20 BP allow 10 for attributes
		// - AGI meets the same limit itself: the user hears of it once
		[Theory]
		[InlineData("EDG", "2 10 AttributePoints")]
		[InlineData("AGI", "1 10 AttributePoints")]
		public void ReturnsTheLimitOfAnAttributeThatFollows(string name, string expected)
		{
			Character character = NewCharacter();
			character.BuildPoints = 20;
			character.INT.Value = 4;
			new ImprovementManager(character).CreateImprovement("INT", Improvement.ImprovementSource.Custom, "probe",
				Improvement.ImprovementType.Attribute, "", 0, 1, 0, -3);

			Assert.Equal(expected, Change(character, name, 2));
			Assert.Equal(2, character.INT.Value);
		}

		private static string Change(Character character, string name, int wanted)
		{
			var limits = new CreationEditor(character).ChangeAttribute(name, wanted);
			int points = new BuildPointCalculator(character).PrimaryAttributeBP();
			return character.GetAttribute(name).Value + " " + points + " " + string.Join(", ", limits);
		}

		private static Character NewCharacter()
		{
			Character character = new Character
			{
				BuildMethod = CharacterBuildMethod.BP,
				BuildPoints = 80,
				Metatype = "Human",
			};
			foreach (string name in BuildPointCalculator.PrimaryAttributes
				.Concat(BuildPointCalculator.SpecialAttributes))
			{
				character.GetAttribute(name).AssignLimits("1", "6", "9");
				character.GetAttribute(name).Value = 1;
			}
			character.ESS.AssignLimits("0", "6", "6");
			return character;
		}
	}
}
