using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class SpecCategoryTests
	{
		// - a listed spec never earns the +2 in that language
		// - exact: a fixed translation must leave this list in the same change
		private static readonly IReadOnlyDictionary<string, string> KnownMismatches =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
			};

		// Empty: no language translates the Spellcasting specs today.
		private static readonly IReadOnlyDictionary<string, string> KnownSpellMismatches =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
			};

		// - exact: a new literal needs its spec checked by hand first
		private static readonly string[] PinnedLiteralSpecs =
		{
			"Exotic Ranged Weapon: Flamethrowers",
			"Exotic Ranged Weapon: Laser Weapons",
		};

		[Fact]
		public void EveryWeaponSpecShowsLikeItsCategory()
		{
			IReadOnlyDictionary<string, string> actual = SpecCategories.Mismatches(TranslationReferences.AllEntries,
				Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "weapons.xml")));

			PinReport.AssertEqual("Spec and category translations", KnownMismatches, actual);
		}

		[Fact]
		public void EverySpellcastingSpecShowsItsEnglishCategory()
		{
			IReadOnlyDictionary<string, string> actual = SpecCategories.SpellMismatches(TranslationReferences.AllEntries,
				Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "spells.xml")));

			PinReport.AssertEqual("Spellcasting spec translations", KnownSpellMismatches, actual);
		}

		[Fact]
		public void LiteralSpecsArePinned()
		{
			Assert.Equal(PinnedLiteralSpecs, LiteralSpecs());
		}

		[Fact]
		public void EverySpecLiteralNamesItsSkill()
		{
			Assert.Equal(0, SourceCorpus.Files.Sum(file => SpecCategories.UnpairedLiteralSpecs(file.Source.JoinedCode)));
		}

		// A literal its skill does not offer would miss in English too.
		[Fact]
		public void EveryLiteralSpecIsOfferedByItsSkill()
		{
			HashSet<string> offered = new HashSet<string>(Xml.Load(Path.Combine(DataPaths.ChummerDataDir, "skills.xml"))
				.SelectNodes("/chummer/skills/skill/specs/spec").Cast<XmlNode>()
				.Select(spec => spec.ParentNode.ParentNode["name"].InnerText + ": " + spec.InnerText), StringComparer.Ordinal);
			string[] missing = LiteralSpecs().Where(spec => !offered.Contains(spec)).ToArray();

			FailureReport.AssertNone("These skills do not offer their literal spec", missing, spec => spec);
		}

		// Updating a hash is only correct after re-reading the rules above against the member.
		private static readonly IReadOnlyDictionary<string, string> PinnedFingerprints =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Spell.DicePool", "0AEE245D9A9DC0C9" },
				{ "Spell.DicePoolTooltip", "12C47B5E5B283DFC" },
				{ "Weapon.DicePool", "F1C4BABF2C52D5E5" },
				{ "Weapon.DicePoolTooltip", "3F644F9DC7411D15" },
				{ "Weapon.FindSkill", "2751B37DED7913B6" },
				{ "Weapon.RequiredSkill", "49E4EB003C5DD8F4" },
				{ "Weapon.ShownSpec", "4F9FA6A0AE8D4A94" },
			};

		[Fact]
		public void DicePoolUnchangedSinceTheRulesWereWritten()
		{
			PinReport.AssertEqual("Dice pool fingerprints", PinnedFingerprints,
				SourceMembers.Fingerprints(PinnedFingerprints.Keys.ToArray()));
		}

		// - every file: a split spreads the weapon code over several
		private static IReadOnlyList<string> LiteralSpecs()
		{
			return SourceCorpus.Files
				.SelectMany(file => SpecCategories.LiteralSpecs(file.Source.JoinedCode))
				.Distinct(StringComparer.Ordinal)
				.OrderBy(spec => spec, StringComparer.Ordinal)
				.ToArray();
		}
	}
}
