using System.Collections.Generic;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CyberwareRatingTests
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

		private static void Set(XmlNode node, string name, string value)
		{
			if (node[name] != null)
				node.RemoveChild(node[name]);
			if (value != null)
				node.AppendChild(node.OwnerDocument.CreateElement(name)).InnerText = value;
		}
	}
}
