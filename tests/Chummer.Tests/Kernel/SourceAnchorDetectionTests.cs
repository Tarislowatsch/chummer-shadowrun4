using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public class SourceAnchorDetectionTests
	{
		private static readonly SourceLines Source = SourceLines.Of(new[]
		{
			"public class Gear",
			"{",
			"	public void Create(XmlNode objXmlGear)",
			"	{",
			"		foreach (XmlNode objXmlChild in objXmlGear.SelectNodes(\"gears/usegear\"))",
			"			Add(objXmlChild);",
			"		// objXmlGear.SelectNodes(\"addweapon\")",
			"	}",
			"",
			"	public void Load(XmlNode objNode)",
			"	{",
			"		_strName = objNode[\"name\"].InnerText;",
			"		_strAlt = objNode[\"name\"].InnerText;",
			"	}",
			"}",
		});

		private static SourceAnchors.Resolution Resolve(string member, string snippet, int occurrence = 0, int of = 0)
		{
			return SourceAnchors.Resolve(new SourceAnchor(member, snippet, occurrence, of),
				new[] { new SourceCorpus.SourceFile("x.cs", Source) });
		}

		[Fact]
		public void ASnippetInItsMemberResolvesToItsLine()
		{
			SourceAnchors.Resolution resolution = Resolve("Gear.Create", "SelectNodes(\"gears/usegear\")");

			Assert.Null(resolution.Failure);
			Assert.Equal(5, resolution.Line);
		}

		// - the mutation a line number cannot see: the code moved, the line still holds something
		[Fact]
		public void ASnippetInAnotherMemberOfTheFileFails()
		{
			Assert.Contains("not in", Resolve("Gear.Load", "SelectNodes(\"gears/usegear\")").Failure);
		}

		[Fact]
		public void ASnippetOnlyInACommentFails()
		{
			Assert.Contains("not in", Resolve("Gear.Create", "SelectNodes(\"addweapon\")").Failure);
		}

		[Fact]
		public void AnUnknownMemberFails()
		{
			Assert.Contains("no member", Resolve("Gear.Save", "objNode").Failure);
		}

		[Fact]
		public void AMemberOfAStaticClassResolves()
		{
			SourceLines source = SourceLines.Of(new[]
			{
				"public static class TraditionList",
				"{",
				"	public static string DrainOf(string strFile)",
				"	{",
				"		return objNode[\"drain\"].InnerText;",
				"	}",
				"}",
			});

			SourceAnchors.Resolution resolution =
				SourceAnchors.Resolve(new SourceAnchor("TraditionList.DrainOf", "[\"drain\"]"),
					new[] { new SourceCorpus.SourceFile("x.cs", source) });

			Assert.Null(resolution.Failure);
			Assert.Equal(5, resolution.Line);
		}

		[Fact]
		public void ASnippetTwiceInItsMemberNeedsAnOccurrence()
		{
			Assert.Contains("2 times", Resolve("Gear.Load", "objNode[\"name\"]").Failure);
		}

		[Fact]
		public void AnOccurrencePicksOneOfSeveralHits()
		{
			Assert.Equal(12, Resolve("Gear.Load", "objNode[\"name\"]", 1, 2).Line);
			Assert.Equal(13, Resolve("Gear.Load", "objNode[\"name\"]", 2, 2).Line);
		}

		// - a hit added before the anchor would move the pick to another line
		[Fact]
		public void AHitCountOtherThanTheTotalFails()
		{
			Assert.Contains("2 times", Resolve("Gear.Load", "objNode[\"name\"]", 1, 3).Failure);
		}

		[Fact]
		public void AnOccurrenceOnAUniqueSnippetFails()
		{
			Assert.Contains("1 time", Resolve("Gear.Create", "Add(objXmlChild)", 1, 2).Failure);
		}

		[Theory]
		[InlineData(-1, 0)]
		[InlineData(1, 0)]
		[InlineData(0, 2)]
		[InlineData(1, 1)]
		[InlineData(3, 2)]
		public void AnOccurrenceThatPicksNoHitIsRejected(int occurrence, int of)
		{
			Assert.Throws<ArgumentException>(() => new SourceAnchor("Gear.Load", "objNode", occurrence, of));
		}

		[Fact]
		public void AnEmptySnippetIsRejected()
		{
			Assert.Throws<ArgumentException>(() => new SourceAnchor("Gear.Create", ""));
		}

		[Fact]
		public void TheSiteNamesFileAndLine()
		{
			Assert.Equal("x.cs:5", Resolve("Gear.Create", "SelectNodes(\"gears/usegear\")").Site);
		}

		// - the anchor names no file: a split or a move must not stale it
		[Fact]
		public void AMemberInAFileUnderAFolderResolves()
		{
			SourceCorpus.SourceFile other = new SourceCorpus.SourceFile("clsOther.cs",
				SourceLines.Of(new[] { "public class Other", "{", "	public void Create()", "	{", "	}", "}" }));
			SourceCorpus.SourceFile moved = new SourceCorpus.SourceFile("Equipment/Gear.cs", Source);

			SourceAnchors.Resolution resolution = SourceAnchors.Resolve(
				new SourceAnchor("Gear.Create", "SelectNodes(\"gears/usegear\")"), new[] { other, moved });

			Assert.Null(resolution.Failure);
			Assert.Same(moved, resolution.File);
			Assert.Equal("Gear.cs:5", resolution.Site);
		}

		[Fact]
		public void ASnippetInTwoFilesFailsTheCount()
		{
			SourceCorpus.SourceFile[] files =
			{
				new SourceCorpus.SourceFile("a.cs", Source),
				new SourceCorpus.SourceFile("b.cs", Source),
			};

			SourceAnchors.Resolution resolution = SourceAnchors.Resolve(
				new SourceAnchor("Gear.Create", "SelectNodes(\"gears/usegear\")"), files);

			Assert.Contains("2 times", resolution.Failure);
			Assert.Null(resolution.File);
		}

		[Theory]
		[InlineData("// see frmCreate.cs:120", true)]
		[InlineData("Add(item); // then (:345) after it", true)]
		[InlineData("/* clsUnique.cs:5589 */", true)]
		[InlineData("Site(\"x.cs:3\"); // and x.cs:4", true)]
		[InlineData("Site(\"x.cs:3\");", false)]
		[InlineData("// a \"file.cs:NNNN\" pointer", false)]
		[InlineData("// at 12:30, a ratio of 1:20", false)]
		public void OnlyALineNumberInACommentCounts(string line, bool cited)
		{
			Assert.Equal(cited ? new[] { 1 } : new int[0], CommentPointerLines(line));
		}

		[Theory]
		[InlineData("{ \"clsEquipment.cs\", 221 },", true)]
		[InlineData("new Lookup(\"frmCreate.cs\", arg)", true)]
		[InlineData("{ \"frmCreate.cs required/oneof/metatype\", \"why\" },", true)]
		[InlineData("Resolve(\"frmX.Designer.cs\")", true)]
		[InlineData("path.EndsWith(\".Designer.cs\")", false)]
		[InlineData("GetFiles(dir, \"*.cs\")", false)]
		[InlineData("{ \"frmCreate required/oneof/metatype\", \"why\" },", false)]
		public void AFileNameOpeningALiteralCounts(string line, bool named)
		{
			Assert.Equal(named, Regex.IsMatch(line, SourceAnchors.FileNamePattern));
		}

		[Fact]
		public void ABlockCommentCountsOnEveryLine()
		{
			Assert.Equal(new[] { 2 }, CommentPointerLines("/*", "  clsUnique.cs:5589", "*/"));
		}

		private static IEnumerable<int> CommentPointerLines(params string[] raw)
		{
			return SourceAnchors.CommentPointerLines(raw, SourceLines.Of(raw).Code);
		}
	}
}
