using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - prints the actual lines as C# literals: a deliberate change is pasted back into the pin
	internal static class PinnedLines
	{
		public static void AssertEqual(string headline, IEnumerable<string> pinned, IEnumerable<string> actual)
		{
			string[] lines = actual.ToArray();
			Assert.True(lines.SequenceEqual(pinned, StringComparer.Ordinal),
				headline + ":\n" + string.Join("\n", lines.Select(line => Literal(line) + ",")));
		}

		// - case -> result: lists every case that differs, is missing or is not pinned
		// - a case the test no longer produces is no literal: its pin line is deleted, not replaced
		public static void AssertEqual(string headline, IReadOnlyDictionary<string, string> pinned,
			IReadOnlyDictionary<string, string> actual)
		{
			string[] differing = actual.Keys.Union(pinned.Keys, StringComparer.Ordinal)
				.Where(key => !actual.ContainsKey(key) || !pinned.ContainsKey(key)
					|| actual[key] != pinned[key])
				.OrderBy(key => key, StringComparer.Ordinal)
				.Select(key => (actual.ContainsKey(key)
						? "{ " + Literal(key) + ", " + Literal(actual[key]) + " }, "
						: Literal(key) + ": no case, ")
					+ "pinned " + (pinned.ContainsKey(key) ? Literal(pinned[key]) : "nothing"))
				.ToArray();
			Assert.True(differing.Length == 0, headline + ":\n" + string.Join("\n", differing));
		}

		// Compares only the pinned cases with this prefix: the others belong to another run.
		public static void AssertEqual(string headline, string prefix, IReadOnlyDictionary<string, string> pinned,
			IReadOnlyDictionary<string, string> actual)
		{
			AssertEqual(headline, pinned.Where(pair => pair.Key.StartsWith(prefix, StringComparison.Ordinal))
				.ToDictionary(pair => pair.Key, pair => pair.Value), actual);
		}

		// Short enough for a pin or a name.
		public static string Hash(string text)
		{
			using (SHA256 sha = SHA256.Create())
				return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text)), 0, 4).Replace("-", "");
		}

		// - null stays visible: an exception here would hide the difference being reported
		private static string Literal(string text)
		{
			return text == null ? "null" : "\"" + EscapedText.Of(text).Replace("\"", "\\\"") + "\"";
		}
	}
}
