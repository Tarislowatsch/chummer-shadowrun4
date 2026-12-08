using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.Tests.Kernel
{
	public static class TheoryCases
	{
		public static TheoryData<RepoFile> Files(IEnumerable<string> paths)
		{
			return new TheoryData<RepoFile>(paths.Select(RepoFile.At));
		}

		// - TheoryData<T1, T2> has no constructor from rows, unlike TheoryData<T>
		public static TheoryData<T1, T2> Of<T1, T2>(IEnumerable<(T1, T2)> rows)
		{
			TheoryData<T1, T2> cases = new TheoryData<T1, T2>();
			foreach ((T1 first, T2 second) in rows)
				cases.Add(first, second);
			return cases;
		}
	}
}
