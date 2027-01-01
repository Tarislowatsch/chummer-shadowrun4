using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Xsl;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Presentation
{
	// - well-formed is not compilable: a bad XPath or unknown function only fails here
	// - proves the sheets compile, not that their output is right
	public class StylesheetCompilationTests
	{
		// - the exact overload both pickers call: XsltSettings.Default, XmlUrlResolver for includes
		[Theory]
		[MemberData(nameof(DataPaths.LoadableStylesheets), MemberType = typeof(DataPaths))]
		public void StylesheetCompilesAsTheAppLoadsIt(RepoFile file)
		{
			new XslCompiledTransform().Load(file.FullPath);
		}

		// - only the stylesheet that passes the print through shows the data state
		// - the print baselines leave the data state out
		[Theory]
		[MemberData(nameof(DataPaths.LoadableStylesheets), MemberType = typeof(DataPaths))]
		public void NoSheetShowsTheDataState(RepoFile file)
		{
			XmlDocument print = Xml.Load(Path.Combine(DataPaths.RepoRoot, "tests", "fixtures", "prints", "en-US", "examples", "Street Samurai.xml"));
			string without = Transform(file.FullPath, print);
			print.DocumentElement.PrependChild(print.ImportNode(Xml.Load(DataPaths.DataStateFile).DocumentElement, true));
			string with = Transform(file.FullPath, print);

			Assert.Equal(Path.GetFileName(file.FullPath) == "XML for external tools.xsl", with.Contains("<datastate>"));
			if (!with.Contains("<datastate>"))
				Assert.Equal(without, with);
		}

		private static string Transform(string stylesheet, XmlDocument print)
		{
			XslCompiledTransform transform = new XslCompiledTransform();
			transform.Load(stylesheet);
			using (StringWriter text = new StringWriter())
			{
				transform.Transform(print, null, text);
				return text.ToString();
			}
		}

		// - a .xslt nobody includes is never compiled by the theory above
		[Fact]
		public void EveryPartialSheetIsIncludedBySomeSheet()
		{
			string[] included = DataPaths.StylesheetFiles()
				.SelectMany(path => DataPaths.IncludedStylesheetPaths(path, Xml.Load(path)))
				.ToArray();

			string[] orphaned = DataPaths.PartialStylesheets()
				.Where(partial => !included.Contains(partial, StringComparer.OrdinalIgnoreCase))
				.ToArray();

			FailureReport.AssertNone(
				"These partial sheets are included by no sheet, so nothing compiles them", orphaned);
		}
	}
}