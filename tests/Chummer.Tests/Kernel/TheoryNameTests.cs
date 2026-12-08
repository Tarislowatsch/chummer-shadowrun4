using Xunit;

namespace Chummer.Tests.Kernel
{
	// - why a path argument must be a RepoFile: see RepoFile
	public class TheoryNameTests
	{
		[Fact]
		public void EveryTheoryCaseHasItsOwnName()
		{
			FailureReport.AssertNone("These theory cases share a name",
				TheoryNames.CollisionsAmong(TheoryNames.RunnableTheories),
				collision => collision.Method + ": " + collision.Name + " (" + collision.Count + " cases)");
		}

		[Fact]
		public void NoTheoryArgumentIsAnAbsolutePath()
		{
			FailureReport.AssertNone("These theories take an absolute path, not a RepoFile",
				TheoryNames.TakingAbsolutePaths(TheoryNames.RunnableTheories));
		}
	}
}
