using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Xunit;
using static Chummer.GoldenMaster.Tests.Fixtures;

namespace Chummer.GoldenMaster.Tests
{
	// The rules without a form: RedrawEffectTests shows that both forms apply them.
	[Collection(AppHost.Collection)]
	public class DependentValuesTests
	{
		[Theory]
		[InlineData(MagicianInCreation, 0, 0)]
		[InlineData(MagicianInCreation, -1, -1)]
		[InlineData(Bandril, -2, -2)]
		public void EssenceLossLowersTheMaximum(string fixture, int essence, int expected)
		{
			Character character = Updated(fixture, c => Lose(c, essence));

			Assert.Equal(expected, Sum(character, Improvement.ImprovementSource.EssenceLoss, "MAG", e => e.Maximum));
			Assert.Equal(expected, Sum(character, Improvement.ImprovementSource.EssenceLoss, "RES", e => e.Maximum));
		}

		[Theory]
		[InlineData(Bandril, -5, false, 6, 6, true, 0)]
		[InlineData(Bandril, -6, false, 0, 0, false, 5)]
		[InlineData(Bandril, -6, true, 0, 0, false, 5)]
		[InlineData(Technomancer, -7, false, 8, 6, true, 0)]
		[InlineData(Technomancer, -8, false, 0, 0, false, 3)]
		[InlineData(Technomancer, -8, true, 0, 0, false, 3)]
		public void BurnsOutOnceTheLossReachesTheAttribute(
			string fixture, int essence, bool maximumOnly, int value, int maximum, bool enabled, int skills)
		{
			Character character = Load(fixture);
			character.Options.ESSLossReducesMaximumOnly = maximumOnly;
			Lose(character, essence);
			IReadOnlyList<Skill> gained = new DependentValues(character).Update();

			Attribute attribute = fixture == Bandril ? character.MAG : character.RES;
			Assert.Equal(value, attribute.Value);
			Assert.Equal(maximum, attribute.MetatypeMaximum);
			Assert.Equal(enabled, character.MAGEnabled || character.RESEnabled);
			Assert.Equal(enabled, character.MagicianEnabled || character.AdeptEnabled || character.TechnomancerEnabled);
			Assert.Equal(skills, gained.Count);
			Assert.All(gained, skill => Assert.Contains(skill, character.Skills));
			Assert.Empty(new DependentValues(character).Update());
		}

		[Fact]
		public void ABurnedOutSkillKeepsItsRatingUpToTheKnowledgeMaximum()
		{
			Character character = Load(Bandril);
			Skill[] linked = character.Skills.Where(skill => skill.Attribute == "MAG" && skill.Rating > 0).ToArray();
			linked[0].Rating = 7;
			string expected = string.Join(", ", linked.Select(skill => skill.Name + " " + Math.Min(6, skill.Rating)));
			Lose(character, -6);

			IReadOnlyList<Skill> gained = new DependentValues(character).Update();

			Assert.Equal(expected, string.Join(", ", gained.Select(skill => skill.Name + " " + skill.Rating)));
			Assert.All(gained, skill => Assert.True(skill.KnowledgeSkill && skill.AllowDelete));
			Assert.All(gained, skill => Assert.Equal("Professional", skill.SkillCategory));
			Assert.All(linked, skill => Assert.Equal(0, skill.Rating));
		}

		[Theory]
		[InlineData(false, 2)]
		[InlineData(true, 2)]
		public void TheLossIsWhatNoLongerFits(bool maximumOnly, int expected)
		{
			Character character = Updated(Bandril, c =>
			{
				c.Options.ESSLossReducesMaximumOnly = maximumOnly;
				Lose(c, -2);
			});

			Assert.Equal(expected, character.SpecialAttributeLoss);
			character.MAG.Value = 3;
			Assert.Equal(maximumOnly ? 0 : expected, character.SpecialAttributeLoss);
			character.MAGEnabled = false;
			Assert.Equal(maximumOnly ? 0 : expected, character.SpecialAttributeLoss);
		}

		[Theory]
		[InlineData("Technocritters", "Free Sprite", 4)]
		[InlineData("Protosapients", "Protosapient", 4)]
		[InlineData("A.I.s", "Metasapient A.I.", 4)]
		[InlineData("Metahuman", "Human", 6)]
		public void TheEdgeOfAnAIEndsAtItsRating(string category, string metatype, int expected)
		{
			Character character = Updated(MagicianInCreation, c =>
			{
				c.MetatypeCategory = category;
				c.Metatype = metatype;
			});

			Assert.Equal(expected, character.EDG.MetatypeMaximum);
		}

