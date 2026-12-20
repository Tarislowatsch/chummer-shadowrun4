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
			Assert.Contains("schemaversion=\"" + CharacterPrint.SchemaVersion + "\"", File.ReadAllText(contract));
		}

		[Fact]
		public void TheContractListsEveryTypeAndSourceOfAnImprovement()
		{
			Assert.Equal(Enum.GetNames(typeof(Improvement.ImprovementType)), FirstColumn("### Types"));
			Assert.Equal(Enum.GetNames(typeof(Improvement.ImprovementSource)), FirstColumn("### Sources"));
		}

		private static string[] FirstColumn(string heading)
		{
			return File.ReadAllLines(Path.Combine(Fixtures.RepoRoot, "docs", "EXPORT-FORMAT.md"))
				.SkipWhile(line => line != heading).Skip(1).TakeWhile(line => !line.StartsWith("#", StringComparison.Ordinal))
				.Where(line => line.StartsWith("| `", StringComparison.Ordinal)).Skip(1)
				.Select(line => line.Split('`')[1]).ToArray();
		}

		// The contract allows a source the print leaves out, but no fixture has one.
		[Fact]
		public void EverySourceGuidNamesAnEntryOfThePrint()
		{
			int linked = 0;
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				XmlDocument print = Read(file);
				HashSet<string> guids = new HashSet<string>(print.SelectNodes("//guid").Cast<XmlNode>().Select(guid => guid.InnerText));
				foreach (XmlNode source in print.SelectNodes("//improvement/sourceguid[. != '']"))
				{
					Assert.True(guids.Contains(source.InnerText), file + ": " + source.ParentNode.OuterXml);
					linked++;
				}
			}

			Assert.True(linked > 1000, "Only " + linked + " improvements name their source");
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
		public void EveryParentGuidNamesTheEntryAround()
		{
			Assert.Empty(Baselines.Files(Fixtures.Baseline)
				.SelectMany(file => WrongParents(Read(file)).Select(entry => file + ": " + entry)));
		}

		// The fixtures leave out most pairs, such as a commlink in a vehicle.
		[Fact]
		public void EveryContainerPassesItsGuidToItsEntries()
		{
			const string fixture = @"examples\Drone Rigger.chum";
			XmlDocument print = Fixtures.InCulture(Fixtures.Baseline, () =>
			{
				Character character = Fixtures.Load(fixture, new RecordingMugshotStore());
				// A second load: an entry must not hold its own container.
				Character source = Fixtures.Load(fixture, new RecordingMugshotStore());
				// A bonded focus and a limb print their name in a branch of their own.
				Gear focus = new Gear(source) { Name = "Focus", Category = "Foci", Bonded = true };
				Cyberware limb = source.Cyberware.Last();
				limb.LimbSlot = "arm";
				Gear[] entries = { OfType<Gear>(source), OfType<Commlink>(source), OfType<OperatingSystem>(source), focus };

				VehicleMod mod = character.Vehicles.SelectMany(vehicle => vehicle.Mods).First();
				mod.Weapons.Add(source.Weapons[0]);
				mod.Cyberware.Add(source.Cyberware[0]);
				mod.Cyberware.Add(limb);
				character.Vehicles[0].Weapons.Add(source.Weapons[0]);
				foreach (List<Gear> container in new[] { character.Armor[0].Gear, character.Vehicles[0].Gear,
					character.Cyberware[0].Gear, character.Weapons.SelectMany(weapon => weapon.WeaponAccessories).First().Gear,
					OfType<Gear>(character).Children, OfType<Commlink>(character).Children,
					OfType<OperatingSystem>(character).Children })
					container.AddRange(entries);
				character.Gear.Add(OfType<OperatingSystem>(source));

				XmlDocument document = new XmlDocument();
				document.LoadXml(Fixtures.PrintLoaded(character));
				return document;
			});

			Assert.Equal(new[] { "accessory", "armor", "cyberware", "gear", "vehicle" },
				print.SelectNodes("//gear[iscommlink = 'True']/../..").Cast<XmlNode>().Select(container => container.Name)
					.Where(name => name != "character").Distinct().OrderBy(name => name, StringComparer.Ordinal));
			foreach (string entry in new[] { "//mod/weapons/weapon", "//mod/cyberwares/cyberware",
				"//mod/cyberwares/cyberware[contains(name, '(BOD ')]", "//vehicle/weapons/weapon",
				"//gear//gear[starts-with(name, 'Focus (')]", "/*/character/gears/gear[isos = 'True']" })
				Assert.True(print.SelectSingleNode(entry) != null, entry);
			Assert.Empty(WrongParents(print));
		}

		private static Gear OfType<TGear>(Character character)
		{
			return character.Gear.SelectMany(gear => new[] { gear }.Concat(gear.Children))
				.First(gear => gear.GetType() == typeof(TGear));
		}

		private static IEnumerable<string> WrongParents(XmlDocument print)
		{
			foreach (XmlElement entry in print.SelectNodes("//*[parentguid]").Cast<XmlElement>())
			{
				XmlNode around = entry.SelectSingleNode("ancestor::*[guid][1]/guid");
				if (entry["parentguid"].InnerText != (around == null ? "" : around.InnerText))
					yield return entry.Name + " " + entry["name"].InnerText;
			}
		}

		[Fact]
		public void NoGuidIsUsedTwiceInAPrint()
		{
			Assert.DoesNotContain(Baselines.Files(Fixtures.Baseline), file =>
				Read(file).SelectNodes("//guid[. != 'not in the save']").Cast<XmlNode>()
					.GroupBy(guid => guid.InnerText).Any(same => same.Count() > 1 || same.Key == Guid.Empty.ToString()));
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

		// The Living Persona prints its response as two numbers.
		[Fact]
		public void TheSquadManagerGetsOneNumberAsResponse()
		{
			List<string> personas = new List<string>();
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				XmlDocument print = Read(file);
				if (print.SelectSingleNode("//gear[ispersona = 'True']") == null)
					continue;

				XmlDocument export = ToSquadManager(print);
				string expected = print.SelectSingleNode("//gear[ispersona = 'True']/response").InnerText.Split(' ')[0];
				Assert.Equal(expected, export.SelectSingleNode("//*[local-name() = 'Commlink'][@Name = 'Living Persona']/*[local-name() = 'Response']").InnerText);
				personas.Add(file);
			}

			Assert.NotEmpty(personas);
		}

		// - the German prints write the Essence with a comma
		[Fact]
		public void TheSquadManagerGetsTheEssenceAndThePasses()
		{
			HashSet<string> values = new HashSet<string>();
			foreach (CultureInfo culture in new[] { Fixtures.Baseline, Fixtures.German })
			{
				foreach (string file in Baselines.Files(culture))
				{
					XmlDocument print = Read(file, culture);
					XmlNode character = print.SelectSingleNode("/characters/character");
					XmlDocument export = ToSquadManager(print);

					decimal essence = decimal.Parse(character["essence"]["total"].InnerText, culture);
					string expected = essence.ToString("0.####", CultureInfo.InvariantCulture) + " " + character["ip"]["total"].InnerText;
					Assert.True(expected == Text(export, "Essence") + " " + Text(export, "Passes"), file + ": " + expected);
					values.Add(expected);
				}
			}

			Assert.True(values.Count > 50, "Only " + values.Count + " different pairs");
		}

		private static string Text(XmlDocument export, string field)
		{
			return export.SelectSingleNode("//*[local-name() = '" + field + "']").InnerText;
		}

		internal static XmlDocument ToSquadManager(XmlDocument print)
		{
			XmlDocument export = new XmlDocument();
			export.LoadXml(ExportStylesheet.Transform(Path.Combine(Fixtures.RepoRoot, "Chummer", "export", "Squad Manager.xsl"), print));
			return export;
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
			return Read(file, Fixtures.Baseline);
		}

		private static XmlDocument Read(string file, CultureInfo culture)
		{
			XmlDocument document = new XmlDocument();
			document.Load(Path.Combine(Baselines.Root, culture.Name, file));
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
