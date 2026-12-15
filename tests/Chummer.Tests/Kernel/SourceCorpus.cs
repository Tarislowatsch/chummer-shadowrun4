using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Chummer.Tests.Kernel
{
	// - the code-side twin of RuleCorpus: every scan of Chummer/**/*.cs reads from here
	// - lexed only: a commented-out line must not count for any scan
	public static class SourceCorpus
	{
		public sealed class SourceFile
		{
			public SourceFile(string path, SourceLines source)
			{
				Path = path;
				Source = source;
			}

			public string Path { get; }

			public string Name => System.IO.Path.GetFileName(Path);

			public SourceLines Source { get; }
		}

		public static IReadOnlyList<SourceFile> Files => CachedFiles.Value;

		// - the test project's own source, for the context graph
		public static IReadOnlyList<SourceFile> TestProjectFiles => CachedTestProjectFiles.Value;

		// - the golden master's source: its tests read application files too
		public static IReadOnlyList<SourceFile> GoldenMasterFiles => CachedGoldenMasterFiles.Value;

		// - Single: a file name shared by two folders must not pick a consumer silently
		public static SourceFile File(string name)
		{
			SourceFile[] matches = CachedFilesByName.Value[name].ToArray();
			if (matches.Length != 1)
				throw new InvalidOperationException("Expected one " + name + " under Chummer/, found " + matches.Length);

			return matches[0];
		}

		// - the code file of a type, wherever a move or split puts it
		public static SourceFile Declaring(string type)
		{
			return Single(CachedFilesByType.Value[type].ToArray(), type);
		}

		// - null when no file declares it: a framework type like Form
		public static SourceFile DeclaringOrNull(string type)
		{
			SourceFile[] matches = CachedFilesByType.Value[type].ToArray();
			return matches.Length == 0 ? null : Single(matches, type);
		}

		// - public so the detection tests can drive it with hand-built files
		public static SourceFile Declaring(string type, IEnumerable<SourceFile> files)
		{
			return Single(ByType(files)[type].ToArray(), type);
		}

		private static SourceFile Single(SourceFile[] matches, string type)
		{
			if (matches.Length != 1)
			{
				throw new InvalidOperationException(
					"Expected one file declaring " + type + " under Chummer/, found " + matches.Length);
			}

			return matches[0];
		}

		// - a form's .Designer.cs half declares it too, but holds no code a guard reads
		private static ILookup<string, SourceFile> ByType(IEnumerable<SourceFile> files)
		{
			return files
				.Where(file => !file.Name.EndsWith(".Designer.cs", StringComparison.Ordinal))
				.SelectMany(file => SourceMembers.DeclaredTypes(file.Source).Distinct(StringComparer.Ordinal)
					.Select(type => (Type: type, File: file)))
				.ToLookup(entry => entry.Type, entry => entry.File, StringComparer.Ordinal);
		}

		// - the outermost type at a "file.cs:line" site a corpus scan named
		// - tables key by it, not by file: a split keeps the type, not the file
		public static string TypeAt(string site)
		{
			int colon = site.LastIndexOf(':');
			SourceFile file = File(site.Substring(0, colon));
			string type = CachedTypes.Value[file][int.Parse(site.Substring(colon + 1)) - 1];
			if (type == null)
				throw new InvalidOperationException(site + " lies outside every type");

			return type;
		}

		// - null when the path is not part of the corpus
		public static SourceFile At(string path)
		{
			return CachedFilesByPath.Value.TryGetValue(path, out SourceFile file) ? file : null;
		}

		// - lexed once: about twenty scans walk the whole tree
		private static readonly Lazy<IReadOnlyList<SourceFile>> CachedFiles =
			new Lazy<IReadOnlyList<SourceFile>>(() => Lex("Chummer"));

		private static readonly Lazy<IReadOnlyList<SourceFile>> CachedTestProjectFiles =
			new Lazy<IReadOnlyList<SourceFile>>(() => Lex(Path.Combine("tests", "Chummer.Tests")));

		private static readonly Lazy<IReadOnlyList<SourceFile>> CachedGoldenMasterFiles =
			new Lazy<IReadOnlyList<SourceFile>>(() => Lex(Path.Combine("tests", "Chummer.GoldenMaster.Tests")));

		// - private: a scan that lists the files itself would read and lex them a second time
		// - obj/ is generated and absent from a fresh clone: results would differ between here and CI
		private static IReadOnlyList<SourceFile> Lex(string projectDir)
		{
			string generated = Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar;

			return Directory
				.EnumerateFiles(Path.Combine(DataPaths.RepoRoot, projectDir), "*.cs", SearchOption.AllDirectories)
				.Where(path => path.IndexOf(generated, StringComparison.Ordinal) < 0)
				.OrderBy(path => path, StringComparer.Ordinal)
				.Select(path => new SourceFile(path, SourceLines.Of(System.IO.File.ReadAllLines(path))))
				.ToArray();
		}

		private static readonly Lazy<IReadOnlyDictionary<string, SourceFile>> CachedFilesByPath =
			new Lazy<IReadOnlyDictionary<string, SourceFile>>(
				() => CachedFiles.Value.ToDictionary(file => file.Path, StringComparer.Ordinal));

		private static readonly Lazy<IReadOnlyDictionary<SourceFile, string[]>> CachedTypes =
			new Lazy<IReadOnlyDictionary<SourceFile, string[]>>(
				() => CachedFiles.Value.ToDictionary(file => file, file => SourceMembers.OutermostTypes(file.Source)));

		private static readonly Lazy<ILookup<string, SourceFile>> CachedFilesByType =
			new Lazy<ILookup<string, SourceFile>>(() => ByType(CachedFiles.Value));

		private static readonly Lazy<ILookup<string, SourceFile>> CachedFilesByName =
			new Lazy<ILookup<string, SourceFile>>(() => CachedFiles.Value.ToLookup(file => file.Name, StringComparer.Ordinal));
	}
}
