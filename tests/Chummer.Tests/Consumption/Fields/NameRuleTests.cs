using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class NameRuleTests
	{
		// - deliberately no allowlist: a new entry with such a name needs the field
		[Fact]
		public void EveryEntryHasTheFieldsTheCodeDecidesByName()
		{
			FailureReport.AssertNoneInFull("Fields that differ from the rule in the code",
				NameRules.Rules.SelectMany(rule => DataPaths.DataFilesWithPacksOf(rule.File)
						.SelectMany(file => NameRules.MismatchesIn(rule, file.Label, Xml.Load(file.FilePath))))
					.ToArray());
		}

		// - a rule that selects nothing would pass the check above
		// - bumping a number is only correct for a deliberate data change
		private static readonly IReadOnlyDictionary<string, int> PinnedFields =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "armor.xml <formfitting />", 6 },
			};

		[Fact]
		public void EveryFieldReachesItsMeasuredEntries()
		{
			PinReport.AssertEqual("Entries per field", PinnedFields,
				NameRules.Rules.SelectMany(rule => DataPaths.DataFilesWithPacksOf(rule.File)
						.SelectMany(file => NameRules.EntriesIn(Xml.Load(file.FilePath)))
						.Select(entry => NameRules.FieldOf(rule, entry))
						.Where(field => field != null)
						.Select(field => rule.File + " " + field))
					.GroupBy(field => field, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal));
		}

		// - a changed line can change the rule: compare it with NameRules, then update the hash
		private static readonly IReadOnlyDictionary<string, string> PinnedCodeSites =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "formfitting | Character.BallisticArmorEncumbrance", "1 AA13263AFE84AF07" },
				{ "formfitting | Character.ImpactArmorEncumbrance", "1 AA13263AFE84AF07" },
				{ "formfitting | Character.TotalBallisticArmorRating", "1 BA7A800D36585210" },
				{ "formfitting | Character.TotalImpactArmorRating", "1 4681257714A9B31E" },
			};

		[Fact]
		public void TheCodeStillAppliesTheseRules()
		{
			PinReport.AssertEqual("Code lines that apply a name rule", PinnedCodeSites,
				NameRules.CodeSites(NameRules.Rules, SourceCorpus.Files.Select(file => file.Source)));
		}
	}
}
