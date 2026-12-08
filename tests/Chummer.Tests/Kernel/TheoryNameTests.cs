using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.Tests.Kernel
{
	// - why a path argument must be a RepoFile: see RepoFile
	public class TheoryNameTests
	{
		// - code snippets cut at the same character, not paths
		private static readonly HashSet<string> KnownCollisions = new HashSet<string>(StringComparer.Ordinal)
		{
			"LoaderConversionDetectionTests.AConversionOfAnUnknownShapeThrows",
			"LoaderConversionDetectionTests.AGuardOnTheSameLineCountsOnlyDirectlyBeforeTheConversion",
		};

		[Fact]
		public void EveryTheoryCaseHasItsOwnName()
		{
			TheoryNames.Collision[] unexpected = TheoryNames.CollisionsAmong(TheoryNames.RunnableTheories)
				.Where(collision => !KnownCollisions.Contains(collision.Method))
				.ToArray();

			FailureReport.AssertNone("These theory cases share a name", unexpected,
				collision => collision.Name + " (" + collision.Count + " cases)");
		}

		// - a stale entry would let a new collision in the same theory through
		[Fact]
		public void AllowlistedCollisionsAllStillCollide()
		{
			HashSet<string> actual = new HashSet<string>(
				TheoryNames.CollisionsAmong(TheoryNames.RunnableTheories).Select(collision => collision.Method),
				StringComparer.Ordinal);

			FailureReport.AssertNoneInFull("These theories no longer share a case name and must be removed from "
				+ nameof(KnownCollisions), KnownCollisions.Where(entry => !actual.Contains(entry)).ToArray());
		}

		[Fact]
		public void NoTheoryArgumentIsAnAbsolutePath()
		{
			string[] absolute = TheoryNames.RunnableTheories
				.Where(method => TheoryNames.RowsOf(method).SelectMany(row => row.OfType<string>())
					.Any(argument => argument.StartsWith(DataPaths.RepoRoot, StringComparison.OrdinalIgnoreCase)))
				.Select(TheoryNames.KeyOf)
				.ToArray();

			FailureReport.AssertNone("These theories take an absolute path, not a RepoFile", absolute);
		}
	}
}
