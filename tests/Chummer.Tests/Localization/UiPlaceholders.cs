using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Localization
{
	// - callers fill {0}, {1} by text replacement: a missing one drops its value without an error
	// - one that English lacks is never filled: the user reads the braces
	public static class UiPlaceholders
	{
		private static readonly Regex Placeholder = new Regex(@"\{\d+\}");

		// - a set: a translation may reorder or repeat a value
		public static string In(string text)
		{
			return string.Join(" ", Placeholder.Matches(text).Cast<Match>()
				.Select(match => match.Value)
				.Distinct(StringComparer.Ordinal)
				.OrderBy(value => value, StringComparer.Ordinal));
		}

		// - "key -> English placeholders / translated placeholders", one per differing text
		public static IReadOnlyDictionary<string, string> Differences(
			IReadOnlyDictionary<string, string> english, IEnumerable<EnglishStrings.Entry> translation)
		{
			return translation
				.Where(entry => entry.Text != null && entry.Key != null && english.ContainsKey(entry.Key))
				.Select(entry => new { entry.Key, English = In(english[entry.Key]), Translated = In(entry.Text) })
				.Where(entry => entry.English != entry.Translated)
				.ToDictionary(entry => entry.Key,
					entry => entry.English + " / " + entry.Translated, StringComparer.Ordinal);
		}
	}
}