		// Bandril has no cyberware: the full Essence lowers the attributes.
		[Theory]
		[InlineData(0, -6)]
		[InlineData(-3, -3)]
		public void ACyberzombieFollowsItsEssence(int essence, int expected)
		{
			Character character = Updated(Bandril, c =>
			{
				c.MetatypeCategory = "Cyberzombie";
				Lose(c, essence);
			});

			Assert.All(BuildPointCalculator.PrimaryAttributes, name => Assert.Equal(expected,
				Sum(character, Improvement.ImprovementSource.Cyberzombie, name, e => e.Maximum)));
		}

		[Theory]
		[InlineData(false, -3)]
		[InlineData(true, 0)]
		public void ArmorAboveBodyLowersAgilityAndReaction(bool ignored, int expected)
		{
			Character character = Updated(TrollSamuraiInCreation, c => c.Options.IgnoreArmorEncumbrance = ignored);

			Assert.Equal(expected, Sum(character, Improvement.ImprovementSource.ArmorEncumbrance, "AGI", e => e.Augmented));
			Assert.Equal(expected, Sum(character, Improvement.ImprovementSource.ArmorEncumbrance, "REA", e => e.Augmented));
		}

		// - three boxes to a penalty, overflow counts for nothing
		// - an offset on an undamaged monitor does not ease the other one
		[Theory]
		[InlineData(2, 2, 0, 0)]
		[InlineData(3, 0, 0, -1)]
		[InlineData(0, 3, 0, -1)]
		[InlineData(7, 6, 0, -4)]
		[InlineData(14, 12, 0, -6)]
		[InlineData(6, 3, 1, -1)]
		[InlineData(1, 0, 9, 0)]
		[InlineData(6, 0, 3, -1)]
		public void DamageCreatesAPenalty(int physical, int stun, int offset, int expected)
		{
			Character character = Updated(Bandril, c =>
			{
				c.PhysicalCMFilled = physical;
				c.StunCMFilled = stun;
				Add(c, "", Improvement.ImprovementType.CMThresholdOffset, offset);
			});

			Assert.Equal(expected, character.WoundModifiers);
			Assert.Equal(expected == 0 ? 0 : 1, character.Improvements
				.Count(e => e.ImproveSource == Improvement.ImprovementSource.ConditionMonitor));
		}

		[Theory]
		[InlineData(Improvement.ImprovementType.IgnoreCMPenaltyPhysical, -1)]
		[InlineData(Improvement.ImprovementType.IgnoreCMPenaltyStun, -2)]
		public void AnIgnoredMonitorGivesNoPenalty(Improvement.ImprovementType type, int expected)
		{
			Character character = Updated(Bandril, c =>
			{
				c.PhysicalCMFilled = 6;
				c.StunCMFilled = 3;
				Add(c, "", type, 0);
			});

			Assert.Equal(expected, character.WoundModifiers);
		}

		[Fact]
		public void DamageCountsOnlyInCareer()
		{
			Assert.Equal(0, Updated(MagicianInCreation, c => c.PhysicalCMFilled = 6).WoundModifiers);
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, 21)]
		[InlineData(CharacterBuildMethod.Karma, false, 0)]
		[InlineData(CharacterBuildMethod.Karma, true, 21)]
		public void KnowledgePointsFollowIntuitionAndLogic(CharacterBuildMethod method, bool free, int expected)
		{
			Character character = Updated(MagicianInCreation, c =>
			{
				c.BuildMethod = method;
				c.Options.FreeKarmaKnowledge = free;
			});

			Assert.Equal(expected, character.KnowledgeSkillPoints);
		}

		[Theory]
		[InlineData(0, -4, 2, 18)]
		[InlineData(4, 0, 5, 27)]
		public void NewBoundsMoveAnAttributeAndItsPoints(int minimum, int maximum, int value, int points)
		{
			Character character = Updated(MagicianInCreation, c => new ImprovementManager(c).CreateImprovement("INT",
				Improvement.ImprovementSource.Custom, "probe", Improvement.ImprovementType.Attribute, "",
				0, 1, minimum, maximum));

			Assert.Equal(value, character.INT.Value);
			Assert.Equal(points, character.KnowledgeSkillPoints);
		}

