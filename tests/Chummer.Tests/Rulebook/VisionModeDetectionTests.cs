using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class VisionModeDetectionTests
	{
		[Theory]
		[InlineData("", true)]
		[InlineData("<vision><mode>LOWLIGHT</mode></vision>", true)]
		[InlineData("<vision><mode>LOWLIGHT</mode><mode>THERMOGRAPHIC</mode></vision>", true)]
		[InlineData("<vision select=\"text\" />", true)]
		[InlineData("<vision type=\"effect\"><mode>LOWLIGHT</mode></vision>", false)]
		[InlineData("<vision />", false)]
		[InlineData("<vision>LOWLIGHT</vision>", false)]
		[InlineData("<vision><mode>Low-Light</mode></vision>", false)]
		[InlineData("<vision><mode>LOWLIGHT</mode><mode>LOWLIGHT</mode></vision>", false)]
		[InlineData("<vision><mode>LOWLIGHT</mode><note /></vision>", false)]
		[InlineData("<vision select=\"text\"><mode>LOWLIGHT</mode></vision>", false)]
		[InlineData("<vision><mode>LOWLIGHT</mode></vision><vision><mode>ULTRASOUND</mode></vision>", false)]
		public void OnlyKnownModesOrTheMarkerPass(string vision, bool known)
		{
			Assert.Equal(known ? 0 : 1, VisionModes.MalformedIn("gear.xml", Gear("Scope", vision)).Count());
		}

		[Theory]
		[InlineData("<vision type=\"effect\"><mode>LOWLIGHT</mode></vision>", true)]
		[InlineData("<vision type=\"other\"><mode>LOWLIGHT</mode></vision>", false)]
		[InlineData("<vision><mode>LOWLIGHT</mode></vision>", false)]
		public void ASpellMarksItsModeAsAnEffect(string vision, bool known)
		{
			Assert.Equal(known ? 0 : 1,
				VisionModes.MalformedIn("spells.xml", SpellSamples.FileOf(SpellSamples.Spell(vision))).Count());
		}

		[Theory]
		[InlineData("Low-Light Vision", "", true)]
		[InlineData("Low Light", "", true)]
		[InlineData("Thermographic", "", true)]
		[InlineData("Ultrasound Sensor", "", true)]
		[InlineData("Flare Compensation", "", true)]
		[InlineData("Flare Compensation", "<vision><mode>FLARECOMP</mode></vision>", false)]
		[InlineData("Grenade: Flare", "", false)]
		[InlineData("Medkit", "", false)]
		public void AVisionNameWithoutTheFieldIsReported(string name, string vision, bool reported)
		{
			Assert.Equal(reported ? new[] { "gear.xml gear " + name } : new string[0],
				VisionModes.NamedWithoutModeIn("gear.xml", Gear(name, vision)).ToArray());
		}

		[Fact]
		public void TheModesAreListedByEntry()
		{
			Assert.Equal("[gear.xml gear Scope, LOWLIGHT, ULTRASOUND]",
				VisionModes.ModesIn("gear.xml",
					Gear("Scope", "<vision><mode>LOWLIGHT</mode><mode>ULTRASOUND</mode></vision>")).Single().ToString());
		}

		private static XmlDocument Gear(string name, string fields)
		{
			return Xml.Parse("<chummer><gears><gear><name>" + name + "</name>" + fields + "</gear></gears></chummer>");
		}
	}
}
