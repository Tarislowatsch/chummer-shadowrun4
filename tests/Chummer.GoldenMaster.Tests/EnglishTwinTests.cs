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

		[Fact]
		public void EveryTranslatedFieldHasAnEnglishTwin()
		{
			string[] missing = TranslatedLoad.InLanguage<Worker>("de", worker => worker.WithoutTwin())
				.Where(line => !Untwinned.Any(field => line.StartsWith(field, StringComparison.Ordinal))).ToArray();
			Assert.True(missing.Length == 0, string.Join("\n", missing));
		}

		// No fixture has an advanced lifestyle with a quality or a used implant.
		[Fact]
		public void AnAdvancedLifestyleAndAUsedImplantKeepTheirEnglishText()
		{
			Assert.Equal(new[]
			{
				"comforts: Straße | Street",
				"quality: Ausgerichtete Domäne [5LP]\n | Aspected Domain [5LP]\n",
				"grade: Standard (Gebraucht) | Standard (Second-Hand)",
			}, TranslatedLoad.InLanguage<Worker>("de", worker => worker.Constructed()));
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] Constructed()
			{
				Character character = Fixtures.Load(@"examples\Street Samurai.chum", new RecordingMugshotStore());
				Lifestyle lifestyle = new Lifestyle(character)
				{
					Name = "Advanced", Comforts = "Street", Entertainment = "Street", Neighborhood = "Street - Z-zones/Barrens",
					Necessities = "Street", Security = "Street",
				};
				lifestyle.Qualities.Add("Aspected Domain [5LP]");
				character.Lifestyles.Clear();
				character.Lifestyles.Add(lifestyle);
				character.Cyberware[0].Grade = GlobalOptions.CyberwareGrades.Cast<Grade>().Single(grade => grade.Name == "Standard (Second-Hand)");

				XmlDocument print = new XmlDocument();
				print.LoadXml(Fixtures.PrintLoaded(character));
				return new[] { "//lifestyle/comforts", "//lifestyle/qualities/quality", "//cyberware[1]/grade" }
					.Select(path => print.SelectSingleNode(path))
					.Select(field => field.Name + ": " + field.InnerText + " | " + field.ParentNode[field.Name + Suffix].InnerText)
					.ToArray();
			}

			public string[] WithoutTwin()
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
					found.Add(kind + " other fields in " + fixture);
					return;
				}

				for (int i = 0; i < actual.Length; i++)
					Compare(expected[i], actual[i], fixture, found);
				if (actual.Length > 0 || english.InnerText == translated.InnerText)
					return;

				XmlNode twin = translated.NextSibling;
				if (twin == null || twin.Name != translated.Name + Suffix)
					found.Add(kind + ": " + english.InnerText + " -> " + translated.InnerText);
			}
		}
	}
}
