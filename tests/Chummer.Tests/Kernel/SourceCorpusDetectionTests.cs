using System;
using Xunit;

namespace Chummer.Tests.Kernel
{
	// - hand-built files: the corpus shows today's layout, never a type moved into a folder
	public class SourceCorpusDetectionTests
	{
		private static SourceCorpus.SourceFile File(string path, params string[] lines)
		{
			return new SourceCorpus.SourceFile(path, SourceLines.Of(lines));
		}

		private static readonly SourceCorpus.SourceFile Other = File("clsOther.cs", "public class Other", "{", "}");

		[Fact]
		public void ATypeInAFileUnderAFolderIsFound()
		{
			SourceCorpus.SourceFile moved = File("Equipment/Weapon.cs", "public class Weapon", "{", "}");

			Assert.Same(moved, SourceCorpus.Declaring("Weapon", new[] { Other, moved }));
		}

		[Fact]
		public void ANestedTypeIsFoundInItsOuterTypesFile()
		{
			SourceCorpus.SourceFile file = File("clsImprovement.cs",
				"public class Improvement", "{", "	public enum ImprovementType", "	{", "	}", "}");

			Assert.Same(file, SourceCorpus.Declaring("ImprovementType", new[] { Other, file }));
		}

		[Fact]
		public void TheDesignerHalfOfAFormDoesNotCount()
		{
			SourceCorpus.SourceFile code = File("frmX.cs", "public partial class frmX : Form", "{", "}");
			SourceCorpus.SourceFile designer = File("frmX.Designer.cs", "partial class frmX", "{", "}");

			Assert.Same(code, SourceCorpus.Declaring("frmX", new[] { code, designer }));
		}

		[Fact]
		public void TwoFilesDeclaringATypeThrow()
		{
			SourceCorpus.SourceFile first = File("a.cs", "public class Weapon", "{", "}");
			SourceCorpus.SourceFile second = File("b.cs", "public class Weapon", "{", "}");

			Assert.Throws<InvalidOperationException>(() => SourceCorpus.Declaring("Weapon", new[] { first, second }));
		}

		[Fact]
		public void AnUndeclaredTypeThrows()
		{
			Assert.Throws<InvalidOperationException>(() => SourceCorpus.Declaring("Weapon", new[] { Other }));
		}

		[Fact]
		public void EachLineBelongsToItsOutermostType()
		{
			string[] types = SourceMembers.OutermostTypes(SourceLines.Of(new[]
			{
				"using System;",
				"namespace Chummer",
				"{",
				"	public enum CapacityStyle { Standard, Zero }",
				"	public class Gear",
				"	{",
				"		private class Cache { }",
				"		void A() { }",
				"	}",
				"	internal static class ChildAvail",
				"	{",
				"	}",
				"}",
			}));

			Assert.Equal(new[]
			{
				null, null, null, "CapacityStyle", "Gear", "Gear", "Gear", "Gear", "Gear",
				"ChildAvail", "ChildAvail", "ChildAvail", null,
			}, types);
		}
	}
}
