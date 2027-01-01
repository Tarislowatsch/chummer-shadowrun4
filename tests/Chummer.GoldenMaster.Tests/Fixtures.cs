using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	public static class Fixtures
	{
		public static string RepoRoot { get; } = FindRepoRoot();

		public static string CharactersDir => Path.Combine(RepoRoot, "tests", "fixtures", "characters");

		// Example characters, in career mode unless the name says otherwise.
		internal const string Magician = @"Another Rainy Night\Thomas McAllister.chum";
		// Two echoes at grade 2: the next one costs karma.
		internal const string Technomancer = @"Horizon Adventures\Columbian Subterfuge\Nahimana Three-Fires.chum";
		internal const string MagicianWithStackedFocus = @"constructed\Thomas McAllister (stacked focus).chum";
		internal const string MagicianInCreation = @"examples\Combat Mage.chum";
		internal const string TechnomancerInCreation = @"examples\Technomancer.chum";
		internal const string Bandril = @"Horizon Adventures\Fistful of Credsticks\Bandril.chum";
		internal const string TrollSamuraiInCreation = @"The Way of the Samurai\Troll Samurai.chum";

		// Relative paths keep test case names stable across machines.
		public static IEnumerable<string> RelativePaths()
		{
			return Directory.EnumerateFiles(CharactersDir, "*.chum", SearchOption.AllDirectories)
				.Select(path => path.Substring(CharactersDir.Length + 1))
				.OrderBy(path => path, StringComparer.Ordinal);
		}

		public static IEnumerable<object[]> Characters()
		{
			return RelativePaths().Select(path => new object[] { path });
		}

		// Printed under German as well: decimals in Print follow the thread culture.
		public static readonly string[] GermanSubset =
		{
			@"examples\Street Samurai.chum",
			TrollSamuraiInCreation,
			@"examples\Gunslinger Adept.chum",
			@"10 Mercs\Bravo Company\Mystic Adept Combat Medic.chum",
		};

		public static IEnumerable<object[]> GermanCases()
		{
			return GermanSubset.Select(path => new object[] { path });
		}

		// GetCultureInfo: a machine's own overrides of the culture must not reach the baseline.
		public static readonly CultureInfo Baseline = CultureInfo.GetCultureInfo("en-US");
		public static readonly CultureInfo German = CultureInfo.GetCultureInfo("de-DE");

		// - Load runs under the culture too: the app loads and prints on the same thread
		// - UI culture stays untouched: Chummer ships no satellite resources
		public static string Print(string relativePath, IMugshotStore mugshots = null, CultureInfo culture = null)
		{
			return WithoutNewIds(relativePath, InCulture(culture ?? Baseline,
				() => PrintLoaded(Load(relativePath, mugshots ?? new RecordingMugshotStore()))));
		}

		// - an old save has no id for a lifestyle: Load gives it a new one each time
		// - lifestyles only: any other id that changes must fail its baseline
		internal static string WithoutNewIds(string relativePath, string print)
		{
			string save = File.ReadAllText(Path.Combine(CharactersDir, relativePath));
			return Regex.Replace(print, "(?<=<lifestyle><guid>)[^<]+",
				id => save.Contains(id.Value) ? id.Value : "not in the save");
		}

		internal static T InCulture<T>(CultureInfo culture, Func<T> body)
		{
			Thread thread = Thread.CurrentThread;
			CultureInfo ambient = thread.CurrentCulture;
			thread.CurrentCulture = culture;
			try
			{
				return body();
			}
			finally
			{
				thread.CurrentCulture = ambient;
			}
		}

		internal static Character Load(string relativePath, IMugshotStore mugshots)
		{
			return LoadFile(Path.Combine(CharactersDir, relativePath), mugshots);
		}

		internal static Character LoadFile(string path, IMugshotStore mugshots)
		{
			Character character = new Character();
			character.MugshotStore = mugshots;
			character.FileName = path;
			if (!character.Load())
				throw new InvalidOperationException("Character.Load returned false for "
					+ path + ".");
			return character;
		}

		internal static void Save(Character character, string path)
		{
			character.FileName = path;
			character.Save();
		}

		internal static Character SaveAndLoad(Character character, string path)
		{
			Save(character, path);
			return LoadFile(path, new RecordingMugshotStore());
		}

		// Without the data state: it would change every baseline with every new data entry.
		internal static string PrintLoaded(Character character)
		{
			return Regex.Replace(CharacterPrint.ToXml(new[] { character }), "<datastate>.*?</datastate>", "");
		}

		// - read from the save, not the loaded character: the oracle must not depend on Load
		// - streamed: a DOM would parse every save a second time
		public static bool HasMugshot(string relativePath)
		{
			using (XmlReader save = XmlReader.Create(Path.Combine(CharactersDir, relativePath)))
				return save.ReadToFollowing("mugshot") && save.ReadElementContentAsString() != "";
		}

		// The form choice in FormHost follows this flag: read like HasMugshot.
		public static bool IsCreated(string relativePath)
		{
			using (XmlReader save = XmlReader.Create(Path.Combine(CharactersDir, relativePath)))
				return save.ReadToFollowing("created") && bool.Parse(save.ReadElementContentAsString());
		}

		private static string FindRepoRoot()
		{
			DirectoryInfo dir = new DirectoryInfo(AppContext.BaseDirectory);
			while (dir != null)
			{
				if (File.Exists(Path.Combine(dir.FullName, "ChummerCS.sln")))
					return dir.FullName;
				dir = dir.Parent;
			}

			throw new DirectoryNotFoundException(
				"Could not locate the repo root (ChummerCS.sln) above " + AppContext.BaseDirectory);
		}
	}
}
