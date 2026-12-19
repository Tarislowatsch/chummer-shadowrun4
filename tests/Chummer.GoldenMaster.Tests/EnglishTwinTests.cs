using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - a field that differs between two languages needs a twin that does not
	// - the print in en-us is the reference: it is the print baseline of the fixture
	[Collection(AppHost.Collection)]
	public class EnglishTwinTests
	{
		private const string Suffix = "_english";

		// - the placeholder for a missing name is not data
		// - a spell's fields need codes of their own, not just the English text
		// - an exotic weapon does not find the skill whose specialization is saved in English
		private static readonly string[] Untwinned =
		{
			"character/name:", "spell/category:", "spell/damage:", "spell/descriptors:", "spell/duration:",
			"spell/dv:", "spell/range:", "spell/type:", "weapon/dicepool:",
		};

		// - the fields some fixture prints in German: one that turns English drops out
		// - the comparison of the twins cannot see that
		private static readonly string[] Twinned =
		{
			"accessory: avail name page",
			"armor: avail category name page source",
			"armormod: avail category name page",
			"character: metatype metavariant movement",
			"contact: type",
			"critterpower: action category duration name page range source",
			"cyberware: avail category name page source",
			"gear: avail category extra name page source weaponbonusdamage",
			"lifestyle: name page",
			"martialart: name page",
			"martialartadvantage: name",
			"martialartmaneuver: name page",
			"metamagic: name page source",
			"mod: avail name page",
			"power: extra name page source",
			"programoption: name source",
			"quality: extra name page qualitytype source",
			"skill: attribute name page skillcategory skillgroup source",
			"spell: name page",
			"spirit: name",
			"techprogram: name skill",
			"vehicle: avail category name page",
			"weapon: ammo ammoslot1 ap avail category currentammo damage mode name page source",
			"weaponmod: avail name page source",
		};

		[Fact]
		public void EveryTranslatedFieldHasAnEnglishTwin()
		{
			string[] lines = TranslatedLoad.InLanguage<Worker>("de", worker => worker.Differences());
			string[] missing = lines.Where(line => line.Contains(":")
				&& !Untwinned.Any(field => line.StartsWith(field, StringComparison.Ordinal))).ToArray();
			Assert.True(missing.Length == 0, string.Join("\n", missing));
			Assert.Equal(Twinned, lines.Where(line => !line.Contains(":")).GroupBy(line => line.Split('/')[0], line => line.Split('/')[1])
				.Select(element => element.Key + ": " + string.Join(" ", element)));
		}

		// No fixture has an advanced lifestyle with a quality, a used implant or a character that swims and flies.
		[Fact]
		public void FieldsNoFixtureTranslatesKeepTheirEnglishText()
		{
			Assert.Equal(new[]
			{
				"comforts: Straße | Street",
				"quality: Ausgerichtete Domäne [5LP]\n | Aspected Domain [5LP]\n",
				"grade: Standard (Gebraucht) | Standard (Second-Hand)",
				"movement: 10/25, Schwimmen: 5, Fliegen: 20 | 10/25, Swim: 5, Fly: 20",
			}, TranslatedLoad.InLanguage<Worker>("de", worker => worker.Constructed()));
		}

		// The print builds these entries itself: the data files have no translation for them.
		[Fact]
		public void TheEntriesThePrintBuildsAreTranslated()
		{
			Assert.Equal(new[]
			{
				"Lebende Persona | Kommlink | SR4",
				"Lebende Persona | Kommlink Betriebssystem | SR4",
				"Biofeedback-Filter | Ausrüstung Lebende Persona | SR4",
				"Führung, Befehl | 151",
				"Führung, direkter Beschuss | 151",
				"Arcana, Metamagie | 148",
				"Arcana, Anschleichen | 148",
			}, TranslatedLoad.InLanguage<Worker>("de", worker => worker.BuiltByThePrint()));
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] BuiltByThePrint()
			{
				XmlDocument print = new XmlDocument();
				print.LoadXml(Fixtures.Print(@"examples\Technomancer.chum"));
				IEnumerable<string> persona = print.SelectNodes("//gear[ispersona = 'True']/descendant-or-self::gear").Cast<XmlNode>()
					.Select(gear => gear["name"].InnerText + " | " + gear["category"].InnerText + " | " + gear["source"].InnerText);
				IEnumerable<string> variants = print.SelectNodes("//skill[contains(name_english, ', ')]").Cast<XmlNode>()
					.Select(skill => skill["name"].InnerText + " | " + skill["page"].InnerText);
				return persona.Concat(variants).ToArray();
			}

			public string[] Constructed()
			{
				Character character = Fixtures.Load(@"examples\Street Samurai.chum", new RecordingMugshotStore());
				Lifestyle lifestyle = new Lifestyle(character)
				{
					Name = "Advanced", Comforts = "Street", Entertainment = "Street", Neighborhood = "Street - Z-zones/Barrens",
					Necessities = "Street", Security = "Street",
				};
				lifestyle.Qualities.Add("Aspected Domain [5LP]");
				character.Movement = "10/25, Swim 5, Fly 20";
				character.Lifestyles.Clear();
				character.Lifestyles.Add(lifestyle);
				character.Cyberware[0].Grade = GlobalOptions.CyberwareGrades.Cast<Grade>().Single(grade => grade.Name == "Standard (Second-Hand)");

				XmlDocument print = new XmlDocument();
				print.LoadXml(Fixtures.PrintLoaded(character));
				return new[] { "//lifestyle/comforts", "//lifestyle/qualities/quality", "//cyberware[1]/grade", "//movement" }
					.Select(path => print.SelectSingleNode(path))
					.Select(field => field.Name + ": " + field.InnerText + " | " + field.ParentNode[field.Name + Suffix].InnerText)
					.ToArray();
			}

			public string[] Differences()
			{
				HashSet<string> found = new HashSet<string>();
				foreach (string fixture in Fixtures.RelativePaths())
				{
					XmlDocument translated = new XmlDocument();
					translated.LoadXml(Fixtures.Print(fixture));
					XmlDocument english = new XmlDocument();
					english.Load(Baselines.PathFor(fixture, Fixtures.Baseline));
					Compare(english.DocumentElement, translated.DocumentElement, fixture, found);
				}

				return found.OrderBy(line => line, StringComparer.Ordinal).ToArray();
			}

			// The character sorts its skills by their translated name.
			private static XmlElement[] Fields(XmlNode node)
			{
				IEnumerable<XmlElement> fields = node.ChildNodes.OfType<XmlElement>();
				if (node.Name == "skills")
					fields = fields.OrderBy(skill => skill["name_english"].InnerText, StringComparer.Ordinal)
						.ThenBy(skill => skill["spec"].InnerText, StringComparer.Ordinal);
				return fields.ToArray();
			}

			private static void Compare(XmlNode english, XmlNode translated, string fixture, HashSet<string> found)
			{
				XmlElement[] expected = Fields(english);
				XmlElement[] actual = Fields(translated);
				string kind = translated.ParentNode.Name + "/" + translated.Name;
				if (!expected.Select(child => child.Name).SequenceEqual(actual.Select(child => child.Name)))
				{
					found.Add(kind + ": other fields in " + fixture);
					return;
				}

				for (int i = 0; i < actual.Length; i++)
					Compare(expected[i], actual[i], fixture, found);
				if (actual.Length > 0 || english.InnerText == translated.InnerText)
					return;

				XmlNode twin = translated.NextSibling;
				bool hasTwin = twin != null && twin.Name == translated.Name + Suffix;
				found.Add(hasTwin ? kind : kind + ": " + english.InnerText + " -> " + translated.InnerText);
			}
		}
	}
}
