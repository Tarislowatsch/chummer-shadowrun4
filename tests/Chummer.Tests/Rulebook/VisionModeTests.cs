using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	public class VisionModeTests
	{
		// - from the books: a changed value needs a look into them
		private static readonly IReadOnlyDictionary<string, string> PinnedModes =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "bioware.xml bioware Cat's Eyes", "LOWLIGHT" },
				{ "bioware.xml bioware Troll's Eyes", "THERMOGRAPHIC" },
				{ "critterpowers.xml power Enhanced Senses", "" },
				{ "cyberware.xml cyberware Flare Compensation", "FLARECOMP" },
				{ "cyberware.xml cyberware Flare Compensation (2050)", "FLARECOMP" },
				{ "cyberware.xml cyberware Low-Light (2050)", "LOWLIGHT" },
				{ "cyberware.xml cyberware Low-Light Vision", "LOWLIGHT" },
				{ "cyberware.xml cyberware Thermographic (2050)", "THERMOGRAPHIC" },
				{ "cyberware.xml cyberware Thermographic Vision", "THERMOGRAPHIC" },
				{ "cyberware.xml cyberware Ultrasound Sensor", "ULTRASOUND" },
				{ "gear.xml gear Flare Compensation", "FLARECOMP" },
				{ "gear.xml gear Low Light", "LOWLIGHT" },
				{ "gear.xml gear Low-Light, Binoculars (2050)", "LOWLIGHT" },
				{ "gear.xml gear Low-Light, Goggles (2050)", "LOWLIGHT" },
				{ "gear.xml gear Thermographic", "THERMOGRAPHIC" },
				{ "gear.xml gear Thermographic, Binoculars (2050)", "THERMOGRAPHIC" },
				{ "gear.xml gear Thermographic, Goggles (2050)", "THERMOGRAPHIC" },
				{ "gear.xml gear Ultrasound", "ULTRASOUND" },
				{ "powers.xml power Improved Sense", "" },
				{ "qualities.xml quality Biosonar", "ULTRASOUND" },
				{ "qualities.xml quality Low-Light Vision", "LOWLIGHT" },
				{ "qualities.xml quality Night Vision", "LOWLIGHT" },
				{ "qualities.xml quality Thermographic Vision", "THERMOGRAPHIC" },
				{ "spells.xml spell Night Vision", "effect LOWLIGHT" },
				{ "spells.xml spell Thermographic Vision", "effect THERMOGRAPHIC" },
				{ "weapons.xml mod Camera Upgrade, Flare Compensation", "FLARECOMP" },
				{ "weapons.xml mod Camera Upgrade, Low Light", "LOWLIGHT" },
				{ "weapons.xml mod Camera Upgrade, Thermographic", "THERMOGRAPHIC" },
				{ "weapons.xml mod Camera Upgrade, Ultrasound", "ULTRASOUND" },
			};

		private const string EnhancementPack = "custom content/Audio and Vision Enhancement Options/";

		private const string Sharper = "sharper sight, no other mode";
		private const string Device = "a sensor, a light or a film, nobody sees through it";
		private const string OtherSense = "another sense than sight, or sight under water";

		private static readonly IReadOnlyDictionary<string, string> NamedWithoutMode =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ EnhancementPack + "override_audioandvisionenhancements_gear.xml gear Vision Enhancement", Sharper },
				{ EnhancementPack + "override_visionenhancements_gear.xml gear Vision Enhancement", Sharper },
				{ "bioware.xml bioware Echolocation", OtherSense },
				{ "bioware.xml bioware Thermosense Organs", OtherSense },
				{ "cyberware.xml cyberware Microscopic Vision", Sharper },
				{ "cyberware.xml cyberware Vision Enhancement", Sharper },
				{ "cyberware.xml cyberware Vision Magnification", Sharper },
				{ "cyberware.xml cyberware Vision Magnification (2050)", Sharper },
				{ "gear.xml gear Infrared Film (25 shots)", Device },
				{ "gear.xml gear Laser Trip Beam, Infrared", Device },
				{ "gear.xml gear Security Lighting, Active Infrared", Device },
				{ "gear.xml gear Sonar, Active", Device },
				{ "gear.xml gear Sonar, Passive", Device },
				{ "gear.xml gear Vision Enhancement", Sharper },
				{ "gear.xml gear Vision Magnification", Sharper },
				{ "qualities.xml quality Broad Auditory System (Ultrasound)", OtherSense },
				{ "qualities.xml quality Underwater Vision", OtherSense },
				{ "weapons.xml accessory Flashlight, Infrared", Device },
				{ "weapons.xml accessory Flashlight, Low-Light", Device },
				{ "weapons.xml mod Camera Upgrade, Vision Enhancement Rating 1", Sharper },
				{ "weapons.xml mod Camera Upgrade, Vision Enhancement Rating 2", Sharper },
				{ "weapons.xml mod Camera Upgrade, Vision Enhancement Rating 3", Sharper },
				{ "weapons.xml mod Camera Upgrade, Vision Magnification", Sharper },
				{ "weapons.xml mod Flashlight, Infrared", Device },
				{ "weapons.xml mod Flashlight, Low-Light", Device },
			};

		[Fact]
		public void EveryEntryHasTheModesOfItsBook()
		{
			PinReport.AssertEqual("Vision modes per entry", PinnedModes,
				InEveryFile(VisionModes.ModesIn).ToDictionary(entry => entry.Key, entry => entry.Value,
					StringComparer.Ordinal));
		}

		[Fact]
		public void EveryFieldHasAKnownForm()
		{
			FailureReport.AssertNoneInFull("Fields that are neither known modes nor the marker",
				InEveryFile(VisionModes.MalformedIn).ToArray());
		}

		[Fact]
		public void EveryEntryNamedLikeAVisionModeHasOneOrAReason()
		{
			PinReport.AssertEqual("Entries named like a vision mode, without the field", NamedWithoutMode,
				InEveryFile(VisionModes.NamedWithoutModeIn).ToDictionary(key => key,
					key => NamedWithoutMode.TryGetValue(key, out string reason) ? reason : "no reason",
					StringComparer.Ordinal));
		}

		private static IEnumerable<T> InEveryFile<T>(Func<string, XmlDocument, IEnumerable<T>> read)
		{
			return DataPaths.DataFilesWithPacks.SelectMany(file => read(file.Label, Xml.Load(file.FilePath)));
		}
	}
}
