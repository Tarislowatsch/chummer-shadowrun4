using System.IO;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Presentation
{
	public class StylesheetNameTests
	{
		[Fact]
		public void TheSquadManagerExportReadsOnlyWhatThePrintHas()
		{
			string[] read = StylesheetNames.ReadBy(Xml.Load(Path.Combine(DataPaths.ChummerExportDir, "Squad Manager.xsl"))).ToArray();
			string[] printed = StylesheetNames.PrintedIn(
				Xml.Load(Path.Combine(DataPaths.RepoRoot, "tests", "fixtures", "print-schema.xml"))).ToArray();

			Assert.Equal(100, read.Length);
			FailureReport.AssertNoneInFull("Names the print does not have", read.Except(printed).ToArray());
		}

		[Theory]
		[InlineData("select=\"gears/gear[qty &gt; 0]/name\"", "gears gear qty name")]
		[InlineData("select=\"substring-before(guid, 'and-so')\"", "guid")]
		[InlineData("select=\"$loaded | @id | ../ammo\"", "ammo")]
		[InlineData("test=\"rating div 2 = 1 and not(grouped)\"", "rating grouped")]
		[InlineData("select=\"child::skill\"", "skill")]
		[InlineData("name=\"Skill\"", "")]
		public void OnlyElementNamesAreRead(string attribute, string names)
		{
			Assert.Equal(names, string.Join(" ", StylesheetNames.ReadBy(Xml.Parse(
				"<xsl:x xmlns:xsl=\"http://www.w3.org/1999/XSL/Transform\" " + attribute + " />"))));
		}
	}
}
