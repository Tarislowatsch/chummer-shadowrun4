using System;
using System.IO;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - no form here: the mutation job runs this class once per mutant
	// - the prices are those of KarmaRaiseTests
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

		// - creation adds up the prices of the grades, the career asks for the next one
		// - 60 % of the last four is a whole number: nothing to round up
		[Theory]
		[InlineData(1, false, false, 51)]
		[InlineData(2, true, false, 74)]
		[InlineData(2, false, true, 74)]
		[InlineData(6, true, true, 154)]
		[InlineData(5, true, true, 129)]
		[InlineData(10, true, true, 252)]
		[InlineData(15, true, true, 375)]
		[InlineData(20, true, true, 498)]
		public void AGrade(int grade, bool group, bool ordeal, int price)
		{
			Character character = new Character();
			character.Options.KarmaInitiation = MagicKarmaTests.GradeRate;
			Assert.Equal(price, KarmaCost.Grade(character.Options, grade, group, ordeal));
			Assert.Equal(price, new InitiationGrade(character) { Grade = grade, Group = group, Ordeal = ordeal }.KarmaCost);
		}

		// Uneducated doubles a technical active skill's printed bp.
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