		// - LOG 4 stands at its own maximum once that drops by 2
		// - 20 BP allow 10 for attributes, the mage has spent more
		[Theory]
		[InlineData(-2, 400, false, 1, 15, "OneAttributeAtMaximum")]
		[InlineData(0, 20, false, 1, 15, "AttributePoints")]
		[InlineData(-2, 20, true, 2, 18, "")]
		[InlineData(0, 400, false, 2, 18, "")]
		public void ALimitOfTheRulesHoldsForNewBounds(
			int logic, int budget, bool ignoreRules, int value, int points, string limits)
		{
			Character character = Load(MagicianInCreation);
			character.BuildPoints = budget;
			character.IgnoreRules = ignoreRules;
			ChangeMaximum(character, "INT", -4);
			ChangeMaximum(character, "LOG", logic);

			DependentValues first = new DependentValues(character);
			first.Update();
			Assert.Equal(limits, string.Join(", ", first.MetLimits));
			Assert.Equal(value, character.INT.Value);
			Assert.Equal(points, character.KnowledgeSkillPoints);

			DependentValues second = new DependentValues(character);
			second.Update();
			Assert.Empty(second.MetLimits);
			Assert.Equal(value, character.INT.Value);
		}

		// Without a new bound a broken limit stays: the check when finishing reports it.
		[Fact]
		public void ABrokenLimitAloneChangesNothing()
		{
			Assert.Equal(3, Updated(MagicianInCreation, c => c.BuildPoints = 20).INT.Value);
		}

		[Theory]
		[InlineData("Free Spirit", 3)]
		[InlineData("Human", 6)]
		public void AFreeSpiritFollowsMagicThatEssenceTook(string metatype, int expected)
		{
			Character character = Updated(MagicianInCreation, c =>
			{
				c.Metatype = metatype;
				Lose(c, -3);
			});

			Assert.Equal(3, character.MAG.Value);
			Assert.Equal(expected, character.WIL.MetatypeMaximum);
		}

		[Theory]
		[InlineData(3, false, 3)]
		[InlineData(3, true, 4)]
		public void NuyenStayWithinTheirMaximum(int maximum, bool ignoreRules, int expected)
		{
			Character character = Updated(MagicianInCreation, c =>
			{
				c.IgnoreRules = ignoreRules;
				c.NuyenMaximumBP = maximum;
			});

			Assert.Equal(expected, character.NuyenBP);
		}

		[Theory]
		[InlineData(0, 5)]
		[InlineData(-3, 3)]
		public void ComplexFormsStayWithinResonance(int essence, int expected)
		{
			Character character = Updated(TechnomancerInCreation, c => Lose(c, essence));

			Assert.Equal(expected, character.TechPrograms.Max(program => program.Rating));
		}

		// Older versions saved critters with a higher rating.
		[Fact]
		public void AComplexFormStaysWithinItsMaximumRating()
		{
			Character character = Updated(TechnomancerInCreation, loaded =>
			{
				loaded.TechPrograms[0].Rating = 4;
				loaded.TechPrograms[0].MaxRating = 3;
			});

			Assert.Equal(3, character.TechPrograms[0].Rating);
		}

		[Theory]
		[InlineData(3, 0, 3, 3)]
		[InlineData(3, -1, 3, 2)]
		[InlineData(6, -1, 5, 0)]
		public void AMysticAdeptSplitsWhatEssenceLeaves(int share, int essence, int magician, int adept)
		{
			Character character = Updated(Bandril, c =>
			{
				SpiritForms.MysticAdept(c, share);
				Lose(c, essence);
			});

			Assert.Equal(magician, character.MAGMagician);
			Assert.Equal(adept, character.MAGAdept);
		}

		// - points in attributes and skills count per started pair
		// - at least 1 Essence stays
		// - bought MAG that Essence loss takes away is paid no more
		[Theory]
		[InlineData(0, 0, 0, 0, 6, 5)]
		[InlineData(1, 0, 0, 0, 5, 5)]
		[InlineData(1, 5, 0, 0, 2, 2)]
		[InlineData(0, 30, 0, 0, 1, 1)]
		[InlineData(0, 0, 2, 0, 4, 4)]
		[InlineData(1, 0, -2, 0, 5, 5)]
		[InlineData(0, 5, 0, 2, 3, 2)]
		public void AMutantCritterPaysWithEssence(int body, int skills, int quality, int bought, int essence, int magic)
		{
			Character character = Updated(MagicianInCreation, c =>
			{
				Mutate(c);
				c.MAG.MetatypeMinimum -= bought;
				c.BOD.Value += body;
				c.MutantCritterBaseSkills -= skills;
				if (quality != 0)
					c.Qualities.Add(Mutation(c, quality));
			});

			Assert.Equal(essence, character.Essence);
			Assert.Equal(magic, character.MAG.Value);
		}

