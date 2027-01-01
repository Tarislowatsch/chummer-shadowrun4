using System;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.Fixtures;

namespace Chummer.GoldenMaster.Tests
{
	// - what UpdateCharacterInfo changes in the character while it fills the labels
	// - "then" marks a second redraw that changes it once more
	[Collection(AppHost.Collection)]
	public class RedrawEffectTests
	{
		private const string Encumbered =
			"Ballistic Encumbrance AGI/REA aug -1, Impact Encumbrance AGI/REA aug -2";
		private const string Zombie = "Cyberzombie Attributes BOD/AGI/REA/STR/CHA/INT/LOG/WIL";

		[Theory]
		[InlineData(MagicianInCreation, 0, "")]
		[InlineData(MagicianInCreation, -1, "Essence Loss MAG/RES max -1")]
		[InlineData(Bandril, 0, "")]
		[InlineData(Bandril, -2, "Essence Loss MAG/RES max -2")]
		public void EssenceLossLowersTheMaximumOfMagicAndResonance(string fixture, int essence, string expected)
		{
			AssertRedraw(expected, fixture, character => ChangeEssence(character, essence),
				character => Effects(character, Improvement.ImprovementSource.EssenceLoss));
		}

		// Both wear more than their BOD carries.
		[Theory]
		[InlineData(TrollSamuraiInCreation, false, Encumbered)]
		[InlineData(TrollSamuraiInCreation, true, "")]
		[InlineData(Bandril, false, "Ballistic Encumbrance AGI/REA aug -1")]
		[InlineData(Bandril, true, "")]
		public void ArmorAboveBodyLowersAgilityAndReaction(string fixture, bool ignored, string expected)
		{
			AssertRedraw(expected, fixture, character => character.Options.IgnoreArmorEncumbrance = ignored,
				character => Effects(character, Improvement.ImprovementSource.ArmorEncumbrance));
		}

		// - Troll Samurai has cyberware, Bandril none
		// - a lower BOD carries less armor
		[Theory]
		[InlineData(TrollSamuraiInCreation, 0, Zombie + ", " + Encumbered)]
		[InlineData(TrollSamuraiInCreation, -3, Zombie + " max 3, " + Encumbered)]
		[InlineData(Bandril, 0,
			Zombie + " max -6, Ballistic Encumbrance AGI/REA aug -3, Impact Encumbrance AGI/REA aug -2")]
		[InlineData(Bandril, -3,
			Zombie + " max -3, Ballistic Encumbrance AGI/REA aug -1")]
		public void ACyberzombieFollowsItsEssence(string fixture, int essence, string expected)
		{
			AssertRedraw(expected, fixture, character =>
				{
					character.MetatypeCategory = "Cyberzombie";
					ChangeEssence(character, essence);
				},
				character => Effects(character, Improvement.ImprovementSource.Cyberzombie,
					Improvement.ImprovementSource.ArmorEncumbrance));
		}

		[Theory]
		[InlineData(MagicianInCreation, "Technocritters", "Free Sprite", "Rating 4, 2 in 1/4 (6)")]
		[InlineData(MagicianInCreation, "Protosapients", "Protosapient", "Rating 4, 2 in 1/4 (6)")]
		[InlineData(MagicianInCreation, "A.I.s", "Metasapient A.I.", "Rating 4, 2 in 1/4 (6)")]
		[InlineData(MagicianInCreation, "Metahuman", "Human", "Rating 4, 2 in 1/6 (6)")]
		[InlineData(Bandril, "Technocritters", "Free Sprite", "Rating 5, 3 in 2/5 (7)")]
		[InlineData(Bandril, "Protosapients", "Protosapient", "Rating 5, 3 in 2/5 (7)")]
		[InlineData(Bandril, "A.I.s", "Metasapient A.I.", "Rating 5, 3 in 2/5 (7)")]
		[InlineData(Bandril, "Metahuman", "Human", "Rating 5, 3 in 2/7 (7)")]
		public void TheEdgeOfAnAIEndsAtItsRating(string fixture, string category, string metatype, string expected)
		{
			AssertRedraw(expected, fixture, character =>
				{
					character.MetatypeCategory = category;
					character.Metatype = metatype;
				},
				character => "Rating " + character.Rating + ", " + Limits(character.EDG));
		}

