// Spike probe: load and print every fixture under net10, compare with the net48 baselines.
// usage: dotnet run --project Chummer.Net10.Probe -- <repo root> [filter]
// - PROBE_CULTURE=de-DE compares the German subset
// - writes the manifest resource names to resources.txt in the working directory
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Xml;
using Chummer;

static class Probe
{
	static readonly UTF8Encoding NoBom = new UTF8Encoding(false);

	static int Main(string[] args)
	{
		// Only Windows has a registry to isolate.
		if (System.OperatingSystem.IsWindows())
			IsolateCurrentUserRegistry();
		string root = args[0];
		// - PROBE_MRU=1 only tries the recently-used list, which writes to the registry
		if (Environment.GetEnvironmentVariable("PROBE_MRU") == "1")
		{
			try { GlobalOptions.Instance.AddToMRUList("probe.chum"); Console.WriteLine("mru ok"); }
			catch (Exception e) { Console.WriteLine("mru throws " + e.GetType().Name + " @ " + (e.StackTrace ?? "").Split('\n')[0].Trim()); }
			return 0;
		}
		string chars = Path.Combine(root, "tests", "fixtures", "characters");
		string culture = Environment.GetEnvironmentVariable("PROBE_CULTURE") ?? "en-US";
		string prints = Path.Combine(root, "tests", "fixtures", "prints", culture);
		Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo(culture);
		Console.WriteLine("language " + GlobalOptions.Instance.Language);

		var results = new Dictionary<string, int>();
		foreach (string path in Directory.EnumerateFiles(chars, "*.chum", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal))
		{
			string rel = path.Substring(chars.Length + 1);
			if (args.Length > 1 && !rel.Contains(args[1])) continue;
			string baseline = Path.Combine(prints, Path.ChangeExtension(rel, ".xml"));
			string outcome;
			try
			{
				Character character = new Character();
				character.MugshotStore = new NullMugshots();
				character.FileName = path;
				if (!File.Exists(baseline))
					continue;
				if (!character.Load())
					outcome = "load false";
				else if (!File.Exists(baseline))
					outcome = "no baseline";
				else
				{
					string actual = Format(Print(character));
					string expected = File.ReadAllText(baseline, NoBom);
					outcome = actual == expected ? "match" : "differs";
					if (outcome == "differs")
						Console.WriteLine("  " + rel + ": " + FirstDifference(expected, actual));
				}
			}
			catch (Exception e)
			{
				outcome = "throws " + e.GetType().Name;
				Console.WriteLine("  " + rel + ": " + e.GetType().Name + ": " + e.Message.Split('\n')[0] + " @ " + (e.StackTrace ?? "").Split('\n')[0].Trim());
			}
			results[outcome] = results.TryGetValue(outcome, out int n) ? n + 1 : 1;
		}
		File.WriteAllLines("resources.txt", typeof(Character).Assembly.GetManifestResourceNames().OrderBy(n => n, StringComparer.Ordinal));
		foreach (var pair in results.OrderByDescending(p => p.Value))
			Console.WriteLine(pair.Value + " " + pair.Key);
		return 0;
	}

	static string Print(Character character)
	{
		using (MemoryStream stream = new MemoryStream())
		{
			XmlTextWriter writer = new XmlTextWriter(stream, NoBom);
			writer.WriteStartDocument();
			writer.WriteStartElement("characters");
			character.PrintToStream(stream, writer);
			writer.WriteEndElement();
			writer.WriteEndDocument();
			writer.Flush();
			return NoBom.GetString(stream.ToArray());
		}
	}

	static string Format(string print)
	{
		XmlDocument document = new XmlDocument { PreserveWhitespace = true };
		document.LoadXml(print);
		XmlWriterSettings settings = new XmlWriterSettings { Indent = true, IndentChars = "\t", NewLineChars = "\n", NewLineHandling = NewLineHandling.Entitize, Encoding = NoBom };
		using (MemoryStream stream = new MemoryStream())
		{
			using (XmlWriter writer = XmlWriter.Create(stream, settings))
				document.Save(writer);
			return NoBom.GetString(stream.ToArray());
		}
	}

	static string FirstDifference(string expected, string actual)
	{
		string[] e = expected.Split('\n'), a = actual.Split('\n');
		int line = 0;
		while (line < e.Length && line < a.Length && e[line] == a[line]) line++;
		string el = line < e.Length ? e[line].Trim() : "<end>", al = line < a.Length ? a[line].Trim() : "<end>";
		return "line " + (line + 1) + " expected [" + Cut(el) + "] actual [" + Cut(al) + "]";
	}

	static string Cut(string s) => s.Length > 90 ? s.Substring(0, 90) + "…" : s;

	sealed class NullMugshots : IMugshotStore
	{
		public string Store(Majorsilence.Forms.Drawing.Image image) => "file:///mugshots/fixture.img";
	}

	// - same isolation as the golden master's AppHost: HKCU becomes an empty volatile key
	static void IsolateCurrentUserRegistry()
	{
		IntPtr hkcu = new IntPtr(unchecked((int)0x80000001));
		if (RegCreateKeyEx(hkcu, @"Software\Chummer.Net10Probe.Sandbox", 0, null, 1, 0xF003F, IntPtr.Zero, out IntPtr sandbox, out _) != 0
			|| RegDeleteTree(sandbox, null) != 0 || RegOverridePredefKey(hkcu, sandbox) != 0)
			throw new InvalidOperationException("registry sandbox failed");
	}

	[DllImport("advapi32.dll")] static extern int RegOverridePredefKey(IntPtr hKey, IntPtr hNewHKey);
	[DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegDeleteTree(IntPtr hKey, string lpSubKey);
	[DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegCreateKeyEx(IntPtr hKey, string lpSubKey, int reserved, string lpClass, int dwOptions, int samDesired, IntPtr lpSecurityAttributes, out IntPtr phkResult, out int lpdwDisposition);
}
