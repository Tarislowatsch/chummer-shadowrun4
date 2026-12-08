using System;
using System.IO;
using Xunit.Abstractions;

namespace Chummer.Tests.Kernel
{
	// A file as a theory argument, named in full and repo-relative.
	// - xUnit cuts a string argument after 50 characters: pack paths then share one test name
	// - an absolute path would also name the case differently on every checkout
	public sealed class RepoFile : IXunitSerializable
	{
		// - for the xUnit deserializer only
		public RepoFile()
		{
		}

		private RepoFile(string relativePath)
		{
			RelativePath = relativePath;
		}

		// - forward slashes: the name reads the same on every machine
		public string RelativePath { get; private set; }

		// - the exact string the discovery produced: lookups compare paths ordinally
		public string FullPath =>
			Path.Combine(DataPaths.RepoRoot, RelativePath.Replace('/', Path.DirectorySeparatorChar));

		public static RepoFile At(string fullPath)
		{
			string root = DataPaths.RepoRoot + Path.DirectorySeparatorChar;
			if (!fullPath.StartsWith(root, StringComparison.Ordinal))
				throw new ArgumentException(fullPath + " is not under " + root, nameof(fullPath));

			return new RepoFile(fullPath.Substring(root.Length).Replace(Path.DirectorySeparatorChar, '/'));
		}

		public void Deserialize(IXunitSerializationInfo info)
		{
			RelativePath = info.GetValue<string>(nameof(RelativePath));
		}

		public void Serialize(IXunitSerializationInfo info)
		{
			info.AddValue(nameof(RelativePath), RelativePath);
		}

		public override string ToString()
		{
			return RelativePath;
		}
	}
}
