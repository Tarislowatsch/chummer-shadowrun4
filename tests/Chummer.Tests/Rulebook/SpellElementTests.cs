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

		// - from the books: a changed value needs a look into them
		// - empty where the user types the element
		private static readonly IReadOnlyDictionary<string, string> PinnedElements =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Acid Stream", "ACID" },
				{ "Ball Lightning", "ELECTRICITY" },
				{ "Blizzard", "ICE" },
				{ "Boom", "BLAST" },
				{ "Corrode [Object]", "ACID" },
				{ "Dust Devil", "SAND" },
				{ "Fireball", "FIRE" },
				{ "Firewater", "FIRE, WATER" },
				{ "Flamethrower", "FIRE" },
				{ "Frag", "METAL" },
				{ "Frost", "ICE" },
				{ "Hose", "WATER" },
				{ "Laser", "LIGHT" },
				{ "Lightning Bolt", "ELECTRICITY" },
				{ "Melt [Object]", "ACID" },
				{ "Napalm", "FIRE, WATER" },
				{ "Nova", "LIGHT" },
				{ "Sandstorm", "SAND" },
				{ "Screech", "SOUND" },
				{ "Shockwave", "BLAST" },
				{ "Shred", "METAL" },
				{ "Sludge [Object]", "ACID" },
				{ "Smoke Cloud", "SMOKE" },
				{ "Soundwave", "SOUND" },
				{ "Steam", "SMOKE" },
				{ "Toxic Wave", "ACID" },
				{ "Tsunami", "WATER" },
				{ "[Element] Grenade", "" },
			};

		[Fact]
		public void EverySpellHasTheElementOfItsBook()
		{
			PinReport.AssertEqual("Elements per spell", PinnedElements,
				SpellData.Files.SelectMany(file => SpellElements.ElementsIn(file.Document))
					.GroupBy(spell => spell.Key, spell => spell.Value, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => string.Join(" | ", group), StringComparer.Ordinal));
		}
	}
}
