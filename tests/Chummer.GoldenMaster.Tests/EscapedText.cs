namespace Chummer.GoldenMaster.Tests
{
	// - one printed line per value: a line break inside it must not split the line
	internal static class EscapedText
	{
		public static string Of(string value)
		{
			return value.Replace("\\", "\\\\")
				.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t");
		}
	}
}
