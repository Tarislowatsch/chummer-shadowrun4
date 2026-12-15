using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Chummer.Tests.Kernel
{
	// - a place in the application that outlives shifted lines: member, code snippet
	// - Phase 4 moves every line: a "file.cs:NNNN" pointer would go stale unseen
	// - no file name: the member is found in whichever file holds it
	public sealed class SourceAnchor
	{
		public SourceAnchor(string member, string snippet, int occurrence = 0, int of = 0)
		{
			if (string.IsNullOrEmpty(snippet))
				throw new ArgumentException("An empty snippet matches every line of the member.", nameof(snippet));

			bool unique = occurrence == 0 && of == 0;
			if (!unique && !(of >= 2 && occurrence >= 1 && occurrence <= of))
				throw new ArgumentException("Occurrence " + occurrence + " of " + of + " picks no hit.", nameof(occurrence));

			Member = member;
			Snippet = snippet;
			Occurrence = occurrence;
			Of = of;
		}

		// - "Class.Member" as SourceMembers.EnclosingMembers names it
		public string Member { get; }

		public string Class => Member.Substring(0, Member.IndexOf('.'));

		// - comment-free code, literals kept
		public string Snippet { get; }

		// - 1-based pick among several hits in the member, 0 when the snippet is unique there
		public int Occurrence { get; }

		// - the exact number of hits: an extra one would shift the pick unseen
		public int Of { get; }

		public string Display => Member + (Occurrence > 0 ? " #" + Occurrence + "/" + Of : "");
	}

	public static class SourceAnchors
	{
		public sealed class Resolution
		{
			public Resolution(SourceCorpus.SourceFile file, int line, string failure)
			{
				File = file;
				Line = line;
				Failure = failure;
			}

			// - null when the anchor does not resolve
			public SourceCorpus.SourceFile File { get; }

			// - "file.cs:line" as the lexer scans name their sites, never written into a table
			public string Site => File == null ? null : File.Name + ":" + Line;

			// - 1-based, 0 when the anchor does not resolve
			public int Line { get; }

			// - null when the anchor resolves, otherwise why not
			public string Failure { get; }
		}

		// - public so the detection tests can drive it with hand-built files
		public static Resolution Resolve(SourceAnchor anchor, IEnumerable<SourceCorpus.SourceFile> files)
		{
			return Resolve(anchor, MemberLines(files)[anchor.Member]);
		}

		public static Resolution Resolve(SourceAnchor anchor)
		{
			return Resolve(anchor, CachedMemberLines.Value[anchor.Member]);
		}

		// - null when the anchor resolves, otherwise "anchor (snippet): why"
		public static string FailureOf(SourceAnchor anchor)
		{
			return FailureOf(anchor, Resolve(anchor));
		}

		public static string FailureOf(SourceAnchor anchor, Resolution resolution)
		{
			return resolution.Failure == null ? null : anchor.Display + " (" + anchor.Snippet + "): " + resolution.Failure;
		}

		// - hits count over every file: a snippet in two files fails the exact count
		private static Resolution Resolve(SourceAnchor anchor,
			IEnumerable<(SourceCorpus.SourceFile File, int Index)> memberLines)
		{
			(SourceCorpus.SourceFile File, int Index)[] lines = memberLines.ToArray();
			if (lines.Length == 0)
				return Unresolved("no member " + anchor.Member);

			(SourceCorpus.SourceFile File, int Index)[] hits = lines
				.SelectMany(line => Offsets(line.File.Source.Code[line.Index], anchor.Snippet).Select(offset => line))
				.ToArray();
			if (hits.Length == 0)
				return Unresolved("snippet not in " + anchor.Member);

			int expected = Math.Max(anchor.Of, 1);
			if (hits.Length != expected)
			{
				return Unresolved("snippet " + hits.Length + (hits.Length == 1 ? " time" : " times")
					+ " in " + anchor.Member + ", expected " + expected);
			}

			(SourceCorpus.SourceFile File, int Index) hit = hits[Math.Max(anchor.Occurrence, 1) - 1];
			return new Resolution(hit.File, hit.Index + 1, null);
		}

		private static IEnumerable<int> Offsets(string code, string snippet)
		{
			for (int offset = code.IndexOf(snippet, StringComparison.Ordinal); offset >= 0;
				offset = code.IndexOf(snippet, offset + snippet.Length, StringComparison.Ordinal))
			{
				yield return offset;
			}
		}

		private static Resolution Unresolved(string failure)
		{
			return new Resolution(null, 0, failure);
		}

		// - a file name with a line number: one pattern for the code and the comment guard
		public const string FileLinePattern = @"\w\.cs:\d";

		// - a string literal opening with a file name, as a table key would: the name is group 1
		public const string FileNamePattern = @"""([A-Za-z][\w.]*\.cs)\b";

		// - comments also continue a pointer with a bare line number
		private static readonly Regex CommentPointer =
			new Regex(FileLinePattern + @"|(?<![\w.]):\d{2,}", RegexOptions.Compiled);

		// - 1-based lines whose comment cites a line number
		// - a hit the lexed code lacks sits in a comment
		public static IEnumerable<int> CommentPointerLines(string[] raw, string[] code)
		{
			return Enumerable.Range(0, raw.Length)
				.Where(i => CommentPointer.Matches(raw[i]).Count > CommentPointer.Matches(code[i]).Count)
				.Select(i => i + 1);
		}

		// - "Class.Member" -> its lines, in corpus order
		private static ILookup<string, (SourceCorpus.SourceFile File, int Index)> MemberLines(
			IEnumerable<SourceCorpus.SourceFile> files)
		{
			return files
				.SelectMany(file => SourceMembers.EnclosingMembers(file.Source)
					.Select((member, index) => (Member: member, Line: (File: file, Index: index))))
				.Where(entry => entry.Member != null)
				.ToLookup(entry => entry.Member, entry => entry.Line, StringComparer.Ordinal);
		}

		// - once: over a hundred anchors share files of up to 27k lines
		private static readonly Lazy<ILookup<string, (SourceCorpus.SourceFile File, int Index)>> CachedMemberLines =
			new Lazy<ILookup<string, (SourceCorpus.SourceFile File, int Index)>>(() => MemberLines(SourceCorpus.Files));
	}
}
