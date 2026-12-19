using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the rules of docs/EXPORT-FORMAT.md, checked on the print baselines
	// - PrintTests ties the baselines to the print
	[Collection(AppHost.Collection)]
	public class PrintContractTests
	{
		private const string Declaration = "<?xml version=\"1.0\" encoding=\"utf-8\"?>";

		private static string Passthrough =>
			Path.Combine(Fixtures.RepoRoot, "Chummer", "export", "XML for external tools.xsl");

		private static string Schema =>
			Path.Combine(Fixtures.RepoRoot, "tests", "fixtures", "print-schema.xml");

		// - the fields of every kind of element, and whether each of them is always there
		// - the version stands in the same file: a diff shows a field change without a new one
		[Fact]
		public void TheFieldsOfEveryElementArePinned()
		{
			IEnumerable<XmlDocument> prints = Baselines.Files(Fixtures.Baseline).Select(Read)
				.Concat(new[] { PrintNoFixtureGives(Fixtures.Baseline) });
			Baselines.AssertMatches(Schema, SchemaOf(prints));
		}

		[Fact]
		public void AnExpenseCarriesItsDateInBothFormats()
		{
			XmlDocument print = PrintNoFixtureGives(Fixtures.German);

			XmlNode expense = print.SelectSingleNode("/characters/character/expenses/expense");
			Assert.Equal("04.03.2026 13:30:00", expense["date"].InnerText);
			Assert.Equal("2026-03-04T13:30:00", expense["date_iso"].InnerText);
		}

		[Fact]
		public void TheTotalKarmaUsesTheGroupSeparator()
		{
			XmlDocument print = PrintNoFixtureGives(Fixtures.German);

			Assert.Equal(".", print.DocumentElement.GetAttribute("groupseparator"));
			Assert.Equal("12.345", print.SelectSingleNode("/characters/character/totalkarma").InnerText);
		}

		[Fact]
		public void TheContractListsTheCurrentVersionLast()
		{
			string contract = Path.Combine(Fixtures.RepoRoot, "docs", "EXPORT-FORMAT.md");
			string last = File.ReadAllLines(contract).Last(line => line.StartsWith("| ", StringComparison.Ordinal));
			Assert.StartsWith("| " + CharacterPrint.SchemaVersion + " |", last);
		}

		// An item without a name still counts as its kind.
		[Fact]
		public void AFieldMissingOnceIsOptional()
		{
			XmlDocument print = new XmlDocument();
			print.LoadXml("<gears><gear><name/><qty/></gear><gear><qty/></gear></gears>");

			string schema = SchemaOf(new[] { print });

			Assert.Contains("<field name=\"name\" optional=\"True\" />", schema);
			Assert.Contains("<field name=\"qty\" />", schema);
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

		// Kinds are parent/element. A vehicle's armor is a number: only elements with children count.
		private static string SchemaOf(IEnumerable<XmlDocument> prints)
		{
			Dictionary<string, int> elements = new Dictionary<string, int>();
			Dictionary<string, Dictionary<string, int>> fields = new Dictionary<string, Dictionary<string, int>>();
			foreach (XmlElement element in prints.SelectMany(print => print.SelectNodes("//*[*]").Cast<XmlElement>()))
			{
				string kind = element.ParentNode.Name + "/" + element.Name;
				if (!fields.ContainsKey(kind))
				{
					elements[kind] = 0;
					fields[kind] = new Dictionary<string, int>();
				}
				elements[kind]++;
				foreach (string field in element.ChildNodes.OfType<XmlElement>().Select(child => child.Name).Distinct())
				{
					int count;
					fields[kind].TryGetValue(field, out count);
					fields[kind][field] = count + 1;
				}
			}

			return new XElement("printschema", new XAttribute("version", CharacterPrint.SchemaVersion),
				fields.OrderBy(kind => kind.Key, StringComparer.Ordinal).Select(kind =>
					new XElement("element", new XAttribute("kind", kind.Key),
						kind.Value.OrderBy(field => field.Key, StringComparer.Ordinal).Select(field =>
							new XElement("field", new XAttribute("name", field.Key),
								field.Value < elements[kind.Key] ? new XAttribute("optional", true.ToString()) : null)))))
				.ToString(SaveOptions.DisableFormatting);
		}

		// - the default settings leave expenses out
		// - no fixture is a technocritter, whose Matrix attributes print as well
		private static XmlDocument PrintNoFixtureGives(CultureInfo culture)
		{
			return Fixtures.InCulture(culture, () =>
			{
				Character character = Fixtures.Load(@"examples\Street Samurai.chum", new RecordingMugshotStore());
				character.Options.PrintExpenses = true;
				character.MetatypeCategory = "Technocritters";
				character.ExpenseEntries.Clear();
				ExpenseLogEntry expense = new ExpenseLogEntry();
				expense.Create(12345, "a reason", ExpenseType.Karma, new DateTime(2026, 3, 4, 13, 30, 0));
				character.ExpenseEntries.Add(expense);

				XmlDocument print = new XmlDocument();
				print.LoadXml(Fixtures.PrintLoaded(character));
				return print;
			});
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
