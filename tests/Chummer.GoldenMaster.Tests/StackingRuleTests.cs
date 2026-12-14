using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - every case runs through the copies of the stacking rule and their tooltips
	// - each filter case keeps an entry that counts: a filter dropping everything fails too
	[Collection(AppHost.Collection)]
	public class StackingRuleTests
	{
		private const Improvement.ImprovementType Reach = Improvement.ImprovementType.Reach;
		private const Improvement.ImprovementType Initiative = Improvement.ImprovementType.Initiative;
		private const Improvement.ImprovementType MatrixPasses = Improvement.ImprovementType.MatrixInitiativePass;
		private const Improvement.ImprovementType Category = Improvement.ImprovementType.SpellCategory;
		private const Improvement.ImprovementSource Gear = Improvement.ImprovementSource.Gear;
		private const Improvement.ImprovementSource Cyberware = Improvement.ImprovementSource.Cyberware;
		private const Improvement.ImprovementSource Source = Improvement.ImprovementSource.Custom;

		// - case -> ValueOf, AttributeModifiers, AttributeValueModifiers, DicePoolModifiers
		// - the entries of each case stand in Cases below
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "two groups", "8 8 8 8" },
				{ "two groups custom", "8 8 8 1" },
				{ "disabled", "1 1 1 1" },
				{ "disabled custom", "1 1 1 1" },
				// - the attribute copies ignore AddToRating
				{ "add to rating", "2 3 3 2" },
				{ "add to rating custom", "2 3 3 2" },
				{ "other name", "1 1 1 1" },
				{ "other name custom", "1 1 1 1" },
				{ "other type", "3 3 3 3" },
				{ "other type custom", "3 3 3 1" },
				{ "negative group", "-1 -1 -1 -1" },
				// - the custom pass of DicePoolModifiers compares each group with "": every group drops out
				{ "negative group custom", "-1 -1 -1 0" },
				// - DicePoolModifiers lets precedence replace the ungrouped sum without comparing
				{ "precedence0 below ungrouped", "3 3 3 1" },
				{ "precedence1 below ungrouped", "3 3 3 1" },
				{ "precedence0 and precedence1", "4 4 4 4" },
				// - AttributeValueModifiers has no custom pass: precedence decides there too
				{ "precedence0 and precedence1 custom", "8 8 4 1" },
				{ "precedence0 beside a group", "3 3 3 3" },
				{ "precedence1 beside a group", "3 3 3 3" },
				{ "precedence2", "4 4 4 4" },
				{ "precedence beside custom", "5 5 3 5" },
			};

		// - case -> Attribute.ToolTip, the text twin of AttributeModifiers
		private static readonly IReadOnlyDictionary<string, string> PinnedToolTips =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "two groups", "REA (1) + Ungrouped1 (1) + A3 (3) + B4 (4)" },
				{ "two groups custom", "REA (1) + Ungrouped1 (1) + A3 (3) + B4 (4)" },
				{ "disabled", "REA (1) + Ungrouped1 (1)" },
				{ "disabled custom", "REA (1) + Ungrouped1 (1)" },
				{ "add to rating", "REA (1) + Ungrouped1 (1) + Ungrouped2 (2)" },
				{ "add to rating custom", "REA (1) + Ungrouped1 (1) + Ungrouped2 (2)" },
				{ "other name", "REA (1) + Ungrouped1 (1)" },
				{ "other name custom", "REA (1) + Ungrouped1 (1)" },
				{ "other type", "REA (1) + Ungrouped1 (1) + A2 (2)" },
				{ "other type custom", "REA (1) + Ungrouped1 (1) + A2 (2)" },
				{ "negative group", "REA (1) + A-1 (-1)" },
				{ "negative group custom", "REA (1) + A-1 (-1)" },
				{ "precedence0 below ungrouped", "REA (1) + Ungrouped2 (2) + Ungrouped1 (1)" },
				{ "precedence1 below ungrouped", "REA (1) + Ungrouped2 (2) + Ungrouped1 (1)" },
				{ "precedence0 and precedence1", "REA (1) + precedence04 (4)" },
				{ "precedence0 and precedence1 custom", "REA (1) + Ungrouped1 (1) + precedence13 (3) + precedence04 (4)" },
				{ "precedence0 beside a group", "REA (1) + precedence03 (3)" },
				{ "precedence1 beside a group", "REA (1) + precedence13 (3)" },
				{ "precedence2", "REA (1) + Ungrouped1 (1) + precedence23 (3)" },
				{ "precedence beside custom", "REA (1) + precedence03 (3) + Ungrouped2 (2)" },
			};

		// - case -> the attribute part it reads
		// - the armor cases are not in the data: they hold what the old copies did
		private static readonly IReadOnlyDictionary<string, string> PinnedAttributeParts =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "value and base, AttributeModifiers", "3" },
				{ "value and base, AttributeValueModifiers", "2" },
				{ "rating 2", "6" },
				// - the base value spares no armor penalty: precedence drops it
				{ "armor penalty on base, precedence0", "3" },
				// - the custom pass spares none either: it stays where the loop met it
				{ "armor penalty custom, tooltip", "REA (1) + -1 (-1) + A2 (2)" },
				{ "value and base, tooltip", "REA (1) + 1 (1) + 2 (2)" },
				{ "armor penalty, precedence0", "2 | REA (1) + precedence03 (3) + -1 (-1)" },
				// - a tie goes to precedence
				{ "precedence0 tie with ungrouped, tooltip", "REA (1) + precedence02 (2)" },
			};

		// - ValueOf alone: its parameters and its special cases
		private static readonly IReadOnlyDictionary<string, string> PinnedValueOf =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "no character", "0" },
				// - gear 1 and cyberware 2
				{ "matrix passes, no RES", "3" },
				{ "matrix passes, no RES custom", "3" },
				{ "matrix passes, RES", "2" },
				{ "matrix passes, RES custom", "2" },
				{ "reach, RES", "3" },
				{ "reach, RES custom", "3" },
				// - 1 adds to the rating, 2 does not
				{ "add to rating", "1" },
				{ "add to rating custom", "1" },
				// - Pistols 1, Blades 2
				{ "improved name null", "3" },
				{ "improved name null custom", "3" },
				// - SpellCategory treats precedence1 as a plain group: summing would give 5
				{ "spell category precedence1", "4" },
			};

		// - case -> Skill.DicePoolModifiersTooltip, the text twin of DicePoolModifiers
		private static readonly IReadOnlyDictionary<string, string> PinnedSkillToolTips =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "two groups", " + Ungrouped1 (1) + A3 (3) + B4 (4)" },
				{ "two groups custom", " + Ungrouped1 (1)" },
				{ "disabled", " + Ungrouped1 (1)" },
				{ "disabled custom", " + Ungrouped1 (1)" },
				{ "add to rating", " + Ungrouped2 (2)" },
				{ "add to rating custom", " + Ungrouped2 (2)" },
				{ "other name", " + Ungrouped1 (1)" },
				{ "other name custom", " + Ungrouped1 (1)" },
				{ "other type", " + Ungrouped1 (1) + A2 (2)" },
				{ "other type custom", " + Ungrouped1 (1)" },
				{ "negative group", " + A-1 (-1)" },
				{ "negative group custom", "" },
				{ "precedence0 below ungrouped", " + precedence01 (1)" },
				{ "precedence1 below ungrouped", " + precedence11 (1)" },
				{ "precedence0 and precedence1", " + precedence04 (4)" },
				{ "precedence0 and precedence1 custom", " + Ungrouped1 (1)" },
				{ "precedence0 beside a group", " + precedence03 (3)" },
				{ "precedence1 beside a group", " + precedence13 (3)" },
				{ "precedence2", " + Ungrouped1 (1) + precedence23 (3)" },
				{ "precedence beside custom", " + precedence03 (3) + Ungrouped2 (2)" },
			};

		// - case -> DicePoolModifiers | DicePoolModifiersTooltip, for the targets only skills know
		// - every case starts with Skill 1 on the skill itself
		private static readonly IReadOnlyDictionary<string, string> PinnedSkillTargets =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				// - the tooltip leaves out a bonus of 0
				{ "zero bonus", "1 | + Skill1 (1)" },
				{ "zero bonus custom", "1 | + Skill1 (1)" },
				{ "skill group", "3 | + Skill1 (1) + SkillGroup2 (2)" },
				{ "skill group custom", "3 | + Skill1 (1) + SkillGroup2 (2)" },
				{ "skill group excluded", "1 | + Skill1 (1)" },
				{ "skill group excluded custom", "1 | + Skill1 (1)" },
				// - unlike RatingModifiers, the dice pool excludes by skill name only
				{ "skill group excluded by category", "3 | + Skill1 (1) + SkillGroup2 (2)" },
				{ "skill group excluded by category custom", "3 | + Skill1 (1) + SkillGroup2 (2)" },
				{ "skill group grouped", "3 | + Skill1 (1) + SkillGroup2 (2)" },
				{ "skill group grouped custom", "3 | + Skill1 (1) + SkillGroup2 (2)" },
				{ "skill category", "3 | + Skill1 (1) + SkillCategory2 (2)" },
				{ "skill category custom", "3 | + Skill1 (1) + SkillCategory2 (2)" },
				{ "skill category excluded", "1 | + Skill1 (1)" },
				{ "skill category excluded custom", "1 | + Skill1 (1)" },
				{ "skill category grouped", "2 | + SkillCategory2 (2)" },
				{ "skill category grouped custom", "3 | + Skill1 (1) + SkillCategory2 (2)" },
				{ "skill attribute", "3 | + Skill1 (1) + SkillAttribute2 (2)" },
				{ "skill attribute custom", "3 | + Skill1 (1) + SkillAttribute2 (2)" },
				{ "skill attribute excluded", "1 | + Skill1 (1)" },
				{ "skill attribute excluded custom", "1 | + Skill1 (1)" },
				{ "skill attribute grouped", "2 | + SkillAttribute2 (2)" },
				{ "skill attribute grouped custom", "3 | + Skill1 (1) + SkillAttribute2 (2)" },
				// - of equal entries the first is listed
				{ "precedence0 tie", "2 | + SkillCategory2 (2)" },
				{ "precedence0 tie custom", "5 | + Skill1 (1) + SkillCategory2 (2) + SkillAttribute2 (2)" },
				{ "enhanced articulation", "3 | + Skill1 (1) + EnhancedArticulation2 (2)" },
				{ "enhanced articulation custom", "3 | + Skill1 (1) + EnhancedArticulation2 (2)" },
				{ "enhanced articulation, BOD skill", "3 | + Skill1 (1) + EnhancedArticulation2 (2)" },
				{ "enhanced articulation, BOD skill custom", "3 | + Skill1 (1) + EnhancedArticulation2 (2)" },
				{ "enhanced articulation, REA skill", "3 | + Skill1 (1) + EnhancedArticulation2 (2)" },
				{ "enhanced articulation, REA skill custom", "3 | + Skill1 (1) + EnhancedArticulation2 (2)" },
				{ "enhanced articulation, STR skill", "3 | + Skill1 (1) + EnhancedArticulation2 (2)" },
				{ "enhanced articulation, STR skill custom", "3 | + Skill1 (1) + EnhancedArticulation2 (2)" },
				{ "enhanced articulation, INT skill", "1 | + Skill1 (1)" },
				{ "enhanced articulation, INT skill custom", "1 | + Skill1 (1)" },
				// - an exotic skill never groups
				{ "exotic", "3 | + Skill1 (1) + Skill2 (2)" },
				{ "exotic custom", "3 | + Skill1 (1) + Skill2 (2)" },
			};

		// - tooltips whose entries do not add up to the value: none since the copies share one pass
		// - an entry here must stay apart, or the guard fails
		private static readonly string[] KnownSumsApart =
		{
		};

		private sealed class Copy
		{
			internal Improvement.ImprovementType Type;
			internal string Target;
			internal Func<Character, string> Read;
		}

		// The tooltip reads the same improvements: it builds them through this copy.
		private static readonly Copy AttributeModifiers = new Copy
		{
			Type = Improvement.ImprovementType.Attribute, Target = "REA",
			Read = character => character.REA.AttributeModifiers.ToString(),
		};

		private static readonly Copy AttributeValueModifiers = new Copy
		{
			Type = Improvement.ImprovementType.Attribute, Target = "REABase",
			Read = character => character.REA.AttributeValueModifiers.ToString(),
		};

		private static readonly Copy DicePoolModifiers = new Copy
		{
			Type = Improvement.ImprovementType.Skill, Target = "Disguise",
			Read = character => Disguise(character).DicePoolModifiers.ToString(),
		};

		private static readonly Copy[] Copies =
		{
			new Copy
			{
				Type = Reach, Target = "Pistols",
				Read = character => new ImprovementManager(character).ValueOf(Reach, false, "Pistols").ToString(),
			},
			AttributeModifiers,
			AttributeValueModifiers,
			DicePoolModifiers,
		};

		private sealed class Spec
		{
			internal int Value;
			internal string Unique = "";
			internal bool Custom;
			internal bool Disabled;
			internal bool AddToRating;
			internal bool OtherName;
			internal bool OtherType;

			internal Spec With(Action<Spec> change)
			{
				Spec copy = (Spec)MemberwiseClone();
				change(copy);
				return copy;
			}
		}

		private static readonly KeyValuePair<string, Spec[]>[] Cases =
		{
			Case("two groups", S(1), S(2, "A"), S(3, "A"), S(4, "B")),
			Case("disabled", S(1), S(2).With(spec => spec.Disabled = true)),
			Case("add to rating", S(1).With(spec => spec.AddToRating = true), S(2)),
			Case("other name", S(1), S(2).With(spec => spec.OtherName = true)),
			Case("other type", S(1), S(2, "A"), S(4).With(spec => spec.OtherType = true),
				S(8, "A").With(spec => spec.OtherType = true)),
			Case("negative group", S(-1, "A"), S(-3, "A")),
			Case("precedence0 below ungrouped", S(2), S(1), S(1, "precedence0")),
			Case("precedence1 below ungrouped", S(2), S(1), S(1, "precedence1")),
			Case("precedence0 and precedence1", S(1), S(2, "precedence1"), S(3, "precedence1"),
				S(4, "precedence0"), S(2, "precedence0")),
			Case("precedence0 beside a group", S(1), S(2, "A"), S(3, "precedence0")),
			Case("precedence1 beside a group", S(1), S(2, "A"), S(3, "precedence1")),
			Case("precedence2", S(1), S(2, "precedence2"), S(3, "precedence2")),
			Case("precedence beside custom", S(1), S(3, "precedence0"), S(2).With(spec => spec.Custom = true)),
		};

		// The custom pass repeats the filters and the groups: these cases run there too.
		private static readonly string[] AlsoCustom =
		{
			"two groups", "disabled", "add to rating", "other name", "other type", "negative group",
			"precedence0 and precedence1",
		};

		[Fact]
		public void EveryCopyIsPinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			Dictionary<string, string> toolTips = new Dictionary<string, string>(StringComparer.Ordinal);
			Dictionary<string, string> skillToolTips = new Dictionary<string, string>(StringComparer.Ordinal);
			SumCheck sums = new SumCheck();
			foreach (KeyValuePair<string, Spec[]> entry in Cases.Concat(CustomCases()))
			{
				actual.Add(entry.Key, string.Join(" ", Copies.Select(copy => copy.Read(Built(copy, entry.Value)))));
				Attribute reaction = Built(AttributeModifiers, entry.Value).REA;
				string toolTip = reaction.ToolTip();
				toolTips.Add(entry.Key, toolTip);
				sums.Check(entry.Key, toolTip, 1, reaction.AttributeModifiers);
				Attribute baseReaction = Built(AttributeValueModifiers, entry.Value).REA;
				sums.Check("base " + entry.Key, baseReaction.ToolTip(), 1, baseReaction.AttributeModifiers);

				Skill disguise = Disguise(Built(DicePoolModifiers, entry.Value));
				string skillToolTip = disguise.DicePoolModifiersTooltip;
				skillToolTips.Add(entry.Key, skillToolTip);
				sums.Check("skill " + entry.Key, skillToolTip, 0, disguise.DicePoolModifiers);
			}

			PinnedLines.AssertEqual("Stacking copies differ from the pin", Pinned, actual);
			PinnedLines.AssertEqual("Attribute tooltips differ from the pin", PinnedToolTips, toolTips);
			PinnedLines.AssertEqual("Skill tooltips differ from the pin", PinnedSkillToolTips, skillToolTips);
			sums.AssertOnlyKnownApart();
		}

		[Fact]
		public void SkillTargetsArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			SumCheck sums = new SumCheck();
			foreach (bool custom in new[] { false, true })
			{
				foreach (KeyValuePair<string, Func<Character, Skill>> entry in SkillTargetCases)
				{
					string name = entry.Key + (custom ? " custom" : "");
					Character character = new Character();
					Skill skill = entry.Value(character);
					foreach (Improvement improvement in character.Improvements)
						improvement.Custom = custom;
					string toolTip = skill.DicePoolModifiersTooltip;
					actual.Add(name, skill.DicePoolModifiers + " |" + toolTip);
					sums.Check(name, toolTip, 0, skill.DicePoolModifiers);
				}
			}

			PinnedLines.AssertEqual("Skill targets differ from the pin", PinnedSkillTargets, actual);
			sums.AssertOnlyKnownApart();
		}

		[Fact]
		public void SkillRatingTargetsArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, Func<Character, Skill>> entry in SkillTargetCases)
			{
				Character character = new Character();
				Skill skill = entry.Value(character);
				foreach (Improvement improvement in character.Improvements)
					improvement.AddToRating = true;
				// - a dice pool entry and a disabled one on the skill itself: neither counts
				Improvement own = character.Improvements[0];
				Improvement pool = T(own.ImproveType, own.ImprovedName, 8);
				Improvement disabled = T(own.ImproveType, own.ImprovedName, 16);
				disabled.AddToRating = true;
				disabled.Enabled = false;
				character.Improvements.Add(pool);
				character.Improvements.Add(disabled);
				actual.Add(entry.Key, skill.RatingModifiers.ToString(CultureInfo.InvariantCulture));
			}

			PinnedLines.AssertEqual("Skill rating targets differ from the pin", PinnedSkillRatings, actual);
		}

		// - case -> RatingModifiers, with every entry of the case added to the rating
		private static readonly IReadOnlyDictionary<string, string> PinnedSkillRatings =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "zero bonus", "1" },
				{ "skill group", "3" },
				{ "skill group excluded", "1" },
				// - the dice pool keeps this group: it checks the skill name only
				{ "skill group excluded by category", "1" },
				{ "skill group grouped", "3" },
				{ "skill category", "3" },
				{ "skill category excluded", "1" },
				{ "skill category grouped", "3" },
				{ "skill attribute", "3" },
				{ "skill attribute excluded", "1" },
				{ "skill attribute grouped", "3" },
				// - the rating stacks no group
				{ "precedence0 tie", "5" },
				{ "enhanced articulation", "3" },
				{ "enhanced articulation, BOD skill", "3" },
				{ "enhanced articulation, REA skill", "3" },
				{ "enhanced articulation, STR skill", "3" },
				{ "enhanced articulation, INT skill", "1" },
				{ "exotic", "3" },
			};

		// - Gymnastics: AGI, Physical Active, Athletics
		// - Disguise: INT
		private static readonly KeyValuePair<string, Func<Character, Skill>>[] SkillTargetCases =
		{
			Target("zero bonus", Gymnastics, T(Improvement.ImprovementType.Skill, "Gymnastics", 0)),
			Target("skill group", Gymnastics, T(SkillGroup, "Athletics", 2), T(SkillGroup, "Stealth", 4)),
			Target("skill group excluded", Gymnastics, T(SkillGroup, "Athletics", 2, exclude: "Gymnastics")),
			Target("skill group excluded by category", Gymnastics,
				T(SkillGroup, "Athletics", 2, exclude: "Physical Active")),
			Target("skill group grouped", Gymnastics, T(SkillGroup, "Athletics", 2, "precedence0")),
			Target("skill category", Gymnastics, T(SkillCategory, "Physical Active", 2), T(SkillCategory, "Combat Active", 4)),
			Target("skill category excluded", Gymnastics, T(SkillCategory, "Physical Active", 2, exclude: "Gymnastics")),
			Target("skill category grouped", Gymnastics, T(SkillCategory, "Physical Active", 2, "precedence0")),
			Target("skill attribute", Gymnastics, T(SkillAttribute, "AGI", 2), T(SkillAttribute, "INT", 4)),
			Target("skill attribute excluded", Gymnastics, T(SkillAttribute, "AGI", 2, exclude: "Gymnastics")),
			Target("skill attribute grouped", Gymnastics, T(SkillAttribute, "AGI", 2, "precedence0")),
			Target("precedence0 tie", Gymnastics, T(SkillCategory, "Physical Active", 2, "precedence0"),
				T(SkillAttribute, "AGI", 2, "precedence0")),
			Target("enhanced articulation", Gymnastics, T(Improvement.ImprovementType.EnhancedArticulation, "", 2)),
			Target("enhanced articulation, BOD skill", character => Physical(character, "BOD"),
				T(Improvement.ImprovementType.EnhancedArticulation, "", 2)),
			Target("enhanced articulation, REA skill", character => Physical(character, "REA"),
				T(Improvement.ImprovementType.EnhancedArticulation, "", 2)),
			Target("enhanced articulation, STR skill", character => Physical(character, "STR"),
				T(Improvement.ImprovementType.EnhancedArticulation, "", 2)),
			Target("enhanced articulation, INT skill", character => Disguise(character),
				T(Improvement.ImprovementType.EnhancedArticulation, "", 2)),
			Target("exotic", Gyrojet, T(Improvement.ImprovementType.Skill, "Exotic Ranged Weapon", 4),
				T(Improvement.ImprovementType.Skill, "Exotic Ranged Weapon (Gyrojet)", 2, "precedence0")),
		};

		private const Improvement.ImprovementType SkillGroup = Improvement.ImprovementType.SkillGroup;
		private const Improvement.ImprovementType SkillCategory = Improvement.ImprovementType.SkillCategory;
		private const Improvement.ImprovementType SkillAttribute = Improvement.ImprovementType.SkillAttribute;

		private static KeyValuePair<string, Func<Character, Skill>> Target(string name, Func<Character, Skill> skill,
			params Improvement[] entries)
		{
			return new KeyValuePair<string, Func<Character, Skill>>(name, character =>
			{
				Skill built = skill(character);
				string own = built.ExoticSkill ? built.Name + " (" + built.Specialization + ")" : built.Name;
				character.Improvements.Add(T(Improvement.ImprovementType.Skill, own, 1));
				foreach (Improvement entry in entries)
				{
					Improvement copy = T(entry.ImproveType, entry.ImprovedName, entry.Value, entry.UniqueName, entry.Exclude);
					copy.SourceName = entry.SourceName;
					character.Improvements.Add(copy);
				}
				return built;
			});
		}

		private static Improvement T(Improvement.ImprovementType type, string target, int value, string unique = "",
			string exclude = "")
		{
			Improvement improvement = ProbeObjects.NewImprovement(type, target, unique, value, Source,
				type.ToString() + value, false);
			improvement.Exclude = exclude;
			return improvement;
		}

		private static Skill Disguise(Character character)
		{
			Skill skill = ProbeObjects.NewSkill(character, "Disguise", "INT", false, 1, "");
			skill.SkillCategory = "Physical Active";
			skill.SkillGroup = "Stealth";
			return skill;
		}

		private static Skill Gymnastics(Character character)
		{
			return Physical(character, "AGI");
		}

		private static Skill Physical(Character character, string attribute)
		{
			Skill skill = ProbeObjects.NewSkill(character, "Gymnastics", attribute, false, 1, "");
			skill.SkillCategory = "Physical Active";
			skill.SkillGroup = "Athletics";
			return skill;
		}

		private static Skill Gyrojet(Character character)
		{
			Skill skill = ProbeObjects.NewSkill(character, "Exotic Ranged Weapon", "AGI", true, 1, "Gyrojet");
			skill.SkillCategory = "Combat Active";
			return skill;
		}

		// Value and text come from one pass: the listed entries add up to the value.
		private sealed class SumCheck
		{
			private readonly List<string> _checked = new List<string>();
			private readonly List<string> _apart = new List<string>();

			// The attribute tooltip opens with the attribute's own value: skip it.
			internal void Check(string name, string toolTip, int skip, int value)
			{
				_checked.Add(name);
				int listed = Regex.Matches(toolTip, @"\((-?\d+)\)").Cast<Match>().Skip(skip)
					.Sum(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
				if (listed != value)
					_apart.Add(name + ": " + toolTip + " against " + value);
			}

			// Called last: a changed tooltip first shows its ready-made pin lines.
			internal void AssertOnlyKnownApart()
			{
				List<string> unknown = _apart.Where(line => !KnownSumsApart.Any(known => line.StartsWith(known + ": ",
					StringComparison.Ordinal))).ToList();
				List<string> healed = KnownSumsApart.Where(known => _checked.Contains(known)
					&& !_apart.Any(line => line.StartsWith(known + ": ", StringComparison.Ordinal))).ToList();
				Assert.True(unknown.Count == 0, "Tooltip entries do not add up:\n" + string.Join("\n", unknown));
				Assert.True(healed.Count == 0, "Known apart, now adding up:\n" + string.Join("\n", healed));
			}
		}

		[Fact]
		public void AttributePartsArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			Character both = With(false, Entry(AttributeType, 1, name: "REA"), Entry(AttributeType, 2, name: "REABase"));
			actual.Add("value and base, AttributeModifiers", both.REA.AttributeModifiers.ToString());
			actual.Add("value and base, AttributeValueModifiers", both.REA.AttributeValueModifiers.ToString());

			Character rating = With(false, Entry(AttributeType, 3, name: "REA"));
			rating.Improvements[0].Rating = 2;
			actual.Add("rating 2", rating.REA.AttributeModifiers.ToString());

			Character baseArmor = With(false, Entry(AttributeType, -1, name: "REABase", source: Armor),
				Entry(AttributeType, 3, "precedence0", "REABase"));
			actual.Add("armor penalty on base, precedence0", baseArmor.REA.AttributeValueModifiers.ToString());

			Character customArmor = With(true, Entry(AttributeType, -1, name: "REA", source: Armor),
				Entry(AttributeType, 2, "A", "REA"));
			actual.Add("armor penalty custom, tooltip", customArmor.REA.ToolTip());
			actual.Add("value and base, tooltip", both.REA.ToolTip());

			Character armor = With(false, Entry(AttributeType, -1, name: "REA", source: Armor),
				Entry(AttributeType, 3, "precedence0", "REA"));
			actual.Add("armor penalty, precedence0", armor.REA.AttributeModifiers + " | " + armor.REA.ToolTip());

			Character tie = With(false, Entry(AttributeType, 2, name: "REA"), Entry(AttributeType, 2, "precedence0", "REA"));
			actual.Add("precedence0 tie with ungrouped, tooltip", tie.REA.ToolTip());

			PinnedLines.AssertEqual("Attribute parts differ from the pin", PinnedAttributeParts, actual);
		}

		[Fact]
		public void UnknownModeThrows()
		{
			ArgumentOutOfRangeException thrown = Assert.Throws<ArgumentOutOfRangeException>(
				() => new StackingRule().Apply((StackingRule.Mode)99, null));
			Assert.Equal("eMode", thrown.ParamName);
		}

		private const Improvement.ImprovementType AttributeType = Improvement.ImprovementType.Attribute;
		private const Improvement.ImprovementSource Armor = Improvement.ImprovementSource.ArmorEncumbrance;

		[Fact]
		public void ValueOfParametersArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			actual.Add("no character", new ImprovementManager(null).ValueOf(Reach).ToString());
			foreach (bool custom in new[] { false, true })
			{
				string suffix = custom ? " custom" : "";
				actual.Add("matrix passes, no RES" + suffix, ValueOf(FromGear(custom, false, MatrixPasses), MatrixPasses));
				actual.Add("matrix passes, RES" + suffix, ValueOf(FromGear(custom, true, MatrixPasses), MatrixPasses));
				actual.Add("reach, RES" + suffix, ValueOf(FromGear(custom, true, Reach), Reach));

				Character rating = With(custom, Entry(Reach, 1), Entry(Reach, 2));
				rating.Improvements[0].AddToRating = true;
				actual.Add("add to rating" + suffix, ValueOf(rating, Reach, true));

				Character named = With(custom, Entry(Reach, 1, name: "Pistols"), Entry(Reach, 2, name: "Blades"));
				actual.Add("improved name null" + suffix, ValueOf(named, Reach));
			}
			actual.Add("spell category precedence1", ValueOf(With(false, Entry(Category, 1),
				Entry(Category, 3, "precedence1"), Entry(Category, 2, "precedence1")), Category));

			PinnedLines.AssertEqual("ValueOf results differ from the pin", PinnedValueOf, actual);
		}

		private static IEnumerable<KeyValuePair<string, Spec[]>> CustomCases()
		{
			return Cases.Where(entry => AlsoCustom.Contains(entry.Key)).Select(entry => Case(entry.Key + " custom",
				entry.Value.Select(spec => spec.With(custom => custom.Custom = true)).ToArray()));
		}

		private static Character Built(Copy copy, Spec[] specs)
		{
			Character character = new Character();
			foreach (Spec spec in specs)
			{
				Improvement improvement = ProbeObjects.NewImprovement(spec.OtherType ? Initiative : copy.Type,
					spec.OtherName ? "Other" : copy.Target, spec.Unique, spec.Value, Source,
					(spec.Unique == "" ? "Ungrouped" : spec.Unique) + spec.Value, spec.Custom);
				improvement.Enabled = !spec.Disabled;
				improvement.AddToRating = spec.AddToRating;
				character.Improvements.Add(improvement);
			}
			return character;
		}

		private static KeyValuePair<string, Spec[]> Case(string name, params Spec[] specs)
		{
			return new KeyValuePair<string, Spec[]>(name, specs);
		}

		private static Spec S(int value, string unique = "")
		{
			return new Spec { Value = value, Unique = unique };
		}

		private static Character FromGear(bool custom, bool resonance, Improvement.ImprovementType type)
		{
			Character character = With(custom, Entry(type, 1, source: Gear), Entry(type, 2, source: Cyberware));
			character.RESEnabled = resonance;
			return character;
		}

		private static Improvement Entry(Improvement.ImprovementType type, int value, string unique = "",
			string name = "", Improvement.ImprovementSource source = Source)
		{
			return ProbeObjects.NewImprovement(type, name, unique, value, source, unique + value, false);
		}

		private static Character With(bool custom, params Improvement[] improvements)
		{
			Character character = new Character();
			foreach (Improvement improvement in improvements)
			{
				improvement.Custom = custom;
				character.Improvements.Add(improvement);
			}
			return character;
		}

		private static string ValueOf(Character character, Improvement.ImprovementType type,
			bool addToRating = false, string improvedName = null)
		{
			return new ImprovementManager(character).ValueOf(type, addToRating, improvedName).ToString();
		}
	}
}
