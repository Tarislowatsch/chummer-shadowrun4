using System.IO;

namespace Chummer.GoldenMaster.Tests
{
	// - one folder per test class, emptied for every test
	// - a killed run skips the finally that deletes its file
	internal static class Scratch
	{
		internal static string Fresh(string name)
		{
			string directory = Path.Combine(Path.GetTempPath(), "Chummer.GoldenMaster." + name);
			if (Directory.Exists(directory))
				Directory.Delete(directory, true);
			Directory.CreateDirectory(directory);
			return directory;
		}
	}
}
