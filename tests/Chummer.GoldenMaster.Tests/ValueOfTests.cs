using System;
using System.Collections.Generic;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the filters and rules of ValueOf the precedence and unique group tests leave out
	// - each filter case keeps an entry that counts: a filter dropping everything fails too
	[Collection(AppHost.Collection)]
	public class ValueOfTests
	{
		private const Improvement.ImprovementType Reach = Improvement.ImprovementType.Reach;
		private const Improvement.ImprovementType Initiative = Improvement.ImprovementType.Initiative;
		private const Improvement.ImprovementType MatrixPasses = Improvement.ImprovementType.MatrixInitiativePass;
		private const Improvement.ImprovementType Category = Improvement.ImprovementType.SpellCategory;
		private const Improvement.ImprovementSource Gear = Improvement.ImprovementSource.Gear;
		private const Improvement.ImprovementSource Cyberware = Improvement.ImprovementSource.Cyberware;
		private const Improvement.ImprovementSource Other = Improvement.ImprovementSource.Custom;

		// - case -> result, read off the running code
		private static readonly IReadOnlyDictionary<string, string> Pinned =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "no character", "0" },
				{ "disabled", "1" },
				{ "disabled custom", "1" },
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
				{ "not add to rating", "2" },
				{ "not add to rating custom", "2" },
				// - Pistols 1, Blades 2
				{ "improved name Pistols", "1" },
				{ "improved name Pistols custom", "1" },
				{ "improved name null", "3" },
				{ "improved name null custom", "3" },
				// - reach 1 and group A 2 next to initiative 4 and group A 8
				{ "other type", "3" },
				{ "other type custom", "3" },
				{ "negative group", "-1" },
				{ "negative group custom", "-1" },
				// - ungrouped 1, precedence1 2 and 3, precedence0 4 and 2
				{ "precedence0 and precedence1", "4" },
				// - ungrouped 1, group A 2, precedence 3: group A drops out
				{ "precedence0 beside a group", "3" },
				{ "precedence1 beside a group", "3" },
				// - ungrouped 1, precedence1 3 and 2: a plain group, the sum would give 5
				{ "spell category precedence1", "4" },
				// - ungrouped 1, precedence0 3 and 2, precedence1 2 and 1: plain groups in the custom pass
				{ "precedence custom", "6" },
				// - ungrouped 1 and precedence0 3, custom 2
				{ "precedence beside custom", "5" },
			};

		[Fact]
		public void FiltersAndRulesArePinned()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>(StringComparer.Ordinal);
			actual.Add("no character", new ImprovementManager(null).ValueOf(Reach).ToString());
			foreach (bool custom in new[] { false, true })
			{
				string suffix = custom ? " custom" : "";
				Character disabled = With(custom, Entry(Reach, 1), Entry(Reach, 2));
				disabled.Improvements[1].Enabled = false;
				actual.Add("disabled" + suffix, ValueOf(disabled, Reach));

				actual.Add("matrix passes, no RES" + suffix, ValueOf(FromGear(custom, false, MatrixPasses), MatrixPasses));
				actual.Add("matrix passes, RES" + suffix, ValueOf(FromGear(custom, true, MatrixPasses), MatrixPasses));
				actual.Add("reach, RES" + suffix, ValueOf(FromGear(custom, true, Reach), Reach));

				Character rating = With(custom, Entry(Reach, 1), Entry(Reach, 2));
				rating.Improvements[0].AddToRating = true;
				actual.Add("add to rating" + suffix, ValueOf(rating, Reach, true));
				actual.Add("not add to rating" + suffix, ValueOf(rating, Reach));

				Character named = With(custom, Entry(Reach, 1, name: "Pistols"), Entry(Reach, 2, name: "Blades"));
				actual.Add("improved name Pistols" + suffix, ValueOf(named, Reach, false, "Pistols"));
				actual.Add("improved name null" + suffix, ValueOf(named, Reach));

				actual.Add("other type" + suffix, ValueOf(With(custom, Entry(Reach, 1), Entry(Reach, 2, "A"),
					Entry(Initiative, 4), Entry(Initiative, 8, "A")), Reach));
				actual.Add("negative group" + suffix,
					ValueOf(With(custom, Entry(Reach, -1, "A"), Entry(Reach, -3, "A")), Reach));
			}

			actual.Add("precedence0 and precedence1", ValueOf(With(false, Entry(Reach, 1),
				Entry(Reach, 2, "precedence1"), Entry(Reach, 3, "precedence1"),
				Entry(Reach, 4, "precedence0"), Entry(Reach, 2, "precedence0")), Reach));
			foreach (string precedence in new[] { "precedence0", "precedence1" })
			{
				actual.Add(precedence + " beside a group", ValueOf(With(false, Entry(Reach, 1), Entry(Reach, 2, "A"),
					Entry(Reach, 3, precedence)), Reach));
			}
			actual.Add("spell category precedence1", ValueOf(With(false, Entry(Category, 1),
				Entry(Category, 3, "precedence1"), Entry(Category, 2, "precedence1")), Category));
			actual.Add("precedence custom", ValueOf(With(true, Entry(Reach, 1),
				Entry(Reach, 3, "precedence0"), Entry(Reach, 2, "precedence0"),
				Entry(Reach, 2, "precedence1"), Entry(Reach, 1, "precedence1")), Reach));
			Character beside = With(false, Entry(Reach, 1), Entry(Reach, 3, "precedence0"));
			Improvement customBonus = Entry(Reach, 2);
			customBonus.Custom = true;
			beside.Improvements.Add(customBonus);
			actual.Add("precedence beside custom", ValueOf(beside, Reach));

			PinnedLines.AssertEqual("ValueOf results differ from the pin", Pinned, actual);
		}

		private static Character FromGear(bool custom, bool resonance, Improvement.ImprovementType type)
		{
			Character character = With(custom, Entry(type, 1, source: Gear), Entry(type, 2, source: Cyberware));
			character.RESEnabled = resonance;
			return character;
		}

		private static Improvement Entry(Improvement.ImprovementType type, int value, string unique = "",
			string name = "", Improvement.ImprovementSource source = Other)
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
