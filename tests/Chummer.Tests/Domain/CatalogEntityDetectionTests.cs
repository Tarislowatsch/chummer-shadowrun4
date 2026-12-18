using System.Collections.Generic;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Domain
{
	public class CatalogEntityDetectionTests
	{
		private static IReadOnlyDictionary<string, int> OwnersIn(params string[] lines)
		{
			return CatalogEntityTests.GuidOwners(new[] { new SourceCorpus.SourceFile("X.cs", SourceLines.Of(lines)) });
		}

		[Fact]
		public void AGuidFieldCountsForItsType()
		{
			IReadOnlyDictionary<string, int> owners = OwnersIn(
				"public class Widget", "{", "	private Guid _guiID = new Guid();", "}");

			Assert.Equal(1, owners["Widget"]);
		}

		[Fact]
		public void ACommentedOutFieldDoesNotCount()
		{
			Assert.Empty(OwnersIn("public class Widget", "{", "	// private Guid _guiID = new Guid();", "}"));
		}

		[Fact]
		public void AnAssignmentIsNoDeclaration()
		{
			Assert.Empty(OwnersIn("public class Widget : CatalogEntity", "{",
				"	public void Load()", "	{", "		_guiID = Guid.NewGuid();", "	}", "}"));
		}
	}
}