		// - Bandril has MAG 6, Nahimana RES 8
		// - magic or resonance ends once the loss reaches it
		[Theory]
		[InlineData(Bandril, -5, false,
			"MAG 6 in 1/6 (6), RES 1 in 1/6 (6), enabled: MAG magician")]
		[InlineData(Bandril, -6, false, "MAG 0 in 0/0 (0), RES 1 in 1/6 (6), enabled:")]
		[InlineData(Bandril, -5, true,
			"MAG 6 in 1/6 (6), RES 1 in 1/6 (6), enabled: MAG magician")]
		[InlineData(Bandril, -6, true, "MAG 0 in 0/0 (0), RES 1 in 1/6 (6), enabled:")]
		[InlineData(Technomancer, -7, false,
			"MAG 1 in 1/6 (6), RES 8 in 1/6 (6), enabled: RES technomancer")]
		[InlineData(Technomancer, -8, false, "MAG 1 in 1/6 (6), RES 0 in 0/0 (0), enabled:")]
		[InlineData(Technomancer, -7, true,
			"MAG 1 in 1/6 (6), RES 8 in 1/6 (6), enabled: RES technomancer")]
		[InlineData(Technomancer, -8, true, "MAG 1 in 1/6 (6), RES 0 in 0/0 (0), enabled:")]
		public void BurnsOutInCareer(string fixture, int essence, bool maximumOnly, string expected)
		{
			AssertRedraw(expected, fixture, character =>
				{
					character.Options.ESSLossReducesMaximumOnly = maximumOnly;
					ChangeEssence(character, essence);
				},
				character => "MAG " + Limits(character.MAG) + ", RES " + Limits(character.RES)
					+ ", enabled:" + Flags(character));
		}

		// - a knowledge skill ends at 6: a rating of 7 loses a point
		// - each new skill gets its row in the form
		[Theory]
		[InlineData(Bandril, -6, "MAG", 5,
			"Banishing 6/6, Binding 5/6, Counterspelling 3/6, Spellcasting 5/6, Summoning 5/6")]
		[InlineData(Technomancer, -8, "RES", 3, "Compiling 6/6, Decompiling 4/6, Registering 4/6")]
		public void BurningOutTurnsTheSkillsIntoKnowledge(
			string fixture, int essence, string attribute, int rows, string expected)
		{
			Skill[] linked = null;
			Skill[] gained = null;
			int controls = 0;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				linked = character.Skills
					.Where(skill => skill.Attribute == attribute && skill.Rating > 0).ToArray();
				linked[0].Rating = 7;
				Skill[] known = character.Skills.ToArray();
				controls = KnowledgeControls(form);
				ChangeEssence(character, essence);
				Redraw(form);
				Redraw(form);
				gained = character.Skills.Except(known).ToArray();
				controls = KnowledgeControls(form) - controls;
			});

