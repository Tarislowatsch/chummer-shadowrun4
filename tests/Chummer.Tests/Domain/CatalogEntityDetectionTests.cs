using System.Collections.Generic;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Domain
{
	public class CatalogEntityDetectionTests
	{
		private static IReadOnlyDictionary<string, int> OwnersIn(params string[] lines)
		{
			return FieldOwnersIn(CatalogEntityTests.GuidField, lines);
		}

		private static IReadOnlyDictionary<string, int> FieldOwnersIn(Regex field, string[] lines)
		{
			SourceCorpus.SourceFile file = new SourceCorpus.SourceFile("X.cs", SourceLines.Of(lines));
			return CatalogEntityTests.FieldOwners(field, new[] { file });
		}

		[Fact]
		public void APageFieldCountsForItsType()
		{
			IReadOnlyDictionary<string, int> owners = FieldOwnersIn(CatalogEntityTests.PageField,
				new[] { "public class Widget", "{", "	private string _strPage = \"\";", "}" });

			Assert.Equal(1, owners["Widget"]);
		}

		[Fact]
		public void AGuidFieldCountsForItsType()
		{
			IReadOnlyDictionary<string, int> owners = OwnersIn(
				"public class Widget", "{", "	private Guid _guiID = new Guid();", "}");

			Assert.Equal(1, owners["Widget"]);
		}

		[Fact]
		public void AFieldWithoutModifierCounts()
		{
			IReadOnlyDictionary<string, int> owners = OwnersIn(
				"public class Widget", "{", "	Guid _guiID;", "}");

			Assert.Equal(1, owners["Widget"]);
		}

		[Fact]
		public void ACommentedOutFieldDoesNotCount()
		{
			Assert.Empty(OwnersIn(
				"public class Widget", "{", "	// private Guid _guiID = new Guid();", "}"));
		}

		[Fact]
		public void AnAssignmentIsNoDeclaration()
		{
			Assert.Empty(OwnersIn("public class Widget : CatalogEntity", "{",
				"	public void Load()", "	{", "		_guiID = Guid.NewGuid();", "	}", "}"));
		}
	}
}
