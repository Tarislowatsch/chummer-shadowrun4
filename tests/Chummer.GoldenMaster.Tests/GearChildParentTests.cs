using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - frmCareer removes a deleted gear from its Parent's children: a wrong Parent keeps it
	[Collection(AppHost.Collection)]
	public class GearChildParentTests
	{
		// - "<package>: <gear> under <holder>, parent <Parent>", read off the running code
		private static readonly string[] KnownWrongParents =
		{
		};

		// - every gear package whose usegear nests a usegear, as measured in gear.xml
		[Theory]
		[InlineData("Pocket Hacker")]
		[InlineData("Singularity Seeker")]
		[InlineData("Homewrecker")]
		[InlineData("Iris Antivirus")]
		public void EveryGrandchildPointsToItsHolder(string package)
		{
			Character character = new Character();
			XmlNode node = XmlManager.Instance.Load("gear.xml")
				.SelectSingleNode("/chummer/gears/gear[name = \"" + package + "\"]");
			Gear gear = ProbeObjects.NewGear(character, node);

			List<string> wrong = new List<string>();
			int grandchildren = Collect(package, gear, 0, wrong);

			Assert.True(grandchildren > 0, package + " creates no grandchild: the case checks nothing");
			PinnedLines.AssertEqual("Gear whose Parent is not its holder",
				KnownWrongParents.Where(line => line.StartsWith(package + ":")), wrong);
		}

		// Unwired adds the first two to every program.
		[Fact]
		public void APackageCreatesTheNextLevelAsWell()
		{
			Gear suite = ProbeObjects.NewGear(new Character(), CreateBaseline.Record("gear", "Homewrecker"));

			Assert.Equal(new[] { "Copy Protection", "Registration", "Shredder", "Area", "Armor Piercing" },
				suite.Children.SelectMany(program => program.Children).Select(option => option.Name).Distinct());
			Assert.All(suite.Children, program => Assert.Equal(0, program.TotalCost));
		}

		private static int Collect(string package, Gear holder, int depth, List<string> wrong)
		{
			int grandchildren = 0;
			foreach (Gear child in holder.Children)
			{
				if (depth > 0)
					grandchildren++;
				if (child.Parent != holder)
				{
					wrong.Add(package + ": " + child.Name + " under " + holder.Name + ", parent "
						+ (child.Parent == null ? "none" : child.Parent.Name));
				}

				grandchildren += Collect(package, child, depth + 1, wrong);
			}

			return grandchildren;
		}
	}
}