		[Fact]
		public void AMutantCritterPaysForAttributesTogether()
		{
			Character character = Updated(MagicianInCreation, c =>
			{
				Mutate(c);
				c.BOD.Value += 2;
				c.WIL.Value += 2;
			});

			Assert.Equal(4, character.Essence);
		}

		[Theory]
		[InlineData(QualitySource.Metatype, 6)]
		[InlineData(QualitySource.MetatypeRemovable, 6)]
		[InlineData(QualitySource.Selected, 4)]
		public void QualitiesOfTheMetatypeCostAMutantCritterNothing(QualitySource source, int expected)
		{
			Character character = Updated(MagicianInCreation, c =>
			{
				Mutate(c);
				Quality quality = Mutation(c, 2);
				quality.OriginSource = source;
				c.Qualities.Add(quality);
			});

			Assert.Equal(expected, character.Essence);
		}

		[Fact]
		public void AMagicianHasNoAdeptShare()
		{
			Character character = Updated(MagicianInCreation, c => { });

			Assert.True(character.MagicianEnabled);
			Assert.Equal(0, character.MAGAdept);
		}

		// The critter as it is costs nothing.
		private static void Mutate(Character character)
		{
			character.MetatypeCategory = "Mutant Critters";
			foreach (Attribute attribute in Attributes(character))
				attribute.MetatypeMinimum = attribute.Value;
			character.MutantCritterBaseSkills = character.Skills.Sum(skill => skill.Rating);
			foreach (Quality owned in character.Qualities)
				owned.OriginSource = QualitySource.Metatype;
		}

		private static Quality Mutation(Character character, int points)
		{
			Quality quality = new Quality(character)
			{
				Name = "Probe (Rating " + Math.Abs(points) + ")",
				Type = points > 0 ? QualityType.Positive : QualityType.Negative,
			};
			XmlDocument save = ProbeObjects.Saved(quality.Save);
			save.DocumentElement.AppendChild(save.CreateElement("mutant")).InnerText = "yes";
			quality.Load(save.DocumentElement);
			Assert.Equal(points, quality.MutantPoints);
			return quality;
		}

		private static IEnumerable<Attribute> Attributes(Character character)
		{
			return BuildPointCalculator.AllAttributes.Select(character.GetAttribute);
		}

		// Also proves that a second run changes nothing.
		private static Character Updated(string fixture, Action<Character> change)
		{
			Character character = Load(fixture);
			change(character);
			new DependentValues(character).Update();
			string first = State(character);
			new DependentValues(character).Update();
			Assert.Equal(first, State(character));
			return character;
		}

		private static Character Load(string fixture)
		{
			return Fixtures.Load(fixture, new RecordingMugshotStore());
		}

		private static string State(Character character)
		{
			return string.Join("\n", Attributes(character).Select(a => a.Value + "/" + a.TotalMaximum)
				.Concat(character.Improvements.Select(e => e.ImproveSource + e.SourceName + e.ImprovedName
					+ " " + e.Value + " " + e.Maximum + " " + e.Augmented).OrderBy(line => line, StringComparer.Ordinal))
				.Concat(character.Skills.Select(skill => skill.Name + " " + skill.Rating))
				.Concat(character.TechPrograms.Select(program => program.Name + " " + program.Rating))
				.Concat(new[] { character.KnowledgeSkillPoints + " " + character.NuyenBP + " "
					+ character.MAGMagician + " " + character.MAGAdept }));
		}

		private static void Lose(Character character, int essence)
		{
			if (essence != 0)
				EssencePenaltyTests.ChangeEssence(character, essence);
		}

		private static void ChangeMaximum(Character character, string name, int change)
		{
			new ImprovementManager(character).CreateImprovement(name, Improvement.ImprovementSource.Custom,
				"probe", Improvement.ImprovementType.Attribute, "", 0, 1, 0, change);
		}

		private static void Add(Character character, string name, Improvement.ImprovementType type, int value)
		{
			new ImprovementManager(character).CreateImprovement(name, Improvement.ImprovementSource.Custom,
				"probe", type, "", value);
		}

		private static int Sum(Character character, Improvement.ImprovementSource source, string name,
			Func<Improvement, int> part)
		{
			return character.Improvements.Where(e => e.ImproveSource == source && e.ImprovedName == name).Sum(part);
		}
	}
}
