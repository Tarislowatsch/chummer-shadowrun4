// Spike: the API differences majorsilence-migrate leaves in the generated copy of Chummer/.
// usage: dotnet run PostMigrate.cs -- <migrated Chummer folder>
// - every rule must hit at least once: a rule that stops matching fails the build
using System.Text;
using System.Text.RegularExpressions;

string root = args[0];
var hits = new Dictionary<string, int>();

// Two rules also match the untranslated text: an idle migrator must fail here.
if (!File.ReadAllText(Path.Combine(root, "Program.cs")).Contains("using Majorsilence.Forms;"))
{
	Console.Error.WriteLine("PostMigrate: Program.cs is not migrated, majorsilence-migrate did nothing");
	return 1;
}

void Patch(string relativePath, string rule, string pattern, string replacement)
{
	string path = Path.Combine(root, relativePath);
	byte[] raw = File.ReadAllBytes(path);
	bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
	string text = new UTF8Encoding(false).GetString(raw, bom ? 3 : 0, raw.Length - (bom ? 3 : 0));
	int count = Regex.Matches(text, pattern).Count;
	if (count == 0)
		return;
	text = Regex.Replace(text, pattern, replacement);
	File.WriteAllText(path, text, new UTF8Encoding(bom));
	hits[rule] = hits.GetValueOrDefault(rule) + count;
}

foreach (string file in Directory.EnumerateFiles(root, "*.Designer.cs", SearchOption.AllDirectories))
{
	string relative = Path.GetRelativePath(root, file);
	// - Majorsilence types AfterCheck and BeforeCheck as EventHandler<T>
	Patch(relative, "check events", @"\.(AfterCheck|BeforeCheck) \+= new Majorsilence\.Forms\.TreeView(Cancel)?EventHandler\(",
		".$1 += new System.EventHandler<Majorsilence.Forms.TreeView$2EventArgs>(");
}

// - a Majorsilence Form is no Control: UpdateControls takes the child collection
string language = Path.Combine("Infrastructure", "clsLanguageManager.cs");
Patch(language, "UpdateControls", @"private void UpdateControls\(Control objParent\)",
	"private void UpdateControls(System.Collections.IEnumerable objControls)");
Patch(language, "UpdateControls", @"objParent\.Controls\.OfType", "objControls.OfType");
Patch(language, "UpdateControls", @"UpdateControls\((\w+)\);", "UpdateControls($1.Controls);");

// - the migrator misses the global:: spelling: images must come back as Majorsilence types
Patch(Path.Combine("Properties", "Resources.Designer.cs"), "resource manager",
	@"global::System\.Resources\.ResourceManager", "global::Majorsilence.Forms.ComponentResourceManager");

string[] rules = { "check events", "UpdateControls", "resource manager" };
foreach (string rule in rules)
	Console.WriteLine($"PostMigrate: {rule} {hits.GetValueOrDefault(rule)}");
string missing = string.Join(", ", rules.Where(rule => !hits.ContainsKey(rule)));
if (missing != "")
{
	Console.Error.WriteLine($"PostMigrate: no match for {missing}");
	return 1;
}
return 0;
