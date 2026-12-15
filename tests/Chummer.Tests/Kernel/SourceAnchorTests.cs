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

		// - "test file name" -> uses, exact: each searches by name and survives a move into a folder
		// - a new use in the same file, such as a fixed path, raises the count
		private static readonly IReadOnlyDictionary<string, int> KnownFileNames =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				// - finds Program.cs in any folder, and names it in the failure message
				{ "CrashHandlerTests.cs Program.cs", 2 },
				// - skips the list's own file, and proves the scan reached a real one
				{ "ObsoleteRegistryValuesTests.cs clsObsoleteRegistryValues.cs", 1 },
				{ "ObsoleteRegistryValuesTests.cs clsOptions.cs", 1 },
			};

		// - a split or a move into a folder breaks a key by file: tables name a type or a member
		// - detection tests are exempt: their files are hand-built
		// - only names of real files under Chummer/: "DetectionTests.cs" is a test suffix
		[Fact]
		public void NoTestCodeNamesAnApplicationFile()
		{
			HashSet<string> application = new HashSet<string>(SourceCorpus.Files.Select(file => file.Name),
				StringComparer.Ordinal);
			Dictionary<string, int> names = SourceCorpus.TestProjectFiles.Concat(SourceCorpus.GoldenMasterFiles)
				.Where(file => !file.Name.EndsWith("DetectionTests.cs", StringComparison.Ordinal))
				.SelectMany(file => file.Source.Code
					.SelectMany(line => FileName.Matches(line).Cast<Match>())
					.Select(match => match.Groups[1].Value)
					.Where(application.Contains)
					.Select(name => file.Name + " " + name))
				.GroupBy(key => key, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

			PinReport.AssertEqual("Application file names in test code (key by type or member)", 
				KnownFileNames, names);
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
