using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Chummer
{
	/// <summary>
	/// One way to feed a Weapon, such as 2, 50 and d for 2x50(d).
	/// </summary>
	public sealed class AmmoOption
	{
		// - old saves have the number of clips at the end: 10(ml)x4
		// - a feed without a number has no parentheses: belt
		// - Additional Clip puts a second number in front: 2x4x10(ml)
		private const string Pattern = @"^(?:(?<count>\d+)x)*(?:(?<rounds>\d+)(?:\((?<feed>\w+)\))?|(?<feed>.+?))(?:x(?<count>\d+))?$";

		private AmmoOption(string strOption)
		{
			Match objOption = Regex.Match(strOption, Pattern);
			Count = objOption.Groups["count"].Captures.Cast<Capture>().Aggregate(1, (intCount, objCount) => intCount * Convert.ToInt32(objCount.Value));
			Rounds = objOption.Groups["rounds"].Success ? Convert.ToInt32(objOption.Groups["rounds"].Value) : (int?)null;
			string strFeed = objOption.Groups["feed"].Value;
			Feed = strFeed == "external" ? "external source" : strFeed;
		}

		/// <summary>
		/// The parts of the English ammunition of a Weapon.
		/// </summary>
		public static IEnumerable<AmmoOption> AllIn(string strAmmo)
		{
			return Regex.Split(strAmmo, @" or | \+ |/").Select(strOption => new AmmoOption(strOption));
		}

		/// <summary>
		/// Number of clips or barrels.
		/// </summary>
		public int Count { get; }

		/// <summary>
		/// Rounds in each of them, null if the text has no number.
		/// </summary>
		public int? Rounds { get; }

		/// <summary>
		/// Code of the feed, empty if the text has the number alone.
		/// </summary>
		public string Feed { get; }
	}
}
