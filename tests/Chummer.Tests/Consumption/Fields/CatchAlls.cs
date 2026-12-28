using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Fields
{
	// - most catch-alls stand in for a null check on an optional field
	// - they swallow every other failure too, before a global handler can see it
	public static class CatchAlls
	{
		// - bare code: a "catch {" in a literal or comment is no block
		// - a when filter or a narrower type lets the rest through: not a catch-all
		private static readonly Regex CatchAll =
			new Regex(@"\bcatch\s*(\(\s*(System\s*\.\s*)?Exception(\s+\w+)?\s*\)\s*)?\{");

		// - the outermost type of each catch-all, null outside every type
		// - public so the detection tests can drive it with hand-built source
		public static IEnumerable<string> TypesIn(SourceLines source)
		{
			string bare = string.Join("\n", source.Bare);
			string[] types = SourceMembers.OutermostTypes(source);
			int line = 0;
			int scanned = 0;
			foreach (Match match in CatchAll.Matches(bare))
			{
				for (; scanned < match.Index; scanned++)
				{
					if (bare[scanned] == '\n')
						line++;
				}

				yield return types[line];
			}
		}

		// - outermost type -> catch-alls, exact
		// - a new catch-all fails here, a removed one must lower its entry
		public static readonly IReadOnlyDictionary<string, int> KnownCatchAlls =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "Armor", 11 },
				{ "ArmorMod", 11 },
				{ "Character", 67 },
				{ "CharacterOptions", 76 },
				{ "Commlink", 15 },
				{ "CommonFunctions", 1 },
				{ "Contact", 7 },
				{ "CritterPower", 4 },
				{ "Cyberware", 16 },
				{ "ExpenseLogEntry", 2 },
				{ "FormFunctions", 1 },
				{ "Gear", 45 },
				{ "GlobalOptions", 12 },
				{ "Improvement", 8 },
				{ "ImprovementManager", 1 },
				{ "InitiationGrade", 1 },
				{ "LanguageManager", 12 },
				{ "Lifestyle", 9 },
				{ "MartialArt", 1 },
				{ "MartialArtAdvantage", 1 },
				{ "MartialArtManeuver", 1 },
				{ "Metamagic", 2 },
				{ "OperatingSystem", 12 },
				{ "Power", 7 },
				{ "Quality", 4 },
				{ "Skill", 2 },
				{ "SkillGroup", 1 },
				{ "Spell", 7 },
				{ "Spirit", 6 },
				{ "SpiritControl", 1 },
				{ "CritterFormula", 1 },
				{ "TechProgram", 11 },
				{ "TechProgramOption", 7 },
				{ "Vehicle", 9 },
				{ "VehicleMod", 15 },
				{ "Weapon", 31 },
				{ "WeaponAccessory", 9 },
				{ "WeaponMod", 31 },
				{ "frmCareer", 135 },
				{ "frmCreate", 138 },
				{ "frmHistory", 1 },
				{ "frmMain", 4 },
				{ "frmMetatype", 3 },
				{ "frmOptions", 71 },
				{ "frmPrintMultiple", 1 },
				{ "frmSelectAdvancedLifestyle", 1 },
				{ "frmSelectArmor", 5 },
				{ "frmSelectArmorMod", 1 },
				{ "frmSelectCritterPower", 3 },
				{ "frmSelectCyberware", 12 },
				{ "frmSelectGear", 14 },
				{ "frmSelectItem", 1 },
				{ "frmSelectMentorSpirit", 2 },
				{ "frmSelectPACKSKit", 1 },
				{ "frmSelectPower", 4 },
				{ "frmSelectProgram", 5 },
				{ "frmSelectQuality", 5 },
				{ "frmSelectSpell", 4 },
				{ "frmSelectVehicle", 5 },
				{ "frmSelectVehicleMod", 6 },
				{ "frmSelectWeapon", 6 },
				{ "frmTest", 52 },
				{ "frmViewer", 4 },
			};

		public static IReadOnlyDictionary<string, int> All => Cached.Value;

		private static readonly Lazy<IReadOnlyDictionary<string, int>> Cached =
			new Lazy<IReadOnlyDictionary<string, int>>(() =>
			{
				return SourceCorpus.Files
					.SelectMany(file => TypesIn(file.Source)
						.Select(type => type
							?? throw new InvalidOperationException(file.Name + " has a catch-all outside every type")))
					.GroupBy(type => type, StringComparer.Ordinal)
					.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
			});
	}
}
