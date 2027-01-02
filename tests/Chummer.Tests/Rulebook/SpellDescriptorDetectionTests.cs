using System.Linq;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class SpellDescriptorDetectionTests
	{
		[Theory]
		[InlineData("Combat", "", true)]
		[InlineData("Illusion", "Obvious", false)]
		[InlineData("Health", "", false)]
		[InlineData("Geomancy Ritual", "", false)]
		public void OnlyACategoryWithDescriptorsMissesOne(string category, string descriptor,
			bool missing)
		{
			Assert.Equal(missing ? new[] { "Bolt" } : new string[0],
				SpellDescriptors.MissingIn(SpellSamples.FileOf(SpellSamples.Spell(
					"<category>" + category + "</category><descriptor>" + descriptor + "</descriptor>"))));
		}

		[Fact]
		public void AnAbsentDescriptorIsMissing()
		{
			Assert.Equal(new[] { "Bolt" }, SpellDescriptors.MissingIn(SpellSamples.FileOf(
				SpellSamples.Spell("<category>Detection</category>"))));
		}

		[Fact]
		public void EverySpellCountsOnItsSide()
		{
			Assert.Equal(new[] { "Combat: with", "Health: without" },
				SpellDescriptors.SidesIn(SpellSamples.FileOf(
					SpellSamples.Spell("<category>Combat</category><descriptor>Direct</descriptor>"),
					SpellSamples.Spell("<category>Health</category>", "Heal"))).ToArray());
		}
	}
}
