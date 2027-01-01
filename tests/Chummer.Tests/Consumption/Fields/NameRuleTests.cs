using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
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
				{ "gear.xml <ammocontainer />", 2 },
				{ "gear.xml <ammocontainer feed=\"belt\" />", 1 },
				{ "gear.xml <ammofor select=\"weaponcategory\" />", 45 },
				{ "gear.xml <ammofor><category>Flamethrowers</category></ammofor>", 1 },
				{ "gear.xml <ammofor><category>Grenade Launchers</category></ammofor>", 21 },
				{ "gear.xml <ammofor><category>Missile Launchers</category></ammofor>", 51 },
				{ "gear.xml <ammofor><category>Mortar Launchers</category></ammofor>", 17 },
				{ "gear.xml <ammofor><weapon>FN-AAL Gyrojet Pistol</weapon></ammofor>", 5 },
				{ "gear.xml <ammofor><weapon>Heavy Mortar</weapon></ammofor>", 17 },
				{ "gear.xml <ammofor><weapon>Howitzer</weapon></ammofor>", 17 },
				{ "weapons.xml <smartlink />", 4 },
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

		[Theory]
		[InlineData("category", "/chummer/categories/category")]
		[InlineData("weapon", "/chummer/weapons/weapon/name")]
		public void EveryAmmunitionNamesWeaponsOfTheData(string tag, string path)
		{
			string[] declared = Xml.Load(DataPaths.FilesWithPacks("weapons.xml").First())
				.SelectNodes(path).Cast<XmlNode>()
				.Select(entry => entry.InnerText).ToArray();

			FailureReport.AssertNone("These entries are not in weapons.xml",
				DataPaths.FilesWithPacks("gear.xml")
					.SelectMany(file => Xml.Load(file).SelectNodes("//ammofor/" + tag).Cast<XmlNode>())
					.Select(entry => entry.InnerText).Distinct().Except(declared).ToArray());
		}

		// - a changed line can change the rule: compare it with NameRules, then update the hash
		private static readonly IReadOnlyDictionary<string, string> PinnedCodeSites =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ammocontainer | WeaponLoader.IsInClip", "1 35CF4CB65E5150F5" },
				{ "ammofor | Gear.Create", "1 B5127EBEE636303E" },
				{ "ammofor | WeaponLoader.Fits", "1 CE11F18C01938083" },
				{ "ammofor | WeaponLoader.IsMadeFor", "4 CE67FC4E5A3DF349" },
				{ "formfitting | Character.BallisticArmorEncumbrance", "1 AA13263AFE84AF07" },
				{ "formfitting | Character.ImpactArmorEncumbrance", "1 AA13263AFE84AF07" },
				{ "formfitting | Character.TotalBallisticArmorRating", "1 BA7A800D36585210" },
				{ "formfitting | Character.TotalImpactArmorRating", "1 4681257714A9B31E" },
				{ "smartlink | Weapon.DicePool", "2 247430A40D2E9D0F" },
				{ "smartlink | Weapon.DicePoolTooltip", "2 247430A40D2E9D0F" },
			};

		[Fact]
		public void TheCodeStillAppliesTheseRules()
		{
			PinReport.AssertEqual("Code lines that apply a name rule", PinnedCodeSites,
				NameRules.CodeSites(NameRules.Rules, SourceCorpus.Files.Select(file => file.Source)));
		}

		[Fact]
		public void ThePortedGettersAreUnchanged()
		{
			PinReport.AssertEqual("Getters behind a name rule", PinnedGetters,
				SourceMembers.Fingerprints(NameRules.PortedGetters));
		}

		private static readonly IReadOnlyDictionary<string, string> PinnedGetters =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Weapon.AmmoCategory", "0963955402B3A4B6" },
			};
	}
}
