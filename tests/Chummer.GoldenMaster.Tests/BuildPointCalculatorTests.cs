using System;
using System.Collections.ObjectModel;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No form here: the mutation job runs this class once per mutant.
	[Collection(AppHost.Collection)]
	public class BuildPointCalculatorTests
	{
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, 400, 20)]
		[InlineData(CharacterBuildMethod.Karma, false, 750, 0)]
		[InlineData(CharacterBuildMethod.Karma, true, 750, 60)]
		public void TheBudgetAndTheMetatypeFollowTheBuildMethod(CharacterBuildMethod method, bool houseRule, int budget, int metatype)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.BuildPoints = 400;
				character.BuildKarma = 750;
				character.MetatypeBP = 20;
				character.Options.MetatypeCostsKarma = houseRule;
				character.Options.MetatypeCostsKarmaMultiplier = 3;
			});

			Assert.Equal(budget + " | " + metatype, points.Budget + " | " + points.Metatype);
		}

		// - pets, enemies and free contacts cost nothing here
		// - the free points never take the contacts below 0
		[Theory]
		[InlineData(CharacterBuildMethod.BP, "", 0, 18)]
		[InlineData(CharacterBuildMethod.Karma, "", 0, 27)]
		[InlineData(CharacterBuildMethod.BP, "Charisma", 1, 14)]
		[InlineData(CharacterBuildMethod.BP, "Charisma", 5, 0)]
		[InlineData(CharacterBuildMethod.Karma, "Charisma", 1, 15)]
		[InlineData(CharacterBuildMethod.BP, "Flat", 5, 13)]
		[InlineData(CharacterBuildMethod.BP, "Flat", 19, 0)]
		[InlineData(CharacterBuildMethod.Karma, "Flat", 5, 12)]
		public void ContactsCostTheirPointsLessTheFreePoints(CharacterBuildMethod method, string free, int number, int contacts)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				SetAttribute(character, "CHA", 4);
				character.Options.FreeContacts = free == "Charisma";
				character.Options.FreeContactsMultiplier = number;
				character.Options.FreeContactsFlat = free == "Flat";
				character.Options.FreeContactsFlatNumber = number;
				AddContacts(character);
			});

			Assert.Equal(contacts, points.Contacts);
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, -14)]
		[InlineData(CharacterBuildMethod.Karma, -21)]
		public void EnemiesCostTheirPoints(CharacterBuildMethod method, int enemies)
		{
			BuildPointBreakdown points = Calculate(method, AddContacts);

			Assert.Equal(enemies, points.Enemies);
		}

		private static void AddContacts(Character character)
		{
			character.Options.BPContact = 2;
			character.Options.KarmaContact = 3;
			AddContact(character, ContactType.Contact, 4, 2, 1, false);
			AddContact(character, ContactType.Contact, 1, 1, 0, false);
			AddContact(character, ContactType.Contact, 6, 6, 0, true);
			AddContact(character, ContactType.Enemy, 2, 1, 1, false);
			AddContact(character, ContactType.Enemy, 1, 2, 0, false);
			AddContact(character, ContactType.Enemy, 5, 5, 0, true);
			AddContact(character, ContactType.Pet, 3, 3, 0, false);
		}

		private static void AddContact(Character character, ContactType type, int connection, int loyalty, int membership, bool free)
		{
			character.Contacts.Add(new Contact(character)
			{
				EntityType = type, Connection = connection, Loyalty = loyalty, Membership = membership, Free = free,
			});
		}

		// A quality from the metatype costs nothing.
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 0, 15, -15)]
		[InlineData(CharacterBuildMethod.Karma, 0, 45, -45)]
		[InlineData(CharacterBuildMethod.BP, 4, 11, -19)]
		[InlineData(CharacterBuildMethod.Karma, 4, 33, -57)]
		public void QualitiesCostTheirPointsLessTheFreeOnes(CharacterBuildMethod method, int free, int positive, int negative)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.KarmaQuality = 3;
				AddQuality(character, QualityType.Positive, 10, QualitySource.Selected);
				AddQuality(character, QualityType.Positive, 5, QualitySource.Selected);
				AddQuality(character, QualityType.Positive, 7, QualitySource.Metatype);
				AddQuality(character, QualityType.Negative, -10, QualitySource.Selected);
				AddQuality(character, QualityType.Negative, -5, QualitySource.Selected);
				AddQuality(character, QualityType.Negative, -7, QualitySource.MetatypeRemovable);
				AddImprovement(character, Improvement.ImprovementType.FreePositiveQualities, free);
				AddImprovement(character, Improvement.ImprovementType.FreeNegativeQualities, free);
			});

			Assert.Equal(positive + " | " + negative, points.PositiveQualities + " | " + points.NegativeQualities);
		}

		// Martial arts are paid with the positive qualities.
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 12)]
		[InlineData(CharacterBuildMethod.Karma, 45)]
		public void MartialArtsCostPerRating(CharacterBuildMethod method, int positive)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.BPMartialArt = 4;
				character.Options.KarmaQuality = 3;
				character.MartialArts.Add(new MartialArt(character) { Rating = 1 });
				character.MartialArts.Add(new MartialArt(character) { Rating = 2 });
			});

			Assert.Equal(positive, points.PositiveQualities);
		}

		// - enemies count towards the limit
		// - free negative qualities raise what is gained
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, -36, false, 0, 0)]
		[InlineData(CharacterBuildMethod.BP, true, -35, false, 0, 0)]
		[InlineData(CharacterBuildMethod.BP, true, -36, false, 0, 1)]
		[InlineData(CharacterBuildMethod.BP, true, -30, true, 0, 1)]
		[InlineData(CharacterBuildMethod.BP, true, -40, false, 4, 9)]
		[InlineData(CharacterBuildMethod.Karma, true, -35, false, 0, 0)]
		[InlineData(CharacterBuildMethod.Karma, true, -36, false, 0, 2)]
		[InlineData(CharacterBuildMethod.Karma, true, -40, false, 4, 18)]
		public void NegativeQualitiesAboveTheLimitAreNotRefunded(
			CharacterBuildMethod method, bool exceed, int worth, bool enemy, int free, int lost)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.ExceedNegativeQualitiesLimit = exceed;
				character.Options.KarmaQuality = 2;
				character.Options.BPContact = 2;
				AddQuality(character, QualityType.Negative, worth, QualitySource.Selected);
				AddImprovement(character, Improvement.ImprovementType.FreeNegativeQualities, free);
				if (enemy)
					AddContact(character, ContactType.Enemy, 2, 1, 0, false);
			});

			Assert.Equal(lost, points.NotRefunded);
		}

		private static void AddQuality(Character character, QualityType type, int bp, QualitySource source)
		{
			character.Qualities.Add(new Quality(character) { Name = "Probe", Type = type, BP = bp, OriginSource = source });
		}

		private static void AddImprovement(Character character, Improvement.ImprovementType type, int value)
		{
			if (value != 0)
				character.Improvements.Add(ProbeObjects.NewImprovement(type, "", "", value, Improvement.ImprovementSource.Quality, "", false));
		}

		// - distinct ratings: a cost under the wrong attribute fails
		// - a disabled MAG or RES has no entry
		[Theory]
		[InlineData(CharacterBuildMethod.BP, true, false)]
		[InlineData(CharacterBuildMethod.Karma, false, true)]
		public void AttributesListTheCostOfEach(CharacterBuildMethod method, bool magic, bool resonance)
		{
			Character character = NewCharacter(method);
			character.Options.BPAttribute = 10;
			character.Options.BPAttributeMax = 15;
			character.Options.KarmaAttribute = 5;
			character.MetatypeBP = 30;
			for (int i = 0; i < BuildPointCalculator.PrimaryAttributes.Count; i++)
				SetAttribute(character, BuildPointCalculator.PrimaryAttributes[i], i + 1);
			SetAttribute(character, "EDG", 3);
			SetAttribute(character, "MAG", 4);
			SetAttribute(character, "RES", 5);
			character.MAGEnabled = magic;
			character.RESEnabled = resonance;

			BuildPointCalculator calculator = new BuildPointCalculator(character);
			BuildPointBreakdown points = calculator.Calculate();

			Assert.Equal(new[] { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL" }, BuildPointCalculator.PrimaryAttributes);
			Assert.Equal(new[] { "EDG", "MAG", "RES" }, BuildPointCalculator.SpecialAttributes);
			int[] primary = BuildPointCalculator.PrimaryAttributes.Select(attribute => points.AttributeCosts[attribute]).ToArray();
			Assert.Equal(method == CharacterBuildMethod.BP
				? new[] { 0, 10, 20, 30, 40, 50, 60, 70 }
				: new[] { 0, 10, 25, 45, 70, 100, 135, 175 }, primary);
			Assert.Equal(primary.Sum(), points.Attributes);
			Assert.Equal(points.Attributes, calculator.PrimaryAttributeBP());

			string special = string.Join(",", BuildPointCalculator.SpecialAttributes.Where(points.AttributeCosts.ContainsKey));
			Assert.Equal(magic ? "EDG,MAG" : "EDG,RES", special);
			Assert.Equal(BuildPointCalculator.SpecialAttributes.Where(points.AttributeCosts.ContainsKey)
				.Sum(attribute => points.AttributeCosts[attribute]), points.SpecialAttributes);
			Assert.NotEqual(0, points.SpecialAttributes);
			Assert.Equal(points.SpecialAttributes, calculator.SpecialAttributeBP());
		}

		// A changed list would bend every calculation and CanImproveAttribute.
		[Fact]
		public void TheAttributeListsCannotBeChanged()
		{
			Assert.IsType<ReadOnlyCollection<string>>(BuildPointCalculator.PrimaryAttributes);
			Assert.IsType<ReadOnlyCollection<string>>(BuildPointCalculator.SpecialAttributes);
			Assert.IsType<ReadOnlyCollection<string>>(BuildPointCalculator.AllAttributes);
		}

		// In Karma the minimum subtracts twice the metatype.
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 140)]
		[InlineData(CharacterBuildMethod.Karma, 130)]
		public void TheFreestyleMinimumIsTwiceTheAttributes(CharacterBuildMethod method, int minimum)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.BPAttribute = 10;
				character.Options.KarmaAttribute = 5;
				character.MetatypeBP = 30;
				SetAttribute(character, "BOD", 3);
				SetAttribute(character, "AGI", 4);
				SetAttribute(character, "REA", 3);
			});

			Assert.Equal(minimum, points.FreestyleMinimum);
		}

		// Minimum 1, maximum 9: no attribute stands at its maximum.
		private static void SetAttribute(Character character, string name, int value)
		{
			Attribute attribute = character.GetAttribute(name);
			attribute.MetatypeMinimum = 1;
			attribute.MetatypeMaximum = 9;
			attribute.Value = value;
		}

		// - a grouped skill or one at rating 0 costs nothing here
		// - above 6 each rating costs double
		// - an exotic skill or a blank specialization costs nothing extra
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 3, 14)]
		[InlineData(CharacterBuildMethod.BP, 8, 42)]
		[InlineData(CharacterBuildMethod.Karma, 3, 17)]
		[InlineData(CharacterBuildMethod.Karma, 8, 107)]
		public void ActiveSkillsCostTheirRatingAndSpecialization(CharacterBuildMethod method, int rating, int activeSkills)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				SetSkillCosts(character, false);
				SetSkill(character, "Archery", rating).Specialization = "Bows";
				SetSkill(character, "Running", 4).IsGrouped = true;
				foreach (string exotic in new[] { "Exotic Ranged Weapon", "Exotic Melee Weapon" })
					character.Skills.Add(new Skill(character)
					{
						Name = exotic, Attribute = "AGI", SkillCategory = "Combat Active", ExoticSkill = true, Specialization = "Probe",
					});
				SetSkill(character, "Clubs", 0).Specialization = "  ";
			});

			Assert.Equal(activeSkills, points.ActiveSkills);
		}

		// Each quality doubles one category.
		[Theory]
		[InlineData(CharacterBuildMethod.BP, "", 96)]
		[InlineData(CharacterBuildMethod.BP, "Uneducated", 128)]
		[InlineData(CharacterBuildMethod.BP, "Uncouth", 128)]
		[InlineData(CharacterBuildMethod.BP, "Infirm", 128)]
		[InlineData(CharacterBuildMethod.Karma, "", 216)]
		[InlineData(CharacterBuildMethod.Karma, "Uneducated", 288)]
		[InlineData(CharacterBuildMethod.Karma, "Uncouth", 288)]
		[InlineData(CharacterBuildMethod.Karma, "Infirm", 288)]
		public void AQualityDoublesTheCostOfItsCategory(CharacterBuildMethod method, string quality, int activeSkills)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				SetSkillCosts(character, false);
				character.Uneducated = quality == "Uneducated";
				character.Uncouth = quality == "Uncouth";
				character.Infirm = quality == "Infirm";
				SetSkill(character, "Demolitions", 7);
				SetSkill(character, "Intimidation", 7);
				SetSkill(character, "Escape Artist", 7);
			});

			Assert.Equal(activeSkills, points.ActiveSkills);
		}

		// - a group at rating 0 costs nothing
		// - above 6 nothing changes for a group
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 3, 30)]
		[InlineData(CharacterBuildMethod.BP, 7, 70)]
		[InlineData(CharacterBuildMethod.Karma, 3, 25)]
		[InlineData(CharacterBuildMethod.Karma, 7, 113)]
		public void SkillGroupsCostTheirRating(CharacterBuildMethod method, int rating, int skillGroups)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				SetSkillCosts(character, false);
				SetGroup(character, "Athletics", rating, false);
			});

			Assert.Equal(skillGroups, points.SkillGroups);
		}

		// - the lowest rating in a broken group is paid at the group price
		// - a skill outside the group keeps its full cost
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, 2, "56 | 0")]
		[InlineData(CharacterBuildMethod.BP, true, 2, "16 | 20")]
		[InlineData(CharacterBuildMethod.BP, true, 1, "32 | 10")]
		[InlineData(CharacterBuildMethod.Karma, false, 2, "60 | 0")]
		[InlineData(CharacterBuildMethod.Karma, true, 2, "20 | 13")]
		[InlineData(CharacterBuildMethod.Karma, true, 1, "36 | 5")]
		public void ABrokenGroupRefundsItsLowestRating(CharacterBuildMethod method, bool breakGroups, int lowest, string expected)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				SetSkillCosts(character, breakGroups);
				SetGroup(character, "Athletics", 0, true);
				foreach (string name in new[] { "Climbing", "Flight", "Gymnastics", "Swimming" })
					SetSkill(character, name, lowest == 1 && name == "Swimming" ? 1 : 2);
				SetSkill(character, "Running", 3);
				SetSkill(character, "Archery", 3);
			});

			Assert.Equal(expected, points.ActiveSkills + " | " + points.SkillGroups);
		}

		private static void SetSkillCosts(Character character, bool breakGroups)
		{
			character.Options.BreakSkillGroupsInCreateMode = breakGroups;
			character.Options.BPActiveSkill = 4;
			character.Options.BPActiveSkillSpecialization = 2;
			character.Options.BPSkillGroup = 10;
			character.Options.KarmaNewActiveSkill = 4;
			character.Options.KarmaImproveActiveSkill = 2;
			character.Options.KarmaSpecialization = 3;
			character.Options.KarmaNewSkillGroup = 5;
			character.Options.KarmaImproveSkillGroup = 4;
		}

		private static Skill SetSkill(Character character, string name, int rating)
		{
			Skill skill = character.Skills.First(item => item.Name == name);
			skill.RatingMaximum = 12;
			skill.Rating = rating;
			return skill;
		}

		private static void SetGroup(Character character, string name, int rating, bool broken)
		{
			SkillGroup group = character.SkillGroups.First(item => item.Name == name);
			group.Rating = rating;
			group.Broken = broken;
		}

		// - 30 ratings and 2 specializations against 21 free points
		// - Karma without FreeKarmaKnowledge has no free points
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, "", "22 | 0")]
		[InlineData(CharacterBuildMethod.BP, false, "Uneducated", "44 | 0")]
		[InlineData(CharacterBuildMethod.BP, false, "Linguistics", "18 | 0")]
		[InlineData(CharacterBuildMethod.BP, true, "", "22 | 0")]
		[InlineData(CharacterBuildMethod.Karma, false, "", "194 | 0")]
		[InlineData(CharacterBuildMethod.Karma, false, "Linguistics", "190 | 0")]
		[InlineData(CharacterBuildMethod.Karma, true, "", "98 | 0")]
		public void KnowledgeSkillsAboveTheFreePointsCost(CharacterBuildMethod method, bool freeKarma, string bonus, string expected)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				SetKnowledgeCosts(character, freeKarma);
				character.Uneducated = bonus == "Uneducated";
				if (bonus == "Linguistics")
					AddImprovement(character, Improvement.ImprovementType.AdeptLinguistics, 1);
				AddKnowledgeSkill(character, "History", "Academic", 6, "Rome");
				AddKnowledgeSkill(character, "Law", "Professional", 5, "");
				AddKnowledgeSkill(character, "Sperethiel", "Language", 4, "");
				AddKnowledgeSkill(character, "Gangs", "Street", 6, "Seattle");
				AddKnowledgeSkill(character, "Bars", "Interest", 6, "");
				AddKnowledgeSkill(character, "Or'zet", "Language", 3, "");
				AddKnowledgeSkill(character, "Japanese", "Language", 0, "");
			});

			Assert.Equal(expected, points.KnowledgeSkills + " | " + points.FreeKnowledgeSkillPointsLeft);
		}

		// Below the free points nothing costs: the rest stays free.
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, "0 | 17")]
		[InlineData(CharacterBuildMethod.Karma, true, "0 | 18")]
		public void FreeKnowledgePointsShowWhatIsLeft(CharacterBuildMethod method, bool freeKarma, string expected)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				SetKnowledgeCosts(character, freeKarma);
				AddKnowledgeSkill(character, "History", "Academic", 3, "Rome");
			});

			Assert.Equal(expected, points.KnowledgeSkills + " | " + points.FreeKnowledgeSkillPointsLeft);
		}

		// A specialization costs Karma even when the ratings use up exactly the free points.
		[Fact]
		public void AtExactlyTheFreePointsNothingCosts()
		{
			BuildPointBreakdown points = Calculate(CharacterBuildMethod.Karma, character =>
			{
				SetKnowledgeCosts(character, true);
				AddKnowledgeSkill(character, "History", "Academic", 6, "Rome");
				AddKnowledgeSkill(character, "Law", "Professional", 6, "");
				AddKnowledgeSkill(character, "Gangs", "Street", 6, "");
				AddKnowledgeSkill(character, "Bars", "Interest", 3, "");
			});

			Assert.Equal("0 | 0", points.KnowledgeSkills + " | " + points.FreeKnowledgeSkillPointsLeft);
		}

		private static void SetKnowledgeCosts(Character character, bool freeKarma)
		{
			character.KnowledgeSkillPoints = 21;
			character.Options.FreeKarmaKnowledge = freeKarma;
			character.Options.BPKnowledgeSkill = 2;
			character.Options.KarmaNewKnowledgeSkill = 2;
			character.Options.KarmaImproveKnowledgeSkill = 2;
			character.Options.KarmaSpecialization = 3;
		}

		private static void AddKnowledgeSkill(Character character, string name, string category, int rating, string specialization)
		{
			character.Skills.Add(new Skill(character)
			{
				Name = name, SkillCategory = category, KnowledgeSkill = true, Attribute = "LOG",
				RatingMaximum = 6, Rating = rating, Specialization = specialization,
			});
		}

		[Fact]
		public void TheNuyenCostIsTheWholePoints()
		{
			BuildPointBreakdown points = Calculate(CharacterBuildMethod.BP, character => character.NuyenBP = 7.5m);

			Assert.Equal(7, points.Nuyen);
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, true, 24)]
		[InlineData(CharacterBuildMethod.Karma, true, 36)]
		[InlineData(CharacterBuildMethod.BP, false, 0)]
		public void EverySpellCostsTheSame(CharacterBuildMethod method, bool magician, int spells)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.BPSpell = 4;
				character.Options.KarmaSpell = 6;
				for (int i = 0; i < 6; i++)
					character.Spells.Add(new Spell(character) { Name = "Probe " + i, Category = "Combat" });
				character.MagicianEnabled = magician;
			});

			Assert.Equal(spells, points.Spells);
		}

		// - in Karma each kind of focus has its own rate
		// - an unknown focus costs 1 per force
		[Theory]
		[InlineData("Symbolic Link Focus", "KarmaSymbolicLinkFocus")]
		[InlineData("Sustaining Focus", "KarmaSustainingFocus")]
		[InlineData("Counterspelling Focus", "KarmaCounterspellingFocus")]
		[InlineData("Banishing Focus", "KarmaBanishingFocus")]
		[InlineData("Binding Focus", "KarmaBindingFocus")]
		[InlineData("Weapon Focus", "KarmaWeaponFocus")]
		[InlineData("Spellcasting Focus", "KarmaSpellcastingFocus")]
		[InlineData("Summoning Focus", "KarmaSummoningFocus")]
		[InlineData("Anchoring Focus", "KarmaAnchoringFocus")]
		[InlineData("Centering Focus", "KarmaCenteringFocus")]
		[InlineData("Masking Focus", "KarmaMaskingFocus")]
		[InlineData("Shielding Focus", "KarmaShieldingFocus")]
		[InlineData("Power Focus", "KarmaPowerFocus")]
		[InlineData("Divining Focus", "KarmaDiviningFocus")]
		[InlineData("Dowsing Focus", "KarmaDowsingFocus")]
		[InlineData("Infusion Focus", "KarmaInfusionFocus")]
		[InlineData("Probe", "")]
		public void AFocusCostsItsForceTimesItsRate(string focus, string rate)
		{
			BuildPointBreakdown points = Calculate(CharacterBuildMethod.Karma, character =>
			{
				if (rate != "")
					typeof(CharacterOptions).GetProperty(rate).SetValue(character.Options, 7);
				character.Foci.Add(new Focus { Name = rate == "" ? focus : focus + " (Probe)", Rating = 3 });
			});

			Assert.Equal(rate == "" ? 3 : 21, points.Foci);
		}

		// - in Karma a stacked focus costs its binding
		// - an unbonded stacked focus costs nothing
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 12)]
		[InlineData(CharacterBuildMethod.Karma, 48)]
		public void BondedStackedFociCountLikeFoci(CharacterBuildMethod method, int foci)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.BPFocus = 2;
				character.Options.KarmaPowerFocus = 8;
				character.Foci.Add(new Focus { Name = "Power Focus", Rating = 3 });
				character.StackedFoci.Add(NewStackedFocus(character, true, 2, 1));
				character.StackedFoci.Add(NewStackedFocus(character, false, 5));
			});

			Assert.Equal(foci, points.Foci);
		}

		private static StackedFocus NewStackedFocus(Character character, bool bonded, params int[] ratings)
		{
			StackedFocus stacked = new StackedFocus(character) { Bonded = bonded };
			foreach (int rating in ratings)
				stacked.Gear.Add(new Gear(character) { Name = "Power Focus", MaxRating = 6, Rating = rating });
			return stacked;
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, "10 | 8")]
		[InlineData(CharacterBuildMethod.Karma, "15 | 12")]
		public void SpiritsAndSpritesCostTheirServices(CharacterBuildMethod method, string expected)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.BPSpirit = 2;
				character.Options.KarmaSpirit = 3;
				character.Spirits.Add(new Spirit(character) { Name = "Air", EntityType = SpiritType.Spirit, ServicesOwed = 2 });
				character.Spirits.Add(new Spirit(character) { Name = "Fire", EntityType = SpiritType.Spirit, ServicesOwed = 3 });
				character.Spirits.Add(new Spirit(character) { Name = "Data", EntityType = SpiritType.Sprite, ServicesOwed = 4 });
			});

			Assert.Equal(expected, points.Spirits + " | " + points.Sprites);
		}

		// - with AlternateComplexFormCost a form costs as much as a spell
		// - in Karma a skillsoft and its options have their own rate
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, 28)]
		[InlineData(CharacterBuildMethod.BP, true, 26)]
		[InlineData(CharacterBuildMethod.Karma, false, 41)]
		[InlineData(CharacterBuildMethod.Karma, true, 32)]
		public void ComplexFormsCostTheirRatingAndOptions(CharacterBuildMethod method, bool alternate, int complexForms)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.AlternateComplexFormCost = alternate;
				character.Options.BPComplexForm = 2;
				character.Options.BPComplexFormOption = 3;
				character.Options.BPSpell = 4;
				character.Options.KarmaNewComplexForm = 5;
				character.Options.KarmaImproveComplexForm = 2;
				character.Options.KarmaComplexFormSkillsoft = 4;
				character.Options.KarmaComplexFormOption = 2;
				character.Options.KarmaSpell = 7;
				character.TechPrograms.Add(NewComplexForm(character, "Attack", 3, 0, 2));
				character.TechPrograms.Add(NewComplexForm(character, "Skillsofts", 2, 3));
			});

			Assert.Equal(complexForms, points.ComplexForms);
		}

		private static TechProgram NewComplexForm(Character character, string category, int rating, params int[] options)
		{
			TechProgram program = new TechProgram(character) { Category = category, Rating = rating };
			foreach (int option in options)
				program.Options.Add(new TechProgramOption(character) { Rating = option });
			return program;
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, 6)]
		[InlineData(CharacterBuildMethod.Karma, 15)]
		public void EveryManeuverCostsTheSame(CharacterBuildMethod method, int maneuvers)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.BPMartialArtManeuver = 2;
				character.Options.KarmaManeuver = 5;
				LearnedItems.SetManeuvers(character, 3);
			});

			Assert.Equal(maneuvers, points.Maneuvers);
		}

		// - group and ordeal lower the cost of a grade
		// - joining a group costs only with MAG enabled
		[Theory]
		[InlineData(CharacterBuildMethod.BP, true, 44)]
		[InlineData(CharacterBuildMethod.Karma, true, 44)]
		[InlineData(CharacterBuildMethod.BP, false, 39)]
		public void InitiationCountsGradesMetamagicsAndTheGroup(CharacterBuildMethod method, bool magic, int initiation)
		{
			BuildPointBreakdown points = Calculate(method, character =>
			{
				character.Options.KarmaInitiation = 3;
				character.Options.KarmaMetamagic = 15;
				character.Options.KarmaJoinGroup = 5;
				character.InitiationGrades.Add(new InitiationGrade(character) { Grade = 1, Group = true });
				character.InitiationGrades.Add(new InitiationGrade(character) { Grade = 2, Ordeal = true });
				character.Metamagics.Add(new Metamagic(character) { PaidWithKarma = true });
				character.Metamagics.Add(new Metamagic(character) { PaidWithKarma = false });
				character.Metamagics.Add(new Metamagic(character) { PaidWithKarma = false });
				character.GroupMember = true;
				character.MAGEnabled = magic;
			});

			Assert.Equal(initiation, points.Initiation);
		}

		private static Character NewCharacter(CharacterBuildMethod method)
		{
			return new Character { BuildMethod = method };
		}

		private static BuildPointBreakdown Calculate(CharacterBuildMethod method, Action<Character> setup)
		{
			Character character = NewCharacter(method);
			setup(character);
			return new BuildPointCalculator(character).Calculate();
		}
	}
}
