using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class ImprovementPrintTests
	{
		private const string Id = "e6720dd6-b2e1-4f8b-8944-0b23367d0399";

		[Fact]
		public void EveryFieldIsPrinted()
		{
			Improvement improvement = new Improvement
			{
				ImproveType = Improvement.ImprovementType.SkillGroup, ImprovedName = "Sorcery", Exclude = "Counterspelling",
				Value = 2, Minimum = 3, Maximum = 4, Augmented = 5, AugmentedMaximum = 6, UniqueName = "precedence1",
				AddToRating = true, Enabled = false, Custom = true,
				ImproveSource = Improvement.ImprovementSource.Quality, SourceName = Id,
			};

			Assert.Equal(new[] { "type SkillGroup", "target Sorcery", "exclude Counterspelling", "value 2", "min 3", "max 4",
				"aug 5", "augmax 6", "unique precedence1", "addtorating True", "enabled False", "custom True",
				"source Quality", "sourceguid " + Id, "sourcename " },
				Print(improvement).ChildNodes.Cast<XmlNode>().Select(field => field.Name + " " + field.InnerText));
		}

		// The value has the rating in it already, the other four do not.
		[Fact]
		public void TheRatingCountsWhereAttributesCountIt()
		{
			XmlNode print = Print(new Improvement { Value = 2, Minimum = 3, Maximum = 4, Augmented = 5, AugmentedMaximum = 6, Rating = 2 });

			Assert.Equal(new[] { "2", "6", "8", "10", "12" },
				new[] { "value", "min", "max", "aug", "augmax" }.Select(field => print[field].InnerText));
		}

		[Theory]
		[InlineData(Improvement.ImprovementSource.Cyberware, Id, Id, "")]
		[InlineData(Improvement.ImprovementSource.Metamagic, Id + " (Short Sword)", Id, "")]
		[InlineData(Improvement.ImprovementSource.Metatype, "Great Western Dragon", "", "Great Western Dragon")]
		[InlineData(Improvement.ImprovementSource.Quality, "Magician [15BP]", "", "Magician [15BP]")]
		[InlineData(Improvement.ImprovementSource.ConditionMonitor, "", "", "")]
		// No printed entry has the id of a custom improvement.
		[InlineData(Improvement.ImprovementSource.Custom, Id, "", "Drake BOD")]
		public void TheSourceIsAnEntryOrAName(Improvement.ImprovementSource source, string saved, string guid, string name)
		{
			XmlNode print = Print(new Improvement { ImproveSource = source, SourceName = saved, CustomName = "Drake BOD" });

			Assert.Equal(guid, print["sourceguid"].InnerText);
			Assert.Equal(name, print["sourcename"].InnerText);
		}

		[Fact]
		public void ACharacterPrintsItsImprovementsGroupedBySource()
		{
			Character character = Fixtures.Load(@"examples\Street Samurai.chum", new RecordingMugshotStore());
			character.Improvements.Clear();
			character.Improvements.Add(new Improvement { ImprovedName = "1", ImproveSource = Improvement.ImprovementSource.Power, SourceName = "b" });
			character.Improvements.Add(new Improvement { ImprovedName = "2", ImproveSource = Improvement.ImprovementSource.Quality, SourceName = "c" });
			character.Improvements.Add(new Improvement { ImprovedName = "3", ImproveSource = Improvement.ImprovementSource.Power, SourceName = "a" });
			character.Improvements.Add(new Improvement { ImprovedName = "4", ImproveSource = Improvement.ImprovementSource.Power, SourceName = "b" });

			XmlDocument print = new XmlDocument();
			print.LoadXml(Fixtures.PrintLoaded(character));

			Assert.Equal(new[] { "2", "3", "1", "4" },
				print.SelectNodes("/characters/character/improvements/improvement/target").Cast<XmlNode>().Select(target => target.InnerText));
		}

		private static XmlNode Print(Improvement improvement)
		{
			using (StringWriter text = new StringWriter())
			{
				improvement.Print(new XmlTextWriter(text));
				XmlDocument document = new XmlDocument();
				document.LoadXml(text.ToString());
				return document.DocumentElement;
			}
		}
	}
}