			Assert.Equal(expected, string.Join(", ", gained
				.Select(skill => skill.Name + " " + skill.Rating + "/" + skill.RatingMaximum)));
			Assert.All(gained, skill => Assert.Equal("Professional LOG True True", skill.SkillCategory + " "
				+ skill.Attribute + " " + skill.KnowledgeSkill + " " + skill.AllowDelete));
			Assert.All(linked, skill => Assert.Equal(0, skill.Rating));
			Assert.Equal(rows, controls);
		}

		// Three boxes to a penalty, a box above the last one counts for nothing.
		[Theory]
		[InlineData(0, 0, "0/10, 0/10: ")]
		[InlineData(2, 2, "2/10, 2/10: ")]
		[InlineData(3, 0, "3/10, 0/10: value -1")]
		[InlineData(0, 3, "0/10, 3/10: value -1")]
		[InlineData(7, 6, "7/10, 6/10: value -4")]
		[InlineData(14, 12, "14/10, 10/10: value -6")]
		public void DamageCreatesAPenaltyInCareer(int physical, int stun, string expected)
		{
			AssertRedraw(expected, Bandril, character => Hurt(character, physical, stun), Wounds);
		}

		[Theory]
		[InlineData(Improvement.ImprovementType.CMThresholdOffset, 1, "6/10, 3/10: value -1")]
		[InlineData(Improvement.ImprovementType.CMThreshold, 1, "6/10, 3/10: value -1")]
		[InlineData(Improvement.ImprovementType.IgnoreCMPenaltyPhysical, 0, "6/10, 3/10: value -1")]
		[InlineData(Improvement.ImprovementType.IgnoreCMPenaltyStun, 0, "6/10, 3/10: value -2")]
		public void ABonusEasesThePenaltyInCareer(Improvement.ImprovementType type, int value, string expected)
		{
			AssertRedraw(expected, Bandril, character =>
				{
					Hurt(character, 6, 3);
					new ImprovementManager(character).CreateImprovement("", Improvement.ImprovementSource.Custom,
						"probe", type, "", value);
				}, Wounds);
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, "3 + 4: 21")]
		[InlineData(CharacterBuildMethod.Karma, false, "3 + 4: 0")]
		[InlineData(CharacterBuildMethod.Karma, true, "3 + 4: 21")]
		public void KnowledgePointsFollowIntuitionAndLogic(CharacterBuildMethod method, bool free, string expected)
		{
			AssertRedraw(expected, MagicianInCreation, character =>
				{
					character.BuildMethod = method;
					character.Options.FreeKarmaKnowledge = free;
					character.KnowledgeSkillPoints = 99;
				},
				character => character.INT.Value + " + " + character.LOG.Value + ": "
					+ character.KnowledgeSkillPoints);
		}

		// Career leaves a value outside its bounds alone.
		[Theory]
		[InlineData(MagicianInCreation, 0, 0, "3 in 1/6, 21 knowledge points")]
		[InlineData(MagicianInCreation, 0, -4, "2 in 1/2, 18 knowledge points")]
		[InlineData(MagicianInCreation, 4, 0, "5 in 5/6, 27 knowledge points")]
		[InlineData(Bandril, 0, -4, "5 in 1/2, 27 knowledge points")]
		[InlineData(Bandril, 5, 0, "5 in 6/6, 27 knowledge points")]
		public void NewBoundsMoveAnAttributeInCreation(string fixture, int minimum, int maximum, string expected)
		{
			AssertRedraw(expected, fixture, character => new ImprovementManager(character).CreateImprovement("INT",
					Improvement.ImprovementSource.Custom, "probe", Improvement.ImprovementType.Attribute, "",
					0, 1, minimum, maximum),
				character => character.INT.Value + " in " + character.INT.TotalMinimum + "/"
					+ character.INT.TotalMaximum + ", " + character.KnowledgeSkillPoints + " knowledge points");
		}

		[Fact]
		public void EachFieldFollowsTheBoundsOfItsAttribute()
		{
			FormHost.Shared.OpenChecked(MagicianInCreation, (form, character) =>
			{
				string[] names = BuildPointCalculator.PrimaryAttributes
					.Concat(BuildPointCalculator.SpecialAttributes).ToArray();
				character.IgnoreRules = true;
				for (int i = 0; i < names.Length; i++)
					character.GetAttribute(names[i]).AssignLimits("1", (i + 2).ToString(), "20");
				Redraw(form);

				Assert.All(names, name =>
				{
					NumericUpDown field = FormHost.ControlField<NumericUpDown>(form, "nud" + name);
					Attribute attribute = character.GetAttribute(name);
					Assert.Equal(name + " " + attribute.Value + " in " + attribute.TotalMinimum + "/"
						+ attribute.TotalMaximum, name + " " + field.Value + " in " + field.Minimum + "/" + field.Maximum);
				});
			});
		}

		// - a bonus lowers the maximum of INT from 6 to 2, LOG 4 stands at its own maximum
		// - a limit met on the way down lowers INT once more
		[Theory]
		[InlineData(-2, 400, false, "INT 1, 15 knowledge points, 1 message")]
		[InlineData(0, 20, false, "INT 1, 15 knowledge points, 1 message")]
		[InlineData(-2, 20, true, "INT 2, 18 knowledge points, 0 message")]
		[InlineData(0, 400, false, "INT 2, 18 knowledge points, 0 message")]
		public void ALimitOfTheRulesHoldsForNewBounds(int logic, int budget, bool ignoreRules, string expected)
		{
			string seen = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(MagicianInCreation, (form, character) =>
			{
				character.BuildPoints = budget;
				character.IgnoreRules = ignoreRules;
				ImprovementManager manager = new ImprovementManager(character);
				manager.CreateImprovement("INT", Improvement.ImprovementSource.Custom, "probe",
					Improvement.ImprovementType.Attribute, "", 0, 1, 0, -4);
				manager.CreateImprovement("LOG", Improvement.ImprovementSource.Custom, "probe",
					Improvement.ImprovementType.Attribute, "", 0, 1, 0, logic);
				seen = Twice(form, character, c => "INT " + c.INT.Value + ", " + c.KnowledgeSkillPoints
					+ " knowledge points");
			}, dialog => false);

			AssertSame(expected, seen + ", " + result.DialogTexts.Count() + " message");
		}

		[Theory]
		[InlineData(4, false, "4 of 4")]
		[InlineData(3, false, "3 of 3")]
		[InlineData(3, true, "4 of 3")]
		public void NuyenStayWithinTheirMaximumInCreation(int maximum, bool ignoreRules, string expected)
		{
			AssertRedraw(expected, MagicianInCreation, character =>
				{
					character.IgnoreRules = ignoreRules;
					character.NuyenMaximumBP = maximum;
				},
				character => character.NuyenBP + " of " + character.NuyenMaximumBP);
		}

		// The technomancer has RES 5.
		[Theory]
		[InlineData(0, "5 in 1/6 (6): 2 3 3 4 3 5 3 3 5 4")]
		[InlineData(-1, "5 in 1/6 (6): 2 3 3 4 3 5 3 3 5 4")]
		[InlineData(-3, "3 in 1/6 (6): 2 3 3 3 3 3 3 3 3 3")]
		[InlineData(-5, "1 in 1/6 (6): 1 1 1 1 1 1 1 1 1 1")]
		public void ComplexFormsStayWithinResonanceInCreation(int essence, string expected)
		{
			AssertRedraw(expected, TechnomancerInCreation, character => ChangeEssence(character, essence),
				character => Limits(character.RES) + ": "
					+ string.Join(" ", character.TechPrograms.Select(program => program.Rating)));
		}

		[Theory]
		[InlineData(MagicianInCreation, 3, 0, "MAG 5 (5): magician 3, adept 2")]
		[InlineData(MagicianInCreation, 3, -1, "MAG 5 (5): magician 3, adept 2")]
		[InlineData(MagicianInCreation, 5, -2, "MAG 4 (4): magician 4, adept 0")]
		[InlineData(Bandril, 3, 0, "MAG 6 (6): magician 3, adept 3")]
		[InlineData(Bandril, 3, -1, "MAG 6 (5): magician 3, adept 2")]
		[InlineData(Bandril, 6, -1, "MAG 6 (5): magician 5, adept 0")]
		public void AMysticAdeptSplitsWhatEssenceLeaves(string fixture, int share, int essence, string expected)
		{
			string seen = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				SpiritForms.MysticAdept(character, share);
				FormHost.ControlField<NumericUpDown>(form, "nudMysticAdeptMAGMagician").Value = share;
				ChangeEssence(character, essence);
				seen = Twice(form, character, c => "MAG " + c.MAG.Value + " (" + c.MAG.TotalValue + "): magician "
					+ c.MAGMagician + ", adept " + c.MAGAdept);
			});

			AssertSame(expected, seen);
		}

		// MAG lost to the mutation gives no points back.
		[Theory]
		[InlineData(0, 0, "ESS 6, MAG 5: ")]
		[InlineData(1, 0, "ESS 5, MAG 5: value -1, INT aug -1, Essence Loss MAG/RES max -1")]
		[InlineData(1, 5, "ESS 2, MAG 2: value -4, INT aug -2, Essence Loss MAG/RES max -4")]
		[InlineData(0, 30, "ESS 1, MAG 1: value -5, INT aug -2, Essence Loss MAG/RES max -5")]
		public void AMutantCritterPaysWithEssence(int body, int skillPoints, string expected)
		{
			string seen = null;
			FormHost.Shared.OpenChecked(MagicianInCreation, (form, character) =>
			{
				FormHost.Click(form, "mnuSpecialMutantCritter_Click");
				character.BOD.Value += body;
				character.MutantCritterBaseSkills -= skillPoints;
				seen = Twice(form, character, c => "ESS " + c.Essence + ", MAG " + c.MAG.Value + ": " + Effects(c,
					Improvement.ImprovementSource.MutantCritter, Improvement.ImprovementSource.EssenceLoss));
			});

			AssertSame(expected, seen);
		}

		// - the mutation is paid from the bought points: some of them do not survive it
		// - the field must show what the character has left
		[Theory]
		[InlineData(MagicianInCreation, "MAG", 5, 6, 0, "field 5, MAG 5, ESS 6")]
		[InlineData(MagicianInCreation, "MAG", 2, 6, 0, "field 4, MAG 4, ESS 5")]
		[InlineData(MagicianInCreation, "MAG", 3, 6, 2, "field 3, MAG 3, ESS 5")]
		[InlineData(TechnomancerInCreation, "RES", 5, 6, 0, "field 5, RES 5, ESS 6")]
		[InlineData(TechnomancerInCreation, "RES", 2, 6, 0, "field 4, RES 4, ESS 5")]
		[InlineData(TechnomancerInCreation, "RES", 3, 6, 2, "field 3, RES 3, ESS 5")]
		public void AMutantCritterShowsThePointsItKeeps(
			string fixture, string name, int start, int wanted, int skillPoints, string expected)
		{
			string seen = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				NumericUpDown field = FormHost.ControlField<NumericUpDown>(form, "nud" + name);
				Attribute attribute = character.GetAttribute(name);
				Func<Character, string> read = c =>
					"field " + field.Value + ", " + name + " " + attribute.Value + ", ESS " + c.Essence;
				field.Value = start;
				FormHost.Click(form, "mnuSpecialMutantCritter_Click");
				character.MutantCritterBaseSkills -= skillPoints;
				field.Value = wanted;
				string clicked = read(character);
				string settled = Twice(form, character, read);
				seen = settled == clicked ? clicked : clicked + " then " + settled;
			});

			AssertSame(expected, seen);
		}

		private static void AssertRedraw(string expected, string fixture, Action<Character> change,
			Func<Character, string> read)
		{
			string seen = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				change(character);
				seen = Twice(form, character, read);
			});
			AssertSame(expected, seen);
		}

		// Assert.Equal cuts off long texts.
		private static void AssertSame(string expected, string seen)
		{
			Assert.True(expected == seen, "expected: " + expected + "\nseen:     " + seen);
		}

		private static string Twice(Form form, Character character, Func<Character, string> read)
		{
			Redraw(form);
			string first = read(character);
			Redraw(form);
			string second = read(character);
			return second == first ? first : first + " then " + second;
		}

		private static void Redraw(Form form)
		{
			if (form is frmCareer)
				((frmCareer)form).UpdateCharacterInfo();
			else
				((frmCreate)form).UpdateCharacterInfo();
		}

		private static void ChangeEssence(Character character, int essence)
		{
			if (essence != 0)
				EssencePenaltyTests.ChangeEssence(character, essence);
		}

		private static void Hurt(Character character, int physical, int stun)
		{
			character.PhysicalCMFilled = physical;
			character.StunCMFilled = stun;
		}

		private static string Wounds(Character character)
		{
			return character.PhysicalCMFilled + "/" + character.PhysicalCM + ", " + character.StunCMFilled + "/"
				+ character.StunCM + ": " + Effects(character, Improvement.ImprovementSource.ConditionMonitor);
		}

		private static int KnowledgeControls(Form form)
		{
			return FormHost.ControlField<Panel>(form, "panKnowledgeSkills").Controls.Count;
		}

		private static string Flags(Character character)
		{
			return (character.MAGEnabled ? " MAG" : "") + (character.RESEnabled ? " RES" : "")
				+ (character.MagicianEnabled ? " magician" : "") + (character.AdeptEnabled ? " adept" : "")
				+ (character.TechnomancerEnabled ? " technomancer" : "");
		}

		private static string Limits(Attribute attribute)
		{
			return attribute.Value + " in " + attribute.MetatypeMinimum + "/" + attribute.MetatypeMaximum + " ("
				+ attribute.MetatypeAugmentedMaximum + ")";
		}

		private static string Effects(Character character, params Improvement.ImprovementSource[] sources)
		{
			return string.Join(", ", character.Improvements.Where(effect => sources.Contains(effect.ImproveSource))
				.GroupBy(effect => effect.SourceName + "|" + Part(" value ", effect.Value)
					+ Part(" max ", effect.Maximum) + Part(" aug ", effect.Augmented)
					+ Part(" augmax ", effect.AugmentedMaximum), effect => effect.ImprovedName)
				.Select(group => group.Key.Replace("|", " " + string.Join("/", group)).Trim()));
		}

		private static string Part(string name, int value)
		{
			return value == 0 ? "" : name + value;
		}
	}
}
