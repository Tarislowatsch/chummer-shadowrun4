using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace Chummer
{
	/// <summary>
	/// The parts of a Weapon's Damage, such as 8, P, flechette and -1 for 8P(f) (-1/m).
	/// </summary>
	public sealed class DamageData
	{
		private const string Pattern = @"^(?<value>-?\d+)(?<type>P or S|P|S)?(?:\((?<extra>[ef])\))?"
			+ @"(?: \((?<falloff>-\d+)/m\))?$";

		// The calculation divides the two values of 16P/20P: its result looks like a plain one.
		private const string TwoValues = @"[PS](?:\([ef]\))?/\d";

		// The offset stands in the parentheses or behind them: (STR/2+1)P, (STR/2)+1P.
		private const string StrengthPattern = @"^\(STR/2(?<offset>[+-]\d+)?\)(?<offset>[+-]\d+)?(?:P|S)";

		/// <param name="strRaw">Damage from the data files.</param>
		/// <param name="strCalculated">Calculated Damage in English.</param>
		public DamageData(string strRaw, string strCalculated)
		{
			Match objDamage = Regex.Match(strCalculated, Pattern);
			Parsed = objDamage.Success && !Regex.IsMatch(strRaw, TwoValues);
			if (Parsed)
			{
				Value = objDamage.Groups["value"].Value;
				Type = objDamage.Groups["type"].Value;
				Element = objDamage.Groups["extra"].Value == "e" ? "ELECTRICITY" : "";
				Flechette = objDamage.Groups["extra"].Value == "f";
				Falloff = objDamage.Groups["falloff"].Value;
			}

			StrengthBased = strRaw.Contains("STR");
			Match objStrength = Regex.Match(strRaw, StrengthPattern);
			if (objStrength.Success)
				StrengthOffset = objStrength.Groups["offset"].Captures.Cast<Capture>()
					.Sum(objOffset => Convert.ToInt32(objOffset.Value));
		}

		/// <summary>
		/// Whether the calculated Damage has parts, unlike Grenade or Special.
		/// </summary>
		public bool Parsed { get; }

		/// <summary>
		/// Damage Value, empty if not parsed.
		/// </summary>
		public string Value { get; } = "";

		/// <summary>
		/// P, S or P or S, empty if the text has none.
		/// </summary>
		public string Type { get; } = "";

		/// <summary>
		/// Code of the element, empty for none.
		/// </summary>
		public string Element { get; } = "";

		/// <summary>
		/// Whether the Damage is flechette.
		/// </summary>
		public bool Flechette { get; }

		/// <summary>
		/// Change of the Damage Value per meter, empty for none.
		/// </summary>
		public string Falloff { get; } = "";

		/// <summary>
		/// Whether the Damage from the data files depends on Strength.
		/// </summary>
		public bool StrengthBased { get; }

		/// <summary>
		/// Number added to half the Strength, null for any other formula.
		/// </summary>
		public int? StrengthOffset { get; }
	}
}
