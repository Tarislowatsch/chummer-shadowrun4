using System.Collections.Generic;
using Xunit;
using Xunit.Sdk;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class PinnedLinesTests
	{
		[Fact]
		public void EqualLinesPass()
		{
			PinnedLines.AssertEqual("Lines", new[] { "a", "b" }, new[] { "a", "b" });
		}

		// - order and case count: a pin is exact
		[Theory]
		[InlineData("b", "a")]
		[InlineData("a", "B")]
		public void DifferentLinesFailWithTheActualLinesAsLiterals(string first, string second)
		{
			TrueException failure = Assert.Throws<TrueException>(
				() => PinnedLines.AssertEqual("Lines", new[] { "a", "b" }, new[] { first, second }));

			Assert.StartsWith("Lines:\n\"" + first + "\",\n\"" + second + "\",", failure.Message);
		}

		[Fact]
		public void ADifferentLinePrintsEscaped()
		{
			TrueException failure = Assert.Throws<TrueException>(
				() => PinnedLines.AssertEqual("Lines", new[] { "a" }, new[] { "a\"b\\c" }));

			Assert.StartsWith("Lines:\n\"a\\\"b\\\\c\",", failure.Message);
		}

		[Fact]
		public void EqualCasesPass()
		{
			PinnedLines.AssertEqual("Cases", Cases("same", "1"), Cases("same", "1"));
		}

		// null for a value means the dictionary has no such case.
		[Theory]
		[InlineData("1", "a\"b\\c", "{ \"case\", \"a\\\"b\\\\c\" }, pinned \"1\"")]
		[InlineData(null, "two\nlines", "{ \"case\", \"two\\nlines\" }, pinned nothing")]
		[InlineData("2", null, "\"case\": no case, pinned \"2\"")]
		public void DifferentCasesFailWithOneLinePerCase(
			string pinned, string actual, string expected)
		{
			TrueException failure = Assert.Throws<TrueException>(() => PinnedLines.AssertEqual(
				"Cases", Cases("same", "1", "case", pinned), Cases("same", "1", "case", actual)));

			Assert.StartsWith("Cases:\n" + expected, failure.Message);
			Assert.DoesNotContain("same", failure.Message);
		}

		[Fact]
		public void ANullResultIsReportedNotThrown()
		{
			Dictionary<string, string> actual = new Dictionary<string, string> { { "case", null } };

			TrueException failure = Assert.Throws<TrueException>(
				() => PinnedLines.AssertEqual("Cases", Cases("case", "1"), actual));

			Assert.StartsWith("Cases:\n{ \"case\", null }, pinned \"1\"", failure.Message);
		}

		private static Dictionary<string, string> Cases(params string[] keysAndValues)
		{
			Dictionary<string, string> cases = new Dictionary<string, string>();
			for (int i = 0; i < keysAndValues.Length; i += 2)
			{
				if (keysAndValues[i + 1] != null)
					cases.Add(keysAndValues[i], keysAndValues[i + 1]);
			}
			return cases;
		}
	}
}
