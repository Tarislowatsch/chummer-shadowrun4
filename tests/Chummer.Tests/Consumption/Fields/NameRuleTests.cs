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
				{ "gear.xml <ammofor select=\"weaponcategory\" />", 45 },
				{ "gear.xml <ammofor><category>Grenade Launchers</category></ammofor>", 21 },
				{ "gear.xml <ammofor><category>Missile Launchers</category></ammofor>", 51 },
				{ "gear.xml <ammofor><category>Mortar Launchers</category></ammofor>", 17 },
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

		[Fact]
		public void EveryAmmunitionNamesADeclaredWeaponCategory()
		{
			string[] declared = Xml.Load(DataPaths.FilesWithPacks("weapons.xml").First())
				.SelectNodes("/chummer/categories/category").Cast<XmlNode>()
				.Select(category => category.InnerText).ToArray();

			FailureReport.AssertNone("These categories are not in weapons.xml",
				DataPaths.FilesWithPacks("gear.xml")
					.SelectMany(path => Xml.Load(path).SelectNodes("//ammofor/category").Cast<XmlNode>())
					.Select(category => category.InnerText).Distinct().Except(declared).ToArray());
		}

		// - a changed line can change the rule: compare it with NameRules, then update the hash
		private static readonly IReadOnlyDictionary<string, string> PinnedCodeSites =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "ammocontainer | frmCareer.cmdReloadWeapon_Click", "2 1760F2A0D3CDB6FB" },
				{ "ammofor | Gear.Create", "1 B5127EBEE636303E" },
				{ "ammofor | frmCareer.cmdReloadVehicleWeapon_Click", "8 4B739CA4CE1F11D5" },
				{ "ammofor | frmCareer.cmdReloadWeapon_Click", "12 88AB3DAB0C83DE85" },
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
