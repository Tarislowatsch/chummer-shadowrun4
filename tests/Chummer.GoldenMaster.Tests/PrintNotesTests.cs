using System.IO;
using System.Text;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// The print baselines only see the option on: settings/default.xml sets printnotes.
	[Collection(AppHost.Collection)]
	public class PrintNotesTests
	{
		[Fact]
		public void NotesPrintWhenTheOptionsAskForThem()
		{
			Assert.Contains("<notes>a note</notes>", Printed(true));
		}

		[Fact]
		public void NotesStayOutOtherwise()
		{
			Assert.DoesNotContain("<notes>", Printed(false));
		}

		private static string Printed(bool printNotes)
		{
			Character character = new Character();
			character.Options.PrintNotes = printNotes;
			MartialArtManeuver maneuver = new MartialArtManeuver(character);
			maneuver.Notes = "a note";

			using (MemoryStream stream = new MemoryStream())
			{
				XmlTextWriter writer = new XmlTextWriter(stream, new UTF8Encoding(false));
				maneuver.Print(writer);
				writer.Flush();
				return Encoding.UTF8.GetString(stream.ToArray());
			}
		}
	}
}
