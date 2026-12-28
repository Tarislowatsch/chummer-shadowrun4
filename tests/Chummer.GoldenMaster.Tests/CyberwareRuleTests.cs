using System.Collections.Generic;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CyberwareRuleTests
	{
		// A custom data file may leave a rating out, empty or broken.
		[Theory]
		[InlineData(null, null, 0, 0)]
		[InlineData("", "", 0, 0)]
		[InlineData("x", "y", 0, 0)]
		[InlineData("3", null, 3, 1)]
		[InlineData("3", "", 3, 1)]
		[InlineData("3", "y", 3, 1)]
		[InlineData("3", "2", 3, 2)]
		public void ABrokenRatingCountsAsNone(string rating, string minimum, int highest, int lowest)
		{
			XmlNode node = XmlManager.Instance.Load("cyberware.xml")
				.SelectSingleNode("/chummer/cyberwares/cyberware[name = \"Image Link\"]").CloneNode(true);
			Set(node, "rating", rating);
			Set(node, "minrating", minimum);
			Character character = new Character();
			Cyberware implant = new Cyberware(character);

			implant.Create(node, character, GlobalOptions.CyberwareGrades.GetGrade("Standard"),
				Improvement.ImprovementSource.Cyberware, 0, new List<Weapon>());

			Assert.Equal(highest, implant.MaxRating);
			Assert.Equal(lowest, implant.MinRating);
		}

		[Fact]
		public void AForcedGradeIsKept()
		{
			XmlNode node = XmlManager.Instance.Load("bioware.xml").SelectSingleNode("/chummer/biowares/bioware[forcegrade = \"Standard\"]");

			Assert.Equal("Standard", CreateBaseline.NewCyberware(node, new Character(),
				Improvement.ImprovementSource.Bioware, new List<Weapon>()).ForceGrade);
		}

		// - only a part directly inside a bought piece is fixed
		// - a character in creation may ignore the rules
		[Theory]
		[InlineData(0, true, false, RemovalRefusal.None)]
		[InlineData(1, true, false, RemovalRefusal.BuiltInCyberware)]
		[InlineData(2, true, false, RemovalRefusal.None)]
		[InlineData(1, false, false, RemovalRefusal.BuiltInCyberware)]
		[InlineData(1, false, true, RemovalRefusal.None)]
		public void ABuiltInPartStays(int depth, bool created, bool ignoreRules, RemovalRefusal expected)
		{
			Character character = new Character { Created = created, IgnoreRules = ignoreRules };
			Cyberware part = new Cyberware(character) { Capacity = "[*]" };
			Cyberware bought = part;
			for (int i = 0; i < depth; i++)
			{
				Cyberware holder = new Cyberware(character) { Capacity = "4" };
				holder.Children.Add(bought);
				bought.Parent = holder;
				bought = holder;
			}
			character.Cyberware.Add(bought);

			Assert.Equal(expected, new EquipmentRemover(character, new ImprovementManager(character)).RefusalFor(part.InternalId));
		}

		private static void Set(XmlNode node, string name, string value)
		{
			if (node[name] != null)
				node.RemoveChild(node[name]);
			if (value != null)
				node.AppendChild(node.OwnerDocument.CreateElement(name)).InnerText = value;
		}
	}
}
