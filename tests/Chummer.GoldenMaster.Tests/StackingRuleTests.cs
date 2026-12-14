using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - every case runs through the four copies of the stacking rule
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

		private static readonly Copy[] Copies =
		{
			new Copy
			{
				Type = Reach, Target = "Pistols",
				Read = character => new ImprovementManager(character).ValueOf(Reach, false, "Pistols").ToString(),
			},
			AttributeModifiers,
			new Copy
			{
				Type = Improvement.ImprovementType.Attribute, Target = "REABase",
				Read = character => character.REA.AttributeValueModifiers.ToString(),
			},
			new Copy
			{
				Type = Improvement.ImprovementType.Skill, Target = "Disguise",
				Read = character => ProbeObjects.NewSkill(character, "Disguise", "INT", false, 1, "")
					.DicePoolModifiers.ToString(),
			},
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
			List<string> sumsApart = new List<string>();
			foreach (KeyValuePair<string, Spec[]> entry in Cases.Concat(CustomCases()))
			{
				actual.Add(entry.Key, string.Join(" ", Copies.Select(copy => copy.Read(Built(copy, entry.Value)))));
				Attribute reaction = Built(AttributeModifiers, entry.Value).REA;
				string toolTip = reaction.ToolTip();
				toolTips.Add(entry.Key, toolTip);
				if (ListedSum(toolTip) != reaction.AttributeModifiers)
					sumsApart.Add(entry.Key + ": " + toolTip + " against " + reaction.AttributeModifiers);
			}

			PinnedLines.AssertEqual("Stacking copies differ from the pin", Pinned, actual);
			PinnedLines.AssertEqual("Attribute tooltips differ from the pin", PinnedToolTips, toolTips);
			// - value and text must not drift apart when the four copies are merged
			// - last: a changed tooltip first shows its ready-made pin lines
			Assert.True(sumsApart.Count == 0, "Tooltip entries do not add up:\n" + string.Join("\n", sumsApart));
		}

		// The first number is the attribute's own value, the rest are the listed modifiers.
		private static int ListedSum(string toolTip)
		{
			return Regex.Matches(toolTip, @"\((-?\d+)\)").Cast<Match>().Skip(1)
				.Sum(match => int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
		}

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
