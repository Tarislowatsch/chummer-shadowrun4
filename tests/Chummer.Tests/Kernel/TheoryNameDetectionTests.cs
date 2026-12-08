using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Chummer.Tests.Kernel
{
	// - the real guard only shows today's names are unique, never what a collision looks like
	public class TheoryNameDetectionTests
	{
		private const string LongPrefix = "custom content/Audio and Vision Enhancement Options/";

		[Fact]
		public void StringsAlikeInTheirFirstFiftyCharactersCollide()
		{
			TheoryNames.Collision collision =
				Assert.Single(TheoryNames.CollisionsAmong(Methods(nameof(Probes.TakesLongStrings))));

			Assert.Equal("Probes.TakesLongStrings", collision.Method);
			Assert.Equal(2, collision.Count);
		}

		[Fact]
		public void StringsThatDifferEarlyDoNotCollide()
		{
			Assert.Empty(TheoryNames.CollisionsAmong(Methods(nameof(Probes.TakesShortStrings))));
		}

		[Fact]
		public void ARepoFileIsNamedInFull()
		{
			Assert.Empty(TheoryNames.CollisionsAmong(Methods(nameof(Probes.TakesRepoFiles))));
			Assert.Contains(TheoryNames.NamesOf(typeof(Probes).GetMethod(nameof(Probes.TakesRepoFiles))),
				name => name.EndsWith(LongPrefix + "override_b.xml)", StringComparison.Ordinal));
		}

		[Fact]
		public void AnAbsolutePathArgumentIsFlagged()
		{
			Assert.Equal(new[] { "Probes.TakesAbsolutePath" }, TheoryNames.TakingAbsolutePaths(
				Methods(nameof(Probes.TakesAbsolutePath)).Concat(Methods(nameof(Probes.TakesRepoFiles)))));
		}

		// - the probes below would fail the real guard if it saw them
		[Fact]
		public void AnAbstractClassHoldsNoRunnableTheory()
		{
			Assert.DoesNotContain(TheoryNames.RunnableTheories, method => method.DeclaringType == typeof(Probes));
			Assert.Contains(TheoryNames.RunnableTheories, method => method.DeclaringType == typeof(SourceAnchorDetectionTests));
		}

		[Fact]
		public void ATheoryInheritedByAConcreteClassIsSeen()
		{
			string[] keys = TheoryNames.TheoriesIn(new[] { typeof(InheritedProbes) })
				.Select(TheoryNames.KeyOf).ToArray();

			Assert.Contains("InheritedProbes.TakesShortStrings", keys);
			Assert.Contains("InheritedProbes.IsStatic", keys);
		}

		[Fact]
		public void ARepoFileRoundTripsToTheDiscoveredPath()
		{
			string path = Path.Combine(DataPaths.ChummerDataDir, "custom content", "x", "custom_x_gear.xml");

			Assert.Equal("Chummer/data/custom content/x/custom_x_gear.xml", RepoFile.At(path).RelativePath);
			Assert.Equal(path, RepoFile.At(path).FullPath);
		}

		[Fact]
		public void APathOutsideTheRepoThrows()
		{
			Assert.Throws<ArgumentException>(() => RepoFile.At(Path.Combine(Path.GetTempPath(), "a.xml")));
		}

		private static MethodInfo[] Methods(string name)
		{
			return new[] { typeof(Probes).GetMethod(name) };
		}

		// - private: neither xUnit nor RunnableTypes sees it
		private sealed class InheritedProbes : Probes
		{
		}

		// - abstract: xUnit discovers no test in it
		public abstract class Probes
		{
			public static TheoryData<RepoFile> RepoFiles()
			{
				return new TheoryData<RepoFile>(new[] { "override_a.xml", "override_b.xml" }
					.Select(name => RepoFile.At(Path.Combine(DataPaths.ChummerDataDir, LongPrefix + name))));
			}

			public static TheoryData<string> AbsolutePaths()
			{
				return new TheoryData<string>(new[] { DataPaths.ChummerDataDir });
			}

			[Theory]
			[MemberData(nameof(AbsolutePaths))]
			public void TakesAbsolutePath(string path)
			{
				Assert.NotNull(path);
			}

			[Theory]
			[InlineData(LongPrefix + "override_a.xml")]
			[InlineData(LongPrefix + "override_b.xml")]
			public void TakesLongStrings(string path)
			{
				Assert.NotNull(path);
			}

			[Theory]
			[InlineData("a.xml")]
			[InlineData("b.xml")]
			public void TakesShortStrings(string path)
			{
				Assert.NotNull(path);
			}

			[Theory]
			[MemberData(nameof(RepoFiles))]
			public void TakesRepoFiles(RepoFile file)
			{
				Assert.NotNull(file);
			}

			[Theory]
			[InlineData("a.xml")]
			public static void IsStatic(string path)
			{
				Assert.NotNull(path);
			}
		}
	}
}
