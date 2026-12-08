using System.Collections.Generic;
using Xunit;

namespace Chummer.Tests.Kernel
{
	// - TheoryData<T1, T2> has no constructor from rows, unlike TheoryData<T>
	public static class TheoryCases
	{
		public static TheoryData<T1, T2> Of<T1, T2>(IEnumerable<(T1, T2)> rows)
		{
			TheoryData<T1, T2> cases = new TheoryData<T1, T2>();
			foreach ((T1 first, T2 second) in rows)
				cases.Add(first, second);
			return cases;
		}
	}
}
