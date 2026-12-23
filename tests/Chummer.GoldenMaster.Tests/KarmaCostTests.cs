using System;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - no form here: the mutation job runs this class once per mutant
	// - the prices are those of KarmaRaiseTests, which books them through the form
	[Collection(AppHost.Collection)]
	public class KarmaCostTests
	{
		[Theory]
		[MemberData(nameof(KarmaRaiseTests.AttributeRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AnAttribute(string fixture, string name, KarmaRaiseTests.Setup setup, int price)
		{
			Character character = Load(fixture, c => KarmaRaiseTests.Prepare(c, setup));
			Assert.Equal(price, new KarmaCost(character).Attribute(name));
		}

		// - a base bonus counts towards the value
		// - with the option, MAG stands at its shown value: 8 less an essence loss of 2
		[Theory]
		[InlineData("BOD", KarmaRaiseTests.Setup.None, 3)]
		[InlineData("BOD", KarmaRaiseTests.Setup.BaseBonus, 4)]
		[InlineData("MAG", KarmaRaiseTests.Setup.EssenceLoss, 8)]
		[InlineData("MAG", KarmaRaiseTests.Setup.ShownValue, 6)]
		[InlineData("MAG", KarmaRaiseTests.Setup.ShownValueWithoutLoss, 8)]
		public void AnAttributeValue(string name, KarmaRaiseTests.Setup setup, int value)
		{
			Character character = Load(KarmaRaiseTests.Magician, c => KarmaRaiseTests.Prepare(c, setup));
			Assert.Equal(value, new KarmaCost(character).AttributeValue(name));
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.ActiveSkillRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AnActiveSkill(string fixture, string name, KarmaRaiseTests.Trait trait, int rating, int price)
		{
			Character character = Load(fixture, c => KarmaRaiseTests.Prepare(c, trait, name));
			Skill skill = KarmaRaiseTests.Skill(character, name);
			Assert.Equal(rating, skill.Rating);
			Assert.Equal(price, new KarmaCost(character).Skill(skill));
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.KnowledgeSkillRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AKnowledgeSkill(string name, KarmaRaiseTests.Trait trait, int rating, int price)
		{
			Character character = Load(KarmaRaiseTests.Magician, c => KarmaRaiseTests.Prepare(c, trait, name));
			Skill skill = KarmaRaiseTests.Skill(character, name);
			Assert.Equal(rating, skill.Rating);
			Assert.Equal(price, new KarmaCost(character).Skill(skill));
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.LinguisticsRaises), MemberType = typeof(KarmaRaiseTests))]
		public void Linguistics(string name, int rating, int price)
		{
			Character character = Load(KarmaRaiseTests.Magician, c => KarmaRaiseTests.PrepareLinguistics(c, name));
			Skill skill = KarmaRaiseTests.Skill(character, name);
			Assert.Equal(rating, skill.Rating);
			Assert.Equal(price, new KarmaCost(character).Skill(skill));
		}

		[Fact]
		public void ASpecialization()
		{
			Character character = Load(KarmaRaiseTests.Magician, c => { });
			Assert.Equal(KarmaRaiseTests.SpecializationRate, new KarmaCost(character).Specialization());
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.SkillGroupRaises), MemberType = typeof(KarmaRaiseTests))]
		public void ASkillGroup(string fixture, string name, int rating, int price)
		{
			Character character = Load(fixture, c => { });
			Assert.Equal(rating, KarmaRaiseTests.Group(character, name).Rating);
			Assert.Equal(price, KarmaCost.SkillGroup(character.Options, rating));
		}

		private static Character Load(string fixture, Action<Character> prepare)
		{
			Character character = Fixtures.Load(fixture, new RecordingMugshotStore());
			KarmaRaiseTests.SetRates(character.Options);
			prepare(character);
			return character;
		}
	}
}
