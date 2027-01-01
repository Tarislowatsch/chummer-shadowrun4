using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class SpellElementTests
	{
		[Fact]
		public void ExactlyTheElementalSpellsNameTheirElement()
		{
			FailureReport.AssertNoneInFull("Spells whose element does not fit their descriptors",
				SpellData.Files.SelectMany(file => SpellElements.MismatchesIn(file.Document)).ToArray());
		}

		// - 28 spells: a changed number needs a look into the book
		private static readonly IReadOnlyDictionary<string, int> PinnedFields =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "<element>ACID</element>", 5 },
				{ "<element>BLAST</element>", 2 },
				{ "<element>ELECTRICITY</element>", 2 },
				{ "<element>FIRE</element>", 2 },
				{ "<element>FIRE</element><element>WATER</element>", 2 },
				{ "<element>ICE</element>", 2 },
				{ "<element>LIGHT</element>", 2 },
				{ "<element>METAL</element>", 2 },
				{ "<element>SAND</element>", 2 },
				{ "<element>SMOKE</element>", 2 },
				{ "<element>SOUND</element>", 2 },
				{ "<element>WATER</element>", 2 },
				{ SpellElements.ChosenByTheUser, 1 },
			};

		[Fact]
		public void EveryElementReachesItsMeasuredSpells()
		{
			PinReport.AssertEqual("Spells per element", PinnedFields,
				SpellData.Files.SelectMany(file => SpellElements.FieldsIn(file.Document))
					.GroupBy(field => field, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}
	}
}
