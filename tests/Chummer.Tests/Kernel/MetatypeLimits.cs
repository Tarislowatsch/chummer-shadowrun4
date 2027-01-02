using System.Collections.Generic;
using System.Linq;

namespace Chummer.Tests.Kernel
{
	// - MetatypeEditor puts these names together: no literal spells them
	// - CritterExpressionTests fails once the code stops reading a suffix
	public static class MetatypeLimits
	{
		private static readonly string[] Attributes =
			{ "bod", "agi", "rea", "str", "cha", "int", "log", "wil", "edg", "mag", "res", "ini", "ess" };

		public static IReadOnlyList<string> AllFields => new[] { "min", "max", "aug" }.SelectMany(Fields).ToArray();

		public static string[] Fields(string suffix)
		{
			return Attributes.Select(attribute => attribute + suffix).ToArray();
		}
	}
}
