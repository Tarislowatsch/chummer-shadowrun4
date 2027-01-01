using System.Linq;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class SpellElementDetectionTests
	{
		[Theory]
		[InlineData("Indirect, Elemental", "<element>FIRE</element>", true)]
		[InlineData("Indirect, Elemental, Area", "<element select=\"text\" />", true)]
		[InlineData("Indirect, Elemental", "", false)]
		[InlineData("Indirect, Elemental", "<element />", false)]
		[InlineData("Indirect, Elemental", "<element>Fire</element>", false)]
		[InlineData("Indirect, Elemental", "<element select=\"text\">FIRE</element>", false)]
		[InlineData("Indirect, Elemental", "<element>FIRE</element><element>WATER</element>", true)]
		[InlineData("Indirect, Elemental", "<element>FIRE</element><element>FIRE</element>", false)]
		[InlineData("Indirect, Elemental", "<element>FIRE</element><element>Water</element>", false)]
		[InlineData("Indirect, Elemental", "<element>FIRE</element><element select=\"text\" />", false)]
		[InlineData("Indirect, Area", "", true)]
		[InlineData("Indirect, Area", "<element>BLAST</element>", false)]
		[InlineData("Environmental", "<element select=\"text\" />", false)]
		public void OnlyAnElementalSpellHasKnownElements(string descriptor, string element, bool fits)
		{
			string spell = SpellSamples.Spell("<descriptor>" + descriptor + "</descriptor>" + element);

			Assert.Equal(fits ? 0 : 1, SpellElements.MismatchesIn(SpellSamples.FileOf(spell)).Count());
		}

		[Fact]
		public void AMismatchNamesTheSpellAndWhatItHas()
		{
			Assert.Equal(new[] { "Bolt: Elemental, found nothing", "Clout: not Elemental, found <element>ICE</element>" },
				SpellElements.MismatchesIn(SpellSamples.FileOf(
					SpellSamples.Spell("<descriptor>Elemental</descriptor>"),
					SpellSamples.Spell("<element>ICE</element>", "Clout"))).ToArray());
		}
	}
}
