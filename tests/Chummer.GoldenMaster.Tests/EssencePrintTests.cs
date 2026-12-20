using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class EssencePrintTests
	{
		private static readonly string[] CostParts = { "base", "grade", "quality", "basicbioware", "suite", "discount", "sensitivesystem" };
		private static readonly string[] Losses = { "cyberwareloss", "biowareloss", "holeloss" };

		// - base, grade, quality, basic bioware, suite, discount, Sensitive System, then ess
		// - every improvement is on the character: the entry must pick its own
		[Theory]
		[InlineData("Cyberware", "Bodyware", "2 1 0.9 1 0 0 2 = 3.6")]
		[InlineData("Bioware", "Cultured", "2 1 0.8 1 0 0 1 = 1.6")]
		[InlineData("Bioware", "Basic", "2 1 0.8 0.7 0 0 1 = 1")]
		[InlineData("Bioware", "Genetech: Transgenics", "2 1 1 1 0 0 1 = 2")]
		[InlineData("Bioware", "Genetic Infusions", "2 1 1 1 0 0 1 = 2")]
		[InlineData("Cyberware", "Basic", "2 1 0.9 1 0 0 2 = 3.6")]
		public void AnImplantPrintsTheMultipliersOfItsKind(string source, string category, string expected)
		{
			Character character = new Character();
			Improve(character, Improvement.ImprovementType.CyberwareEssCost, 90);
			Improve(character, Improvement.ImprovementType.BiowareEssCost, 80);
			Improve(character, Improvement.ImprovementType.BasicBiowareEssCost, 70);
			Improve(character, Improvement.ImprovementType.SensitiveSystem, 0);

			Assert.Equal(expected, Cost(Implant(character, source, category, "2")));
		}

		[Theory]
		[InlineData(false, 0, "0 0 = 2")]
		[InlineData(true, 0, "0.1 0 = 1.8")]
		[InlineData(false, 25, "0 0.25 = 1.5")]
		[InlineData(true, 25, "0.1 0.25 = 1.3")]
		public void ASuiteAndADiscountAddUp(bool suite, int discount, string expected)
		{
			Cyberware implant = Implant(new Character(), "Cyberware", "Bodyware", "2");
			implant.Suite = suite;
			implant.ESSDiscount = discount;

			Assert.Equal("2 1 1 1 " + expected.Replace(" =", " 1 ="), Cost(implant));
		}

		[Theory]
		[InlineData("Rating * 0.2", "0.6")]
		[InlineData("FixedValues(0.1,0.3,0.5)", "0.5")]
		public void TheBaseIsTheCostAtTheRating(string ess, string expected)
		{
			Cyberware implant = Implant(new Character(), "Cyberware", "Bodyware", ess);
			implant.Rating = 3;

			Assert.Equal(expected, Print(implant).SelectSingleNode("esscost/base").InnerText);
		}

		// Two improvements of a kind add their reductions, a disabled one does not count.
		[Fact]
		public void TheMultiplierAddsTheReductionsOfItsImprovements()
		{
			Character character = new Character();
			Improve(character, Improvement.ImprovementType.CyberwareEssCost, 90);
			Improve(character, Improvement.ImprovementType.CyberwareEssCost, 80);
			Improve(character, Improvement.ImprovementType.CyberwareEssCost, 50).Enabled = false;
			Improve(character, Improvement.ImprovementType.SensitiveSystem, 0).Enabled = false;

			Assert.Equal("2 1 0.7 1 0 0 1 = 1.4", Cost(Implant(character, "Cyberware", "Bodyware", "2")));
		}

		[Theory]
		[InlineData("2", "1", "6 -1 2 0.5 0.25 = 2.25")]
		[InlineData("1", "2", "6 -1 0.5 2 0.25 = 2.25")]
		[InlineData("1", "1", "6 -1 0.5 1 0.25 = 3.25")]
		public void TheLowerOfTheTwoLossesCountsHalf(string cyberware, string bioware, string expected)
		{
			Assert.Equal(expected, Essence(Implanted(cyberware, bioware)));
		}

		[Fact]
		public void ACyborgHasAFixedEssence()
		{
			Character character = Implanted("2", "1");
			Improve(character, Improvement.ImprovementType.CyborgEssence, 0);

			Assert.Equal("6 -1 2 0.5 0.25 = 0.1", Essence(character));
		}

		// - "<total> <used>", with MAG 5 and an adept's share of 2
		[Theory]
		[InlineData(true, false, "6 1.75")]
		[InlineData(true, true, "3 1.75")]
		[InlineData(false, true, null)]
		[InlineData(false, false, null)]
		public void OnlyAnAdeptPrintsPowerPoints(bool adept, bool magician, string expected)
		{
			Character character = Fixtures.Load(@"examples\Combat Mage.chum", new RecordingMugshotStore());
			character.AdeptEnabled = adept;
			character.MagicianEnabled = magician;
			character.MAGAdept = 2;
			character.Powers.Add(new Power(character) { PointsPerLevel = 0.25m, Rating = 3 });
			character.Powers.Add(new Power(character) { PointsPerLevel = 1, Rating = 1 });
			Improve(character, Improvement.ImprovementType.AdeptPowerPoints, 1);

			XmlNode points = Print(character)["powerpoints"];

			Assert.Equal(5, character.MAG.TotalValue);
			Assert.Equal(expected, points == null ? null : Values(points, "total", "used"));
		}

		// - one adept in creation, one in career, one mystic adept
		// - a bonus point keeps the remainder off zero
		[Theory]
		[InlineData(@"SR4 NPCs\Triad Posse Lieutenant (Dwarf).chum", "5 4")]
		[InlineData(@"10 Mercs\New Assets\Azadeh.chum", "10 9")]
		[InlineData(@"10 Mercs\Bravo Company\Mystic Adept Combat Medic.chum", "4 3")]
		public void TheFormShowsThePrintedPowerPoints(string fixture, string expected)
		{
			string label = null;
			string printed = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Improve(character, Improvement.ImprovementType.AdeptPowerPoints, 1);
				if (form is frmCareer)
					((frmCareer)form).UpdateCharacterInfo();
				else
					((frmCreate)form).UpdateCharacterInfo();
				label = FormHost.ControlField<Label>(form, "lblPowerPoints").Text;
				printed = Values(Print(character)["powerpoints"], "total", "used");
			});

			Assert.Equal(expected, printed);
			Assert.StartsWith(expected.Split(' ')[0] + " (1", label);
		}

		// - the formulas of docs/EXPORT-FORMAT.md, on every print baseline
		// - the shipped settings round to 2 decimals
		[Fact]
		public void TheFormulasOfTheContractHoldForEveryFixture()
		{
			int implants = 0;
			int adepts = 0;
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				XmlDocument print = new XmlDocument();
				print.Load(Path.Combine(Baselines.Root, Fixtures.Baseline.Name, file));
				XmlNode character = print.SelectSingleNode("/characters/character");

				XmlNode essence = character["essence"];
				decimal total = Number(essence, "base") + Number(essence, "modifier") - Losses.Sum(loss => Number(essence, loss));
				Assert.True(total == Number(essence, "total"), file + ": " + essence.OuterXml);
				Assert.Equal(essence["total"].InnerText, character.SelectSingleNode("attributes/attribute[name = 'ESS']/base").InnerText);

				foreach (XmlNode implant in character.SelectNodes(".//cyberware[esscost]"))
				{
					XmlNode cost = implant["esscost"];
					decimal ess = Number(cost, "base") * Number(cost, "sensitivesystem")
						* (Number(cost, "grade") + Number(cost, "quality") + Number(cost, "basicbioware") - 2 - Number(cost, "suite") - Number(cost, "discount"));
					Assert.True(Math.Round(ess, 2, MidpointRounding.AwayFromZero) == Number(implant, "ess"), file + ": " + implant.OuterXml);
					implants++;
				}

				XmlNode points = character["powerpoints"];
				Assert.Equal(character["adept"].InnerText == "True", points != null);
				if (points != null)
				{
					Assert.Equal(character.SelectNodes("powers/power").Cast<XmlNode>().Sum(power => Number(power, "totalpoints")), Number(points, "used"));
					adepts++;
				}
			}

			Assert.True(implants > 1000, "Only " + implants + " implants");
			Assert.True(adepts > 10, "Only " + adepts + " adepts");
		}

		private static decimal Number(XmlNode parent, string field)
		{
			return decimal.Parse(parent[field].InnerText, CultureInfo.InvariantCulture);
		}

		// The child implant costs 1 and must not count.
		private static Character Implanted(string cyberware, string bioware)
		{
			Character character = Fixtures.Load(@"examples\Combat Mage.chum", new RecordingMugshotStore());
			character.Cyberware.Clear();
			character.Improvements.Clear();
			character.Cyberware.Add(Implant(character, "Cyberware", "Bodyware", cyberware));
			character.Cyberware.Add(Implant(character, "Bioware", "Cultured", bioware));
			character.Cyberware.Add(Implant(character, "Cyberware", "", "0.25"));
			character.Cyberware[2].Name = "Essence Hole";
			character.Cyberware[0].Children.Add(Implant(character, "Cyberware", "Bodyware", "1"));
			Improve(character, Improvement.ImprovementType.Essence, -1);
			return character;
		}

		private static Cyberware Implant(Character character, string source, string category, string ess)
		{
			return new Cyberware(character)
			{
				SourceType = (Improvement.ImprovementSource)Enum.Parse(typeof(Improvement.ImprovementSource), source),
				Category = category, ESS = ess, Avail = "0", Cost = "0",
			};
		}

		private static Improvement Improve(Character character, Improvement.ImprovementType type, int value)
		{
			Improvement improvement = ProbeObjects.NewImprovement(type, "", "", value, Improvement.ImprovementSource.Quality, "probe", false);
			character.Improvements.Add(improvement);
			return improvement;
		}

		private static string Cost(Cyberware implant)
		{
			XmlNode print = Print(implant);
			return Values(print["esscost"], CostParts) + " = " + Plain(print, "ess");
		}

		private static string Essence(Character character)
		{
			XmlNode essence = Print(character)["essence"];
			return Values(essence, "base", "modifier") + " " + Values(essence, Losses) + " = " + Plain(essence, "total");
		}

		// Trailing zeros depend on how a decimal came about.
		private static string Plain(XmlNode parent, string field)
		{
			return Number(parent, field).ToString("0.####", CultureInfo.InvariantCulture);
		}

		private static string Values(XmlNode parent, params string[] fields)
		{
			return string.Join(" ", fields.Select(field => Plain(parent, field)));
		}

		private static XmlNode Print(Cyberware implant)
		{
			return Fixtures.InCulture(Fixtures.Baseline, () =>
			{
				using (StringWriter text = new StringWriter())
				{
					implant.Print(new XmlTextWriter(text), "");
					XmlDocument document = new XmlDocument();
					document.LoadXml(text.ToString());
					return document.DocumentElement;
				}
			});
		}

		private static XmlNode Print(Character character)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml(Fixtures.InCulture(Fixtures.Baseline, () => Fixtures.PrintLoaded(character)));
			return document.SelectSingleNode("/characters/character");
		}
	}
}
