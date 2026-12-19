using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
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

		// Called directly: RefreshView runs it on a pool thread, outside the dialog hook.
		[Fact]
		public void RefreshingTheViewerPrintsItsCharactersAgain()
		{
			XmlDocument refreshed = null;
			FormHost.Shared.OpenChecked(CreatedFixture(), (form, character) =>
			{
				using (frmViewer viewer = new frmViewer())
				{
					viewer.Characters = new List<Character> { character };
					typeof(frmViewer).GetMethod("AsyncRefresh", BindingFlags.NonPublic | BindingFlags.Instance)
						.Invoke(viewer, null);
					refreshed = DocumentOf<frmViewer>(viewer);
				}
			});

			Assert.Equal(1, CharactersIn(refreshed));
		}

		[Fact]
		public void PrintMultipleShowsEveryCharacterInOneDocument()
		{
			XmlDocument received = null;
			FormHost.Result result = FormHost.Shared.Run("print multiple", run =>
			{
				run.Answer = dialog =>
				{
					received = DocumentOf<frmViewer>(dialog) ?? received;
					return false;
				};
				using (frmPrintMultiple form = PrintMultipleForm())
					FormHost.Click(form, "cmdPrint_Click");
				return null;
			});

			Assert.Null(result.Error);
			Assert.Equal(2, CharactersIn(received));
		}

		// The button resets the bar before the dialog opens: only the loop itself shows the steps.
		[Fact]
		public void PrintMultipleMovesTheBarAfterEachCharacter()
		{
			FormHost.Result result = FormHost.Shared.Run("print multiple progress", run =>
			{
				using (frmPrintMultiple form = PrintMultipleForm())
				{
					ProgressBar bar = FormHost.ControlField<ProgressBar>(form, "prgProgress");
					MethodInfo load = typeof(frmPrintMultiple).GetMethod("LoadCharacters",
						BindingFlags.NonPublic | BindingFlags.Instance);
					List<int> steps = new List<int>();
					foreach (Character character in (IEnumerable<Character>)load.Invoke(form, null))
						steps.Add(bar.Value);
					steps.Add(bar.Value);
					return string.Join(" ", steps);
				}
			});

			Assert.Null(result.Error);
			Assert.Equal("0 1 2", result.Output);
		}

		private static frmPrintMultiple PrintMultipleForm()
		{
			frmPrintMultiple form = new frmPrintMultiple();
			TreeView characters = FormHost.ControlField<TreeView>(form, "treCharacters");
			foreach (string fixture in new[] { Career, Creation })
				characters.Nodes.Add(new TreeNode { Tag = Path.Combine(Fixtures.CharactersDir, fixture) });
			return form;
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
