using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer.Tests.Rulebook
{
	// - the descriptor Elemental does not name the element, an external tool needs it as a field
	// - no code reads the field, its values come from the books
	public static class SpellElements
	{
		// - the user types the element when learning the spell
		public const string ChosenByTheUser = "<element select=\"text\" />";

		public static readonly IReadOnlyCollection<string> Codes =
			new HashSet<string>(StringComparer.Ordinal)
			{
				"ACID", "BLAST", "ELECTRICITY", "FIRE", "ICE", "LIGHT", "METAL", "SAND", "SMOKE", "SOUND", "WATER",
			};

		public static IEnumerable<string> MismatchesIn(XmlDocument spells)
		{
			return SpellData.SpellsIn(spells)
				.Where(spell => IsElemental(spell) ? !IsKnown(spell) : FieldOf(spell) != "")
				.Select(spell => SpellData.NameOf(spell) + ": " + (IsElemental(spell) ? "Elemental" : "not Elemental")
					+ ", found " + (FieldOf(spell) == "" ? "nothing" : FieldOf(spell)));
		}

		// - name of each spell with the field, and its codes
		public static IEnumerable<KeyValuePair<string, string>> ElementsIn(XmlDocument spells)
		{
			return SpellData.SpellsIn(spells)
				.Where(spell => FieldOf(spell) != "")
				.Select(spell => new KeyValuePair<string, string>(SpellData.NameOf(spell),
					string.Join(", ", spell.SelectNodes("element").Cast<XmlNode>().Select(field => field.InnerText))));
		}

		private static bool IsKnown(XmlNode spell)
		{
			string[] fields = FieldsOf(spell);
			return FieldOf(spell) == ChosenByTheUser
				|| fields.Length > 0 && fields.Distinct().Count() == fields.Length && fields.All(IsCode);
		}

		private static bool IsCode(string field)
		{
			return Codes.Any(code => field == "<element>" + code + "</element>");
		}

		private static bool IsElemental(XmlNode spell)
		{
			return (spell["descriptor"]?.InnerText ?? "").Split(',').Any(part => part.Trim() == "Elemental");
		}

		// - a spell with two elements has the field twice
		private static string FieldOf(XmlNode spell)
		{
			return string.Concat(FieldsOf(spell));
		}

		private static string[] FieldsOf(XmlNode spell)
		{
			return spell.SelectNodes("element").Cast<XmlNode>().Select(field => field.OuterXml).ToArray();
		}
	}
}
