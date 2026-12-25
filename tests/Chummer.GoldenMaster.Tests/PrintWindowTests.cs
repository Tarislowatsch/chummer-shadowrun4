using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Each character form keeps one print window for its character.
	[Collection(AppHost.Collection)]
	public class PrintWindowTests
	{
		private const string Career = @"10 Mercs\New Assets\Quicksilver.chum";
		private const string Creation = @"examples\Combat Mage.chum";

		[Theory]
		[InlineData(Career)]
		[InlineData(Creation)]
		public void PrintingShowsTheCharacter(string fixture)
		{
			WhilePrinting(fixture, (form, character, window) =>
				Assert.Equal(character.Name, ShownName(window)));
		}

		[Theory]
		[InlineData(Career)]
		[InlineData(Creation)]
		public void PrintingAgainUsesTheOpenWindow(string fixture)
		{
			WhilePrinting(fixture, (form, character, window) =>
			{
				character.Name = "Printed Again";

				AssertRefreshes(window, "Printed Again", () => FormHost.Click(form, "mnuFilePrint_Click"));

				Assert.Same(window, OpenWindow());
			});
		}

		// The window keeps the last sheet that worked.
		[Theory]
		[InlineData(Career)]
		[InlineData(Creation)]
		public void AnErrorWhilePrintingAgainReachesTheUser(string fixture)
		{
			WhilePrinting(fixture, (form, character, window) =>
			{
				XmlDocument before = Shown(window);
				character.Armor.Add(null);

				Exception error = Assert.Throws<TargetInvocationException>(
					() => FormHost.Click(form, "mnuFilePrint_Click"));

				character.Armor.Remove(null);
				Assert.IsType<NullReferenceException>(error.InnerException);
				Assert.Same(before, Shown(window));
				Assert.Same(window, OpenWindow());
			});
		}

		[Theory]
		[InlineData(Career)]
		[InlineData(Creation)]
		public void PrintingAfterClosingOpensANewWindow(string fixture)
		{
			WhilePrinting(fixture, (form, character, window) =>
			{
				window.Close();
				Assert.Null(OpenWindow());

				FormHost.Click(form, "tsbPrint_Click");

				Assert.NotNull(OpenWindow());
				Assert.NotSame(window, OpenWindow());
			});
		}

		[Theory]
		[InlineData(Career)]
		[InlineData(Creation)]
		public void AChangeRefreshesTheOpenWindow(string fixture)
		{
			WhilePrinting(fixture, (form, character, window) =>
			{
				character.Name = "Changed";

				AssertRefreshes(window, "Changed", () => Redraw(form));
			});
		}

		[Theory]
		[InlineData(Career)]
		[InlineData(Creation)]
		public void AChangeAfterClosingOpensNothing(string fixture)
		{
			WhilePrinting(fixture, (form, character, window) =>
			{
				window.Close();

				Redraw(form);

				Assert.Null(OpenWindow());
			});
		}

		private static void WhilePrinting(string fixture, Action<Form, Character, frmViewer> check)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Assert.Equal(fixture == Career, form is frmCareer);
				try
				{
					FormHost.Click(form, "tsbPrint_Click");
					check(form, character, OpenWindow());
				}
				finally
				{
					OpenWindow()?.Close();
				}
			}, dialog => dialog is frmViewer);
		}

		private static frmViewer OpenWindow()
		{
			return Application.OpenForms.OfType<frmViewer>().SingleOrDefault();
		}

		private static void Redraw(Form form)
		{
			if (form is frmCareer)
				((frmCareer)form).UpdateCharacterInfo();
			else
				((frmCreate)form).UpdateCharacterInfo();
		}

		private static XmlDocument Shown(frmViewer window)
		{
			return FormHost.ControlField<XmlDocument>(window, "_objCharacterXML");
		}

		// RefreshView prints on a pool thread.
		private static void AssertRefreshes(frmViewer window, string name, Action act)
		{
			XmlDocument before = Shown(window);
			act();
			Stopwatch waited = Stopwatch.StartNew();
			while (Shown(window) == before && waited.Elapsed < TimeSpan.FromSeconds(20))
				Thread.Sleep(20);
			Assert.NotSame(before, Shown(window));
			Assert.Equal(name, ShownName(window));
		}

		private static string ShownName(frmViewer window)
		{
			return Assert.Single(Shown(window).SelectNodes("/characters/character/name").Cast<XmlNode>()).InnerText;
		}
	}
}
