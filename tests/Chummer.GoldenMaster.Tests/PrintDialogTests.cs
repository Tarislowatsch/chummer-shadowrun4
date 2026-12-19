using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// The dialogs that receive the print document, each opened as its menu or button does.
	[Collection(AppHost.Collection)]
	public class PrintDialogTests
	{
		private const string Career = @"examples\Street Samurai.chum";
		private const string Creation = @"examples\Combat Mage.chum";

		[Fact]
		public void ExportGetsTheCharacter()
		{
			XmlDocument received = null;
			string[] stylesheets = null;
			FormHost.Shared.OpenChecked(CreatedFixture(), (form, character) => FormHost.Click(form, "mnuFileExport_Click"),
				dialog =>
				{
					received = DocumentOf<frmExport>(dialog) ?? received;
					stylesheets = FormHost.ControlField<ComboBox>(dialog, "cboXSLT").Items.Cast<string>().ToArray();
					return false;
				});

			Assert.Equal(1, CharactersIn(received));
			Assert.Contains("XML for external tools", stylesheets);
		}

		[Fact]
		public void PrintShowsTheCharacter()
		{
			XmlDocument received = null;
			FormHost.Shared.OpenChecked(CreatedFixture(), (form, character) => character.Print(),
				dialog =>
				{
					received = DocumentOf<frmViewer>(dialog) ?? received;
					return false;
				});

			Assert.Equal(1, CharactersIn(received));
		}

		[Fact]
		public void PrintMultipleShowsEveryCharacterInOneDocument()
		{
			XmlDocument received = null;
			int steps = 0;
			FormHost.Result result = FormHost.Shared.Run("print multiple", run =>
			{
				run.Answer = dialog =>
				{
					received = DocumentOf<frmViewer>(dialog) ?? received;
					return false;
				};
				using (frmPrintMultiple form = new frmPrintMultiple())
				{
					TreeView characters = FormHost.ControlField<TreeView>(form, "treCharacters");
					foreach (string fixture in new[] { Career, Creation })
						characters.Nodes.Add(new TreeNode { Tag = Path.Combine(Fixtures.CharactersDir, fixture) });
					FormHost.Click(form, "cmdPrint_Click");
					steps = FormHost.ControlField<ProgressBar>(form, "prgProgress").Maximum;
				}
				return null;
			});

			Assert.Null(result.Error);
			Assert.Equal(2, steps);
			Assert.Equal(2, CharactersIn(received));
		}

		// The export menu exists in career mode only.
		private static string CreatedFixture()
		{
			return Fixtures.RelativePaths().First(path => Fixtures.IsCreated(path) && !Fixtures.HasMugshot(path));
		}

		private static int CharactersIn(XmlDocument document)
		{
			Assert.Equal("en-us", document.DocumentElement.GetAttribute("lang"));
			return document.SelectNodes("/characters/character").Count;
		}

		private static XmlDocument DocumentOf<TForm>(Form dialog)
			where TForm : Form
		{
			return dialog is TForm ? FormHost.ControlField<XmlDocument>(dialog, "_objCharacterXML") : null;
		}
	}
}
