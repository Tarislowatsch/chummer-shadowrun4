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
		private const string Field = "element";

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
					CodeFields.CodesOf(spell, Field)));
		}

		private static bool IsKnown(XmlNode spell)
		{
			return FieldOf(spell) == CodeFields.ChosenByTheUser(Field) || CodeFields.HasOnlyCodes(spell, Field, Codes);
		}

		private static bool IsElemental(XmlNode spell)
		{
			return (spell["descriptor"]?.InnerText ?? "").Split(',').Any(part => part.Trim() == "Elemental");
		}

		private static string FieldOf(XmlNode spell)
		{
			return CodeFields.TextOf(spell, Field);
		}
	}
}
