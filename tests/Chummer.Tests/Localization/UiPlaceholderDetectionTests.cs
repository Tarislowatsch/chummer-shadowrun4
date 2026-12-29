using System.Collections.Generic;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class UiPlaceholderDetectionTests
	{
		[Theory]
		[InlineData("spend {1} on {0}", "{0} for {1}", null)]
		[InlineData("{0} costs {1}", "{0}", "{0} {1} / {0}")]
		[InlineData("by {0}, for {0}", "by {0}, for {1}", "{0} / {0} {1}")]
		[InlineData("by {0}, for {0}", "by {0}", null)]
		[InlineData("no value", "{0}", " / {0}")]
		public void ReportsOnlyADifferentSetOfPlaceholders(string english, string translated, string expected)
		{
			IReadOnlyDictionary<string, string> found = Differences("A", english,
				new EnglishStrings.Entry(1, "A", translated));

			Assert.Equal(expected, found.TryGetValue("A", out string difference) ? difference : null);
		}

		// - Load overwrites known keys only: a text without an English twin is never shown
		[Fact]
		public void SkipsAKeyEnglishDoesNotHave()
		{
			Assert.Empty(Differences("A", "{0}", new EnglishStrings.Entry(1, "B", "text")));
		}

		private static IReadOnlyDictionary<string, string> Differences(string key, string english,
			EnglishStrings.Entry translated)
		{
			return UiPlaceholders.Differences(new Dictionary<string, string> { { key, english } }, new[] { translated });
		}
	}
}
