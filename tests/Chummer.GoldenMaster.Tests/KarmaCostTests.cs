using System;
using System.IO;
using System.Xml;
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
		public void AnAttribute(string fixture, string name, KarmaRaiseTests.Setup setup, int next, int price)
		{
			Character character = Load(fixture, c => KarmaRaiseTests.Prepare(c, setup));
			KarmaCost cost = new KarmaCost(character);
			Assert.Equal(next - 1, cost.AttributeValue(name));
			Assert.Equal(price, cost.Attribute(name));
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
			Assert.Equal(KarmaRaiseTests.SpecializationRate, KarmaCost.Specialization(character.Options));
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.SkillGroupRaises), MemberType = typeof(KarmaRaiseTests))]
		public void ASkillGroup(string fixture, string name, int rating, int price)
		{
			Character character = Load(fixture, c => { });
			Assert.Equal(rating, KarmaRaiseTests.Group(character, name).Rating);
			Assert.Equal(price, KarmaCost.SkillGroup(character.Options, rating));
		}

		// - Uneducated doubles a technical active skill's printed bp
		// - a knowledge skill keeps its printed bp: the print prices it like an active one
		[Theory]
		[InlineData("Chemistry", true)]
		[InlineData("Anatomy", false)]
		public void UneducatedInThePrintedBp(string name, bool doubled)
		{
			int plain = PrintedBp(Load(KarmaRaiseTests.Magician, c => { }), name);
			int uneducated = PrintedBp(Load(KarmaRaiseTests.Magician, c => c.Uneducated = true), name);
			Assert.True(plain > 0);
			Assert.Equal(doubled ? 2 * plain : plain, uneducated);
		}

		private static int PrintedBp(Character character, string name)
		{
			using (StringWriter text = new StringWriter())
			{
				KarmaRaiseTests.Skill(character, name).Print(new XmlTextWriter(text));
				XmlDocument print = new XmlDocument();
				print.LoadXml(text.ToString());
				return int.Parse(print.SelectSingleNode("//bp").InnerText);
			}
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
