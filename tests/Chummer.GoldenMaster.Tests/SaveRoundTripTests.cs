using System;
using System.IO;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - saves each fixture, loads the file again and prints it against the fixture's baseline
	// - a field the print does not show can still be lost unseen
	[Collection(AppHost.Collection)]
	public class SaveRoundTripTests
	{
		private readonly string scratchDirectory = Scratch.Fresh("SaveRoundTrip");

		[Theory]
		[MemberData(nameof(Fixtures.Characters), MemberType = typeof(Fixtures))]
		public void ASavedFixturePrintsLikeItsBaseline(string relativePath)
		{
			// PrintTests pins a known print failure: the round trip could only throw on it.
			if (PrintTests.KnownPrintFailures.ContainsKey(relativePath))
				return;

			string saved = Path.Combine(scratchDirectory, Guid.NewGuid().ToString("N") + ".chum");
			try
			{
				string print = Fixtures.InCulture(Fixtures.Baseline, () =>
				{
					Character character = Fixtures.Load(relativePath, new RecordingMugshotStore());
					character.FileName = saved;
					character.Save();
					Character reloaded = Fixtures.LoadFile(saved, new RecordingMugshotStore());
					return Fixtures.WithoutNewIds(relativePath, Fixtures.PrintLoaded(reloaded));
				});

				// Mismatch never writes: the baselines belong to PrintTests.
				string baseline = Baselines.PathFor(relativePath, Fixtures.Baseline);
				string mismatch = Baselines.Mismatch(baseline, Baselines.Format(print));
				Assert.True(mismatch == null, "Saving and loading changes the print. " + mismatch);
			}
			finally
			{
				File.Delete(saved);
			}
		}
	}
}
