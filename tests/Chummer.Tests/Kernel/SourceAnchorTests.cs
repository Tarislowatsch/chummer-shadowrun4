using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public class SourceAnchorTests
	{
		private static readonly Regex FileLinePointer = new Regex(SourceAnchors.FileLinePattern, RegexOptions.Compiled);

		private static readonly Regex FileName = new Regex(SourceAnchors.FileNamePattern, RegexOptions.Compiled);

		// - detection tests are exempt: their sites point into hand-built source
		// - comments have their own guard below
		[Fact]
		public void NoTestCodeNamesAnApplicationLine()
		{
			string[] pointers = SourceCorpus.TestProjectFiles
				.Where(file => !file.Name.EndsWith("DetectionTests.cs", StringComparison.Ordinal))
				.SelectMany(file => file.Source.Code
					.Select((line, index) => (File: file.Name, Number: index + 1, Line: line))
					.Where(entry => FileLinePointer.IsMatch(entry.Line)))
				.Select(entry => entry.File + ":" + entry.Number + " " + entry.Line.Trim())
				.ToArray();

			FailureReport.AssertNone("Name these places with a SourceAnchor", pointers);
		}

		// - a split or a move into a folder breaks a key by file: tables name a type or a member
		// - detection tests are exempt: their files are hand-built
		// - only names of real files under Chummer/: "DetectionTests.cs" is a test suffix
		[Fact]
		public void NoTestCodeNamesAnApplicationFile()
		{
			HashSet<string> application = new HashSet<string>(SourceCorpus.Files.Select(file => file.Name),
				StringComparer.Ordinal);
			string[] names = SourceCorpus.TestProjectFiles
				.Where(file => !file.Name.EndsWith("DetectionTests.cs", StringComparison.Ordinal))
				.SelectMany(file => file.Source.Code
					.Select((line, index) => (File: file.Name, Number: index + 1, Line: line))
					.Where(entry => FileName.Matches(entry.Line).Cast<Match>()
						.Any(match => application.Contains(match.Groups[1].Value))))
				.Select(entry => entry.File + ":" + entry.Number + " " + entry.Line.Trim())
				.ToArray();

			FailureReport.AssertNone("Key these by type or member, not by file", names);
		}

		// - detection tests included: their comments cite real code
		[Fact]
		public void NoTestCommentNamesAnApplicationLine()
		{
			string[] pointers = SourceCorpus.TestProjectFiles
				.SelectMany(file =>
				{
					string[] raw = File.ReadAllLines(file.Path);
					return SourceAnchors.CommentPointerLines(raw, file.Source.Code)
						.Select(number => file.Name + ":" + number + " " + raw[number - 1].Trim());
				})
				.ToArray();

			FailureReport.AssertNone("Name these places by member, not by line", pointers);
		}
	}
}
