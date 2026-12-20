using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Presentation
{
	// - Domain and Infrastructure are to outlive the WinForms user interface
	// - every UI type they name is one more place that keeps them from it
	public static class UiCoupling
	{
		private const string FormsNamespace = "System.Windows.Forms";

		private static readonly Regex Name = new Regex(
			@"(?<![\w.])(?<qualifier>System\.Windows\.Forms\.|Chummer\.)?(?<name>[A-Za-z_]\w*)");

		private static readonly Regex WordBefore = new Regex(@"(?<word>\w+)(?:[>?]|\[[\s,]*\])*\s+$");

		private static readonly Regex FormsUsing = new Regex(@"^\s*using\s+(\w+\s*=\s*)?System\.Windows\.Forms\b");

		// - after any other word, a name is a member or variable that shares a type's name
		private static readonly HashSet<string> WordsBeforeAType = new HashSet<string>(StringComparer.Ordinal)
		{
			"abstract", "as", "async", "await", "case", "const", "else", "event", "extern", "in", "internal", "is",
			"new", "out", "override", "params", "private", "protected", "public", "readonly", "ref", "return",
			"sealed", "static", "this", "throw", "virtual", "volatile", "when",
		};

		private static readonly HashSet<string> FormsTypes = new HashSet<string>(
			typeof(Form).Assembly.GetExportedTypes()
				.Where(type => type.Namespace == FormsNamespace)
				.Select(type => type.Name.Split('`')[0]),
			StringComparer.Ordinal);

		// - bare code: a type in a comment or literal couples nothing
		// - public so the detection tests can drive it with hand-built source
		public static IEnumerable<string> TypesNamedIn(string bareLine, ISet<string> uiTypes)
		{
			return Name.Matches(bareLine).Cast<Match>()
				.Where(match => uiTypes.Contains(match.Groups["name"].Value) || IsFormsType(match))
				.Where(match => match.Groups["qualifier"].Success || IsTypePosition(bareLine, match))
				.Select(match => match.Groups["name"].Value);
		}

		// - keyed by outermost type and the UI type it names
		public static IEnumerable<string> PairsIn(SourceLines source, ISet<string> uiTypes)
		{
			string[] types = SourceMembers.OutermostTypes(source);
			return source.Bare.SelectMany((line, i) => TypesNamedIn(line, uiTypes)
				.Select(type => types[i] + ": " + type));
		}

		// - a leftover using hides from the reader that the file is free of WinForms
		public static bool HasIdleUsing(SourceLines source)
		{
			return source.Bare.Any(line => FormsUsing.IsMatch(line))
				&& !source.Bare.SelectMany(line => TypesNamedIn(line, NoUiTypes)).Any();
		}

		public static IReadOnlyDictionary<string, int> CountsIn(string folder)
		{
			return FilesIn(folder)
				.SelectMany(file => PairsIn(file.Source, UiTypes.Value))
				.GroupBy(pair => pair, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
		}

		public static IEnumerable<SourceCorpus.SourceFile> FilesIn(string folder)
		{
			string root = Path.Combine(DataPaths.RepoRoot, "Chummer", folder) + Path.DirectorySeparatorChar;
			return SourceCorpus.Files.Where(file => file.Path.StartsWith(root, StringComparison.Ordinal));
		}

		private static bool IsFormsType(Match match)
		{
			return FormsTypes.Contains(match.Groups["name"].Value) && match.Groups["qualifier"].Value != "Chummer.";
		}

		private static bool IsTypePosition(string line, Match match)
		{
			Match before = WordBefore.Match(line.Substring(0, match.Index));
			string word = before.Success ? before.Groups["word"].Value : null;
			bool called = line.Substring(match.Index + match.Length).TrimStart().StartsWith("(", StringComparison.Ordinal);
			return called ? word == "new" : word == null || WordsBeforeAType.Contains(word);
		}

		private static readonly ISet<string> NoUiTypes = new HashSet<string>(StringComparer.Ordinal);

		// - the forms and controls of the application, whatever their name
		private static readonly Lazy<ISet<string>> UiTypes = new Lazy<ISet<string>>(() => new HashSet<string>(
			FilesIn("UI")
				.SelectMany(file => SourceMembers.OutermostTypes(file.Source))
				.Where(type => type != null),
			StringComparer.Ordinal));

		public static readonly IReadOnlyDictionary<string, int> KnownInDomain =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "Armor: ContextMenuStrip", 1 },
				{ "Armor: TreeNode", 9 },
				{ "Armor: frmSelectNumber", 2 },
				{ "ArmorMod: TreeNode", 4 },
				{ "CatalogEntity: TreeNode", 1 },
				{ "Character: Application", 1 },
				{ "Character: ListItem", 15 },
				{ "Character: MessageBox", 1 },
				{ "Character: MessageBoxButtons", 1 },
				{ "Character: MessageBoxIcon", 1 },
				{ "Character: SortListItem", 6 },
				{ "Character: TreeNode", 20 },
				{ "Character: frmViewer", 4 },
				{ "CharacterOptions: Application", 5 },
				{ "CharacterOptions: DialogResult", 1 },
				{ "CharacterOptions: MessageBox", 3 },
				{ "CharacterOptions: MessageBoxButtons", 3 },
				{ "CharacterOptions: MessageBoxIcon", 3 },
				{ "Commlink: TreeNode", 15 },
				{ "CommonFunctions: ContextMenuStrip", 17 },
				{ "CommonFunctions: DialogResult", 1 },
				{ "CommonFunctions: MessageBox", 1 },
				{ "CommonFunctions: MessageBoxButtons", 1 },
				{ "CommonFunctions: MessageBoxIcon", 1 },
				{ "CommonFunctions: SortByName", 2 },
				{ "CommonFunctions: TreeNode", 65 },
				{ "CommonFunctions: TreeView", 7 },
				{ "CritterPower: TreeNode", 1 },
				{ "Cyberware: TreeNode", 6 },
				{ "Cyberware: frmSelectNumber", 2 },
				{ "Gear: TreeNode", 23 },
				{ "Gear: frmSelectNumber", 2 },
				{ "Gear: frmSelectWeaponCategory", 2 },
				{ "ImprovementManager: DialogResult", 13 },
				{ "ImprovementManager: ListItem", 8 },
				{ "ImprovementManager: frmSelectAttribute", 4 },
				{ "ImprovementManager: frmSelectItem", 6 },
				{ "ImprovementManager: frmSelectMentorSpirit", 4 },
				{ "ImprovementManager: frmSelectSide", 2 },
				{ "ImprovementManager: frmSelectSkill", 2 },
				{ "ImprovementManager: frmSelectSkillGroup", 2 },
				{ "ImprovementManager: frmSelectSpell", 2 },
				{ "ImprovementManager: frmSelectText", 4 },
				{ "Lifestyle: TreeNode", 1 },
				{ "MartialArt: TreeNode", 1 },
				{ "MartialArtAdvantage: TreeNode", 1 },
				{ "MartialArtManeuver: TreeNode", 1 },
				{ "Metamagic: TreeNode", 1 },
				{ "OperatingSystem: TreeNode", 5 },
				{ "Quality: TreeNode", 4 },
				{ "Spell: TreeNode", 1 },
				{ "TechProgram: TreeNode", 1 },
				{ "TechProgramOption: TreeNode", 1 },
				{ "TraditionList: ListItem", 7 },
				{ "TraditionList: SortListItem", 1 },
				{ "Vehicle: ContextMenuStrip", 5 },
				{ "Vehicle: TreeNode", 15 },
				{ "VehicleMod: TreeNode", 1 },
				{ "VehicleMod: frmSelectNumber", 2 },
				{ "Weapon: ContextMenuStrip", 3 },
				{ "Weapon: TreeNode", 7 },
				{ "WeaponAccessory: TreeNode", 1 },
				{ "WeaponMod: TreeNode", 1 },
			};

		public static readonly IReadOnlyDictionary<string, int> KnownInInfrastructure =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "CrashHandler: Application", 3 },
				{ "CrashHandler: DialogResult", 2 },
				{ "CrashHandler: MessageBox", 2 },
				{ "CrashHandler: MessageBoxButtons", 2 },
				{ "CrashHandler: MessageBoxIcon", 2 },
				{ "CrashHandler: UnhandledExceptionMode", 1 },
				{ "FileMugshotStore: Application", 4 },
				{ "GlobalOptions: Application", 2 },
				{ "GlobalOptions: frmMain", 2 },
				{ "InstallFolder: Application", 1 },
				{ "InstallFolder: DialogResult", 2 },
				{ "InstallFolder: MessageBox", 1 },
				{ "InstallFolder: MessageBoxButtons", 1 },
				{ "InstallFolder: MessageBoxIcon", 1 },
				{ "LanguageManager: Application", 6 },
				{ "LanguageManager: Button", 2 },
				{ "LanguageManager: CheckBox", 2 },
				{ "LanguageManager: ColumnHeader", 1 },
				{ "LanguageManager: Control", 1 },
				{ "LanguageManager: FlowLayoutPanel", 2 },
				{ "LanguageManager: Form", 3 },
				{ "LanguageManager: Label", 2 },
				{ "LanguageManager: ListView", 2 },
				{ "LanguageManager: MessageBox", 4 },
				{ "LanguageManager: MessageBoxButtons", 4 },
				{ "LanguageManager: MessageBoxIcon", 4 },
				{ "LanguageManager: Panel", 2 },
				{ "LanguageManager: SplitContainer", 2 },
				{ "LanguageManager: SplitterPanel", 1 },
				{ "LanguageManager: StatusStrip", 2 },
				{ "LanguageManager: TabControl", 2 },
				{ "LanguageManager: TabPage", 1 },
				{ "LanguageManager: ToolStripStatusLabel", 2 },
				{ "LanguageManager: TreeNode", 1 },
				{ "LanguageManager: TreeView", 2 },
				{ "LanguageManager: UserControl", 3 },
				{ "Platform: MessageBox", 1 },
				{ "XmlManager: Application", 5 },
			};
	}
}
