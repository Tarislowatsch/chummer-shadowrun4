using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class LoaderConversionTests
	{
		// - deliberately no allowlist: every value converts today
		[Fact]
		public void EveryDirectlyConvertedValueConverts()
		{
			string[] failures = LoaderConversions.Corpora
				.SelectMany(corpus => corpus.Files().SelectMany(path => LoaderConversions.FailuresIn(Path.GetFileName(path),
					Xml.Load(path), corpus, LoaderConversions.ApplicationConversions)))
				.ToArray();

			FailureReport.AssertNone("Values a loader converts directly", failures);
		}

		// - key "type corpus: path": a new conversion or a dropped null check fails here first
		private static readonly IReadOnlyDictionary<string, int> PinnedConversionSites =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "CritterPower critters: metavariants/metavariant/powers/power/@rating (if present)", 1 },
				{ "CritterPower critters: powers/power/@rating (if present)", 1 },
				{ "CritterPower qualities: powers/power/@rating (if present)", 1 },
				{ "CritterPower vessels: powers/power/@rating (if present)", 1 },
				{ "SpiritControl critters: skills/knowledge/@rating", 3 },
				{ "frmCareer vessels: agimin", 1 },
				{ "frmCareer vessels: bodmin", 1 },
				{ "frmCareer vessels: reamin", 1 },
				{ "frmCareer vessels: strmin", 1 },
				{ "frmCreate kits: .//gears/gear/qty (if present)", 1 },
				{ "frmCreate kits: .//gears/gear/rating (if present)", 1 },
				{ "frmCreate kits: armors/armor/mods/mod/rating (if present)", 1 },
				{ "frmCreate kits: attributes/*", 1 },
				{ "frmCreate kits: biowares/bioware/rating (if present)", 1 },
				{ "frmCreate kits: cyberwares/cyberware/cyberwares/cyberware/rating (if present)", 1 },
				{ "frmCreate kits: cyberwares/cyberware/rating (if present)", 1 },
				{ "frmCreate kits: knowledgeskills/skill/rating", 2 },
				{ "frmCreate kits: lifestyles/lifestyle/cost", 1 },
				{ "frmCreate kits: lifestyles/lifestyle/dice", 1 },
				{ "frmCreate kits: lifestyles/lifestyle/months", 1 },
				{ "frmCreate kits: lifestyles/lifestyle/multiplier", 1 },
				{ "frmCreate kits: martialarts/martialart/rating", 1 },
				{ "frmCreate kits: nuyenbp (if present)", 1 },
				{ "frmCreate kits: powers/power/rating (if present)", 1 },
				{ "frmCreate kits: programs/program/options/option/rating (if present)", 1 },
				{ "frmCreate kits: programs/program/rating (if present)", 1 },
				{ "frmCreate kits: selectmartialart/@rating (if present)", 1 },
				{ "frmCreate kits: skills/skill/rating", 4 },
				{ "frmCreate kits: skills/skillgroup/rating", 2 },
				{ "frmCreate kits: spirits/spirit/force", 1 },
				{ "frmCreate kits: spirits/spirit/services", 1 },
				{ "frmCreate kits: vehicles/vehicle/gears/gear/qty (if present)", 1 },
				{ "frmCreate kits: vehicles/vehicle/gears/gear/rating (if present)", 1 },
				{ "frmCreate kits: vehicles/vehicle/mods/mod/rating (if present)", 1 },
				{ "frmMetatype critters: bp", 1 },
				{ "frmMetatype critters: essmax (digit before D6)", 1 },
				{ "frmMetatype critters: metavariants/metavariant/bp", 1 },
				{ "frmMetatype critters: skills/knowledge/@rating", 3 },
				{ "frmSelectPACKSKit kits: attributes/*", 1 },
				{ "frmSelectPACKSKit kits: selectmartialart/@rating (if present)", 1 },
				{ "frmTest critters: skills/knowledge/@rating", 3 },
			};

		[Fact]
		public void TheLoadersConvertTheMeasuredFields()
		{
			PinReport.AssertEqual("Direct conversions per loader", PinnedConversionSites,
				LoaderConversions.ApplicationConversions
					.GroupBy(conversion => SourceCorpus.TypeAt(conversion.Site) + " " + conversion.Description,
						StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}

		// - a caller with another kind of node needs a scope in LoaderConversions and a rule in CrossFileReferences
		private static readonly IReadOnlyDictionary<string, int> PinnedGrantCalls =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "SpiritControl.CreateCritter: CritterPower.AddGranted(objCharacter, objXmlCritter)", 1 },
				{ "SpiritControl.CreateCritter: TechProgram.AddGranted(objCharacter, objXmlCritter, Convert.ToInt32(nudForce.Value))", 1 },
				{ "frmCareer.cmdAddQuality_Click: CritterPower.AddGranted(_objCharacter, objXmlQuality)", 1 },
				{ "frmCareer.mnuSpecialPossessInanimate_Click: CritterPower.AddGranted(objMerge, objSelected)", 1 },
				{ "frmCreate.cmdAddQuality_Click: CritterPower.AddGranted(_objCharacter, objXmlQuality)", 1 },
				{ "frmMetatype.cboCategory_SelectedIndexChanged: CritterPower.AddGranted(_objCharacter, objXmlCritter)", 1 },
				{ "frmMetatype.cboCategory_SelectedIndexChanged: CritterPower.AddGranted(_objCharacter, objXmlMetavariant)", 1 },
				{ "frmMetatype.cboCategory_SelectedIndexChanged: TechProgram.AddGranted(_objCharacter, objXmlCritter, Convert.ToInt32(nudForce.Value))", 1 },
				{ "frmTest.TestQuality: CritterPower.AddGranted(_objCharacter, objXmlCritter)", 1 },
				{ "frmTest.TestQuality: TechProgram.AddGranted(_objCharacter, objXmlCritter, intForce)", 1 },
			};

		[Fact]
		public void EveryCallerOfAddGrantedIsKnown()
		{
			PinReport.AssertEqual("Callers of AddGranted", PinnedGrantCalls,
				SourceCorpus.Files.SelectMany(file => LoaderConversions.GrantCalls(file.Source))
					.GroupBy(call => call, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}

		// - summed over base files and packs: an empty path would make the check vacuous
		// - a 0 marks a path the code converts but no data sets: the first value becomes visible
		private static readonly IReadOnlyDictionary<string, int> PinnedValueCounts =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "critters: bp", 570 },
				{ "critters: essmax (digit before D6)", 11 },
				{ "critters: metavariants/metavariant/bp", 127 },
				{ "critters: metavariants/metavariant/powers/power/@rating", 0 },
				{ "critters: powers/power/@rating", 185 },
				{ "critters: skills/knowledge/@rating", 2 },
				{ "kits: .//gears/gear/qty", 115 },
				{ "kits: .//gears/gear/rating", 137 },
				{ "kits: armors/armor/mods/mod/rating", 6 },
				{ "kits: attributes/*", 179 },
				{ "kits: biowares/bioware/rating", 20 },
				{ "kits: cyberwares/cyberware/cyberwares/cyberware/rating", 8 },
				{ "kits: cyberwares/cyberware/rating", 17 },
				{ "kits: knowledgeskills/skill/rating", 0 },
				{ "kits: lifestyles/lifestyle/cost", 0 },
				{ "kits: lifestyles/lifestyle/dice", 0 },
				{ "kits: lifestyles/lifestyle/months", 0 },
				{ "kits: lifestyles/lifestyle/multiplier", 0 },
				{ "kits: martialarts/martialart/rating", 0 },
				{ "kits: nuyenbp", 61 },
				{ "kits: powers/power/rating", 27 },
				{ "kits: programs/program/options/option/rating", 0 },
				{ "kits: programs/program/rating", 35 },
				{ "kits: selectmartialart/@rating", 0 },
				{ "kits: skills/skill/rating", 149 },
				{ "kits: skills/skillgroup/rating", 13 },
				{ "kits: spirits/spirit/force", 3 },
				{ "kits: spirits/spirit/services", 3 },
				{ "kits: vehicles/vehicle/gears/gear/qty", 6 },
				{ "kits: vehicles/vehicle/gears/gear/rating", 0 },
				{ "kits: vehicles/vehicle/mods/mod/rating", 5 },
				{ "qualities: powers/power/@rating", 0 },
				{ "vessels: agimin", 3 },
				{ "vessels: bodmin", 3 },
				{ "vessels: powers/power/@rating", 4 },
				{ "vessels: reamin", 3 },
				{ "vessels: strmin", 3 },
			};

		[Fact]
		public void EveryConvertedPathReachesTheMeasuredValues()
		{
			Dictionary<string, int> actual = LoaderConversions.ApplicationConversions
				.GroupBy(conversion => conversion.DataKey, StringComparer.Ordinal)
				.ToDictionary(
					group => group.Key,
					group =>
					{
						LoaderConversions.Conversion first = group.First();
						return first.Corpus.Files().Sum(file => LoaderConversions.ValuesIn(Xml.Load(file),
							first.Corpus.ItemXPath, first.Path, first.Form, group.Any(conversion => !conversion.Guarded)).Count());
					},
					StringComparer.Ordinal);

			PinReport.AssertEqual("Values per converted path", PinnedValueCounts, actual);
		}

		// - key "file path": a loop over the same path outside every scope, converting its variable
		private static readonly IReadOnlyDictionary<string, int> KnownUnscannedLoops =
			new Dictionary<string, int>(StringComparer.Ordinal);

		[Fact]
		public void EveryLoopOverAConvertedPathIsScanned()
		{
			PinReport.AssertEqual("Loops outside the scopes that convert their variable", KnownUnscannedLoops,
				LoaderConversions.ApplicationUnscannedLoops()
					.Select(loop => loop.Substring(0, loop.IndexOf(':')) + loop.Substring(loop.IndexOf(' ')))
					.GroupBy(key => key, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}
	}
}
