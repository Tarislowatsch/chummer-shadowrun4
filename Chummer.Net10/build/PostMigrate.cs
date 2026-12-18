// Spike: the API differences majorsilence-migrate leaves in the generated copy of Chummer/.
// usage: dotnet run PostMigrate.cs -- <migrated Chummer folder>
// - every rule must hit at least once: a rule that stops matching fails the build
using System.Text;
using System.Text.RegularExpressions;

string root = args[0];
var hits = new Dictionary<string, int>();

// UpdateControls also matches the untranslated text: an idle migrator must fail here.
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

// - the migrator puts a using alias after top-level delegates, where C# rejects it
foreach (string file in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
	Patch(Path.GetRelativePath(root, file), "late using alias",
		@"\A((?:(?!namespace )[\s\S])*?\r?\n(?:public )?delegate [^\n]*\n[\s\S]*?)(using \w+ = [\w.]+;\r?\n)",
		"$2$1");

foreach (string file in Directory.EnumerateFiles(root, "*.Designer.cs", SearchOption.AllDirectories))
{
	string relative = Path.GetRelativePath(root, file);
	// - Majorsilence types AfterCheck and BeforeCheck as EventHandler<T>
	Patch(relative, "check events", @"\.(AfterCheck|BeforeCheck) \+= new Majorsilence\.Forms\.TreeView(Cancel)?EventHandler\(",
		".$1 += new System.EventHandler<Majorsilence.Forms.TreeView$2EventArgs>(");
	// - WinForms sizes status labels to their text: the recorded Size is stale
	// - Majorsilence keeps it and cuts "BP Remaining" off
	Patch(relative, "status label size", @"(?m)^[ \t]*this\.(?:tss\w+|toolStripStatusLabel\d+)\.Size = new System\.Drawing\.Size\(\d+, \d+\);\r?\n", "");
}

// - a Majorsilence Form is no Control: UpdateControls takes the child collection
string language = Path.Combine("Infrastructure", "clsLanguageManager.cs");
Patch(language, "UpdateControls", @"private void UpdateControls\(Control objParent\)",
	"private void UpdateControls(System.Collections.IEnumerable objControls)");
Patch(language, "UpdateControls", @"objParent\.Controls\.OfType", "objControls.OfType");
Patch(language, "UpdateControls", @"UpdateControls\((\w+)\);", "UpdateControls($1.Controls);");
// - WinForms tabs read & as a mnemonic prefix: en-us writes "Vehicles && Drones"
// - Majorsilence shows tab text literally
Patch(language, "tab ampersand", @"tabPage\.Text = GetString\(tabPage\.Tag\.ToString\(\)\);",
	@"tabPage.Text = GetString(tabPage.Tag.ToString()).Replace(""&&"", ""&"");");

// - off Windows Registry.CurrentUser is null: these two start steps would throw
// - stand-in for the real fix in the sources (P8-07)
Patch("Program.cs", "registry at start", @"(ObsoleteRegistryValues\.DeleteFromCurrentUser|InstallFolder\.WarnIfReadOnly)\(\);",
	"if (System.OperatingSystem.IsWindows()) $1();");

// - the recently-used list writes without a catch: off Windows it keeps nothing instead
// - frmMain reads it on opening: without this the main window throws
string options = Path.Combine("Infrastructure", "GlobalOptions.cs");
Patch(options, "registry mru", @"(?m)^(\t+)(RegistryKey objRegistry = Registry\.CurrentUser\.CreateSubKey\(""Software\\\\Chummer""\);)(?=\r?\n\s*int i = 0;)",
	"$1if (Registry.CurrentUser == null)\n$1\treturn;\n$1$2");
Patch(options, "registry mru", @"(?m)^(\t+)(RegistryKey objRegistry = Registry\.CurrentUser\.CreateSubKey\(""Software\\\\Chummer""\);)(\r?\n)(\s*List<string> lstFiles = new List<string>\(\);)",
	"$4$3$1if (Registry.CurrentUser == null)\n$1\treturn lstFiles;\n$1$2");

// - the options dialog writes its settings without a catch: off Windows OK would throw
// - GlobalOptions gets the values first: they still hold for the session
Patch(Path.Combine("UI", "Main", "frmOptions.cs"), "registry options",
	@"(?m)^(\t+)(RegistryKey objRegistry = Registry\.CurrentUser\.CreateSubKey\(""Software\\\\Chummer""\);)(?=\r?\n\s*objRegistry\.SetValue\(""language"")",
	"$1if (Registry.CurrentUser == null)\n$1\treturn;\n$1$2");

// - .NET Core forbids xsl:include by default: every sheet includes its Base.xslt
// - XsltSettings.Default as before: no document(), no script
foreach (string form in new[] { "frmViewer.cs", "frmExport.cs" })
	Patch(Path.Combine("UI", "Main", form), "xslt include",
		@"objXSLTransform\.Load\((Application\.StartupPath[^;]*?)\);",
		"objXSLTransform.Load($1, System.Xml.Xsl.XsltSettings.Default, new System.Xml.XmlUrlResolver());");

// - Majorsilence never shows DocumentStream: DocumentText does
string viewer = Path.Combine("UI", "Main", "frmViewer.cs");
Patch(viewer, "viewer document", @"webBrowser1\.DocumentStream = objStream;",
	"webBrowser1.DocumentText = new StreamReader(objStream).ReadToEnd();");

// - .NET Core has no delegate BeginInvoke: the form queues the refresh instead
// - also keeps the WebView on its own thread
Patch(viewer, "viewer refresh", @"objRefreshDelegate\.BeginInvoke\(null, null\);",
	"BeginInvoke(objRefreshDelegate);");

// - the Linux WebView backend (WPE WebKit) crashes in our process: use the system browser
// - the Mono path already does this
// - IsMono itself stays: frmCareer keys its charts on it
Patch(Path.Combine("Infrastructure", "clsPlatform.cs"), "external browser",
	@"(?m)^(\t+)(public static readonly bool IsMono = [^\r\n]*)(\r?\n)",
	"$1$2$3$3$1/// <summary>\n$1/// True when the character sheet opens in the system browser instead of the embedded viewer.\n$1/// </summary>\n$1public static bool UsesExternalBrowser => IsMono || System.OperatingSystem.IsLinux();$3");
Patch(viewer, "external browser", @"Platform\.IsMono\b", "Platform.UsesExternalBrowser");
// - without the browser the viewer shrinks to its toolbar
Patch(viewer, "external browser", @"(?m)^(\t+)Controls\.Remove\(webBrowser1\);",
	"$0\n$1ClientSize = new System.Drawing.Size(ClientSize.Width, webBrowser1.Top);");

// - the MDI area keeps a maximized child too tall: see Spike/MdiNoScroll.cs
Patch(Path.Combine("UI", "Main", "frmMain.cs"), "mdi no scroll",
	@"(?m)^(\t+)InitializeComponent\(\);(\r?\n)",
	"$0$1InstallMdiNoScroll();$2");

string[] rules = { "late using alias", "check events", "UpdateControls", "tab ampersand", "registry at start", "registry mru", "registry options", "xslt include", "viewer document", "viewer refresh", "external browser", "status label size", "mdi no scroll" };
foreach (string rule in rules)
	Console.WriteLine($"PostMigrate: {rule} {hits.GetValueOrDefault(rule)}");
string missing = string.Join(", ", rules.Where(rule => !hits.ContainsKey(rule)));
if (missing != "")
{
	Console.Error.WriteLine($"PostMigrate: no match for {missing}");
	return 1;
}
return 0;
