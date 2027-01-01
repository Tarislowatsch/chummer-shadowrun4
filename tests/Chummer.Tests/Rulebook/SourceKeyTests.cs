using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Rulebook
{
	// - the sourceid rules of docs/EXPORT-FORMAT.md, built here without the app's code
	// - an external tool builds the same keys from the data files alone
	public class SourceKeyTests
	{
		private const string Separator = "|";
		private const string PrintedKeys = "//sourceid | //metatype_sourceid | //metavariant_sourceid";

		private static readonly Lazy<IReadOnlyList<string>> Keys = new Lazy<IReadOnlyList<string>>(() =>
			DataPaths.TopLevelRuleXmlFiles().SelectMany(path => KeysOf(Xml.Load(path))).ToArray());

		[Fact]
		public void EveryKeyIsUnique()
		{
			FailureReport.AssertNone("Entries of the data files share a key",
				Keys.Value.GroupBy(key => key, StringComparer.Ordinal).Where(same => same.Count() > 1)
					.Select(same => same.Key).ToArray());
		}

		// The contract promises a tool that it needs no trimming and no normalization.
		[Fact]
		public void EveryKeyIsPlainText()
		{
			FailureReport.AssertNone("Names or categories hold a separator, stray blanks or decomposed characters",
				DataPaths.TopLevelRuleXmlFiles().SelectMany(path => Entries(Xml.Load(path)))
					.SelectMany(entry => new[] { entry["name"].InnerText, CategoryOf(entry) })
					.Where(text => text.Contains(Separator) || text != text.Trim() || text.Contains("  ")
						|| text.Any(letter => char.IsWhiteSpace(letter) && letter != ' ')
						|| !text.IsNormalized(NormalizationForm.FormC))
					.ToArray());
		}

		// - a renamed or recategorized entry breaks the link an external tool has stored
		// - update the pin only together with a line in changelog.txt that names the entry
		[Fact]
		public void TheSetOfKeysIsPinned()
		{
			string[] sorted = Keys.Value.OrderBy(key => key, StringComparer.Ordinal).ToArray();

			Assert.Equal("6850 7706B09F1E81811E", sorted.Length + " " + SourceLines.Fingerprint(sorted));
		}

		// The app writes this file, see DataStateTests: an external tool must get the same hashes.
		[Fact]
		public void TheHashOfEveryFileIsTheOneTheAppPrints()
		{
			string[] expected = DataPaths.TopLevelRuleXmlFiles()
				.Select(path => Path.GetFileName(path) + " "
					+ SourceLines.Hash(KeysOf(Xml.Load(path)).OrderBy(key => key, StringComparer.Ordinal)).ToLowerInvariant())
				.ToArray();

			Assert.Equal(expected, Xml.Load(DataPaths.DataStateFile).SelectNodes("/datastate/datafile").Cast<XmlElement>()
				.Select(file => file.GetAttribute("name") + " " + file.GetAttribute("keyhash")));
		}

		// The print tests run with the custom files that lie next to the fixtures.
		[Fact]
		public void EveryPrintedKeyIsInTheData()
		{
			string fixtures = Path.Combine(DataPaths.RepoRoot, "tests", "fixtures");
			HashSet<string> keys = new HashSet<string>(Keys.Value, StringComparer.Ordinal);
			keys.UnionWith(Directory.EnumerateFiles(Path.Combine(fixtures, "characters"), "custom_*.xml", SearchOption.AllDirectories)
				.SelectMany(path => KeysOf(Xml.Load(path))));
			string[] printed = Directory.EnumerateFiles(Path.Combine(fixtures, "prints"), "*.xml", SearchOption.AllDirectories)
				.SelectMany(path => Xml.Load(path).SelectNodes(PrintedKeys).Cast<XmlNode>())
				.Select(key => key.InnerText).Where(key => key != "").Distinct().ToArray();

			Assert.NotEmpty(printed);
			FailureReport.AssertNone("Printed keys without an entry in the data files",
				printed.Where(key => !keys.Contains(key)).ToArray());
		}

		// - an empty key is right only for an entry the data lacks or holds twice
		// - a new line here needs that reason, otherwise the lookup misses an entry
		[Fact]
		public void TheEntriesWithoutAKeyArePinned()
		{
			string[] expected =
			{
				"armor Military Helmet",
				"armormod Full Body Armor Helmet",
				"armormod Helmet",
				"cyberware Chloroplash Skin",
				"cyberware Cyberears Rating 2",
				"cyberware Cybereyes Basic System Rating 2",
				"cyberware Cybereyes Basic System Rating 3",
				"cyberware Wired Reflexes Rating 1",
				"cyberware Wired Reflexes Rating 2",
				"gear Ammo: Wooden Sliver Rounds",
				"gear Autosoft",
				"gear Cavalier Arms Personal Defense Sprayer",
				"gear Certified Credstick",
				"gear Living Persona",
				"gear Microphone",
				"gear Spellcasting Focus",
				"gear Stacked Focus: Sustaining Focus (Manipulation) (Rating 3), Sustaining Focus (Health) (Rating 2)",
				"gear Weaponized Sawdust",
				"weapon Remington 990 w/ flechettes",
				"weapon Remington Roomsweeper w/ flechettes",
				"weapon Walter MA-2100",
			};

			string prints = Path.Combine(DataPaths.RepoRoot, "tests", "fixtures", "prints", "en-US");
			Assert.Equal(expected, Directory.EnumerateFiles(prints, "*.xml", SearchOption.AllDirectories)
				.SelectMany(path => Xml.Load(path).SelectNodes("//*[sourceid = '']").Cast<XmlNode>())
				.Select(entry => entry.Name + " " + (entry["name_english"] ?? entry["name"]).InnerText)
				.Distinct().OrderBy(entry => entry, StringComparer.Ordinal));
		}

		// Spell.SourceId takes a spell on this page for one the user built.
		[Fact]
		public void NoSpellIsOnThePageOfTheUsersOwnSpells()
		{
			Assert.Empty(DataPaths.FilesWithPacks("spells.xml")
				.SelectMany(path => Xml.Load(path).SelectNodes("//spell[source = 'SM' and page = '159']/name").Cast<XmlNode>())
				.Select(name => name.InnerText));
		}

		// - grades get no key: cyberware.xml and bioware.xml share five of them
		private static IEnumerable<XmlNode> Entries(XmlDocument data)
		{
			return data.SelectNodes("/chummer/*[not(self::grades)]/*[name]").Cast<XmlNode>();
		}

		private static IEnumerable<string> KeysOf(XmlDocument data)
		{
			foreach (XmlNode entry in Entries(data))
			{
				string key = string.Join(Separator, entry.ParentNode.Name, entry.Name, CategoryOf(entry), entry["name"].InnerText);
				yield return key;
				foreach (XmlNode nested in entry.SelectNodes("metavariants/metavariant | advantages/advantage"))
					yield return string.Join(Separator, key, nested.Name, nested["name"].InnerText);
			}
		}

		private static string CategoryOf(XmlNode entry)
		{
			return entry["category"]?.InnerText ?? "";
		}
	}
}
