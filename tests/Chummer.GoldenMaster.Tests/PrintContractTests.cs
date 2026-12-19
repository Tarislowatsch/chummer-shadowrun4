using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the rules of docs/EXPORT-FORMAT.md, checked on the print baselines
	// - PrintTests ties the baselines to the print
	[Collection(AppHost.Collection)]
	public class PrintContractTests
	{
		// - container/item to the fields every such item carries
		// - notes are left out: an option turns them off
		private static readonly Dictionary<string, string> RequiredFields = new Dictionary<string, string>
		{
			{ "accessories/accessory", "name source page" },
			{ "armormods/armormod", "name name_english category category_english source page" },
			{ "armors/armor", "name name_english category category_english source page" },
			{ "attributes/attribute", "name base" },
			{ "children/cyberware", "name category source page" },
			{ "children/gear", "name name_english category category_english source page" },
			{ "contacts/contact", "name" },
			{ "critterpowers/critterpower", "name category source page" },
			{ "cyberwares/cyberware", "name category source page" },
			{ "gears/gear", "name name_english category category_english source page" },
			{ "lifestyles/lifestyle", "name source page" },
			{ "martialartadvantages/martialartadvantage", "name" },
			{ "martialartmaneuvers/martialartmaneuver", "name source page" },
			{ "martialarts/martialart", "name source page" },
			{ "metamagics/metamagic", "name source page" },
			{ "mods/mod", "name category source page" },
			{ "mods/weaponmod", "name source page" },
			{ "powers/power", "name source page" },
			{ "programoptions/programoption", "name source page" },
			{ "qualities/quality", "name source page" },
			{ "skills/skill", "name source page" },
			{ "spells/spell", "name category source page" },
			{ "spirits/spirit", "name" },
			{ "techprograms/techprogram", "name category source page" },
			{ "underbarrel/weapon", "name name_english category category_english source page" },
			{ "vehicles/vehicle", "name category source page" },
			{ "weapons/weapon", "name name_english category category_english source page" },
		};

		private const string Declaration = "<?xml version=\"1.0\" encoding=\"utf-8\"?>";

		private static string Passthrough =>
			Path.Combine(Fixtures.RepoRoot, "Chummer", "export", "XML for external tools.xsl");

		[Fact]
		public void EveryItemCarriesItsRequiredFields()
		{
			HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
			List<string> missing = new List<string>();
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				foreach (XmlElement item in Read(file).SelectNodes("/characters/character//*[name]").Cast<XmlElement>())
				{
					string kind = item.ParentNode.Name + "/" + item.Name;
					seen.Add(kind);
					string fields;
					if (!RequiredFields.TryGetValue(kind, out fields))
						missing.Add(file + ": " + kind + " is not in RequiredFields");
					else
						missing.AddRange(fields.Split(' ').Where(field => item[field] == null)
							.Select(field => file + ": " + kind + " has no " + field));
				}
			}

			Assert.Empty(missing.Distinct());
			Assert.Equal(RequiredFields.Keys.OrderBy(kind => kind, StringComparer.Ordinal), seen.OrderBy(kind => kind, StringComparer.Ordinal));
		}

		[Fact]
		public void BooleansAreCapitalized()
		{
			Assert.DoesNotContain(Baselines.Files(Fixtures.Baseline), file =>
				Read(file).SelectSingleNode("//*[not(*)][. = 'true' or . = 'false']") != null);
		}

		// - the export writes CR LF for every line break in a text, a parser reads LF
		// - the raw text also pins the declaration
		[Fact]
		public void TheExportPassesThePrintThrough()
		{
			List<string> changed = new List<string>();
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				XmlDocument print = Read(file);
				string export = ExportStylesheet.Transform(Passthrough, print);
				XmlDocument parsed = new XmlDocument();
				parsed.LoadXml(export);
				if (!export.StartsWith(Declaration + "<characters ", StringComparison.Ordinal)
					|| parsed.DocumentElement.OuterXml != WithLineFeeds(print.DocumentElement.OuterXml))
					changed.Add(file);
			}

			Assert.Empty(changed);
		}

		[Fact]
		public void TheRootNamesTheLanguage()
		{
			Assert.Equal(new[] { "de" }, TranslatedLoad.InLanguage<Probe>("de", probe => probe.Language()));
		}

		// XmlDocument writes a CR in a text as &#xD;.
		private static string WithLineFeeds(string xml)
		{
			return xml.Replace("&#xD;\n", "\n").Replace("&#xD;", "\n");
		}

		private static XmlDocument Read(string file)
		{
			XmlDocument document = new XmlDocument();
			document.Load(Path.Combine(Baselines.Root, Fixtures.Baseline.Name, file));
			return document;
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Language()
			{
				XmlDocument document = CharacterPrint.ToDocument(new Character[0]);
				return new[] { document.DocumentElement.GetAttribute("lang") };
			}
		}
	}
}
