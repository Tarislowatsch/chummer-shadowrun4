using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Rulebook
{
	// - the vision modes an entry gives its owner, for external tools
	// - no code reads the field, its values come from the books
	public static class VisionModes
	{
		private const string Field = "vision";

		public static readonly IReadOnlyCollection<string> Codes =
			new HashSet<string>(StringComparer.Ordinal)
			{
				"FLARECOMP", "LOWLIGHT", "THERMOGRAPHIC", "ULTRASOUND",
			};

		// - a new entry with such a name needs the field or a reason why not
		private static readonly Regex VisionName = new Regex(
			"vision|low.?light|thermogra|thermosense|infrared|ultrasound|flare comp|sonar|echolocat",
			RegexOptions.Compiled | RegexOptions.IgnoreCase);

		// - key "file tag name", value the type and the codes, empty where the user types the sense
		public static IEnumerable<KeyValuePair<string, string>> ModesIn(string label, XmlDocument document)
		{
			return Xml.EntriesIn(document)
				.Where(entry => TextOf(entry) != "")
				.Select(entry => new KeyValuePair<string, string>(KeyOf(label, entry),
					string.Join(" | ", entry.SelectNodes(Field).Cast<XmlElement>()
						.Select(vision => (vision.GetAttribute("type") + " " + CodeFields.CodesOf(vision, "mode")).Trim()))));
		}

		public static IEnumerable<string> MalformedIn(string label, XmlDocument document)
		{
			return Xml.EntriesIn(document)
				.Where(entry => TextOf(entry) != "" && !IsKnown(entry))
				.Select(entry => KeyOf(label, entry) + ": " + TextOf(entry));
		}

		public static IEnumerable<string> NamedWithoutModeIn(string label, XmlDocument document)
		{
			return Xml.EntriesIn(document)
				.Where(entry => TextOf(entry) == "" && VisionName.IsMatch(entry["name"].InnerText))
				.Select(entry => KeyOf(label, entry));
		}

		private static bool IsKnown(XmlElement entry)
		{
			if (TextOf(entry) == CodeFields.ChosenByTheUser(Field))
				return true;

			XmlElement[] fields = entry.SelectNodes(Field).Cast<XmlElement>().ToArray();
			return fields.Length == 1 && HasTypeFor(entry, fields[0])
				&& fields[0].ChildNodes.Count == fields[0].SelectNodes("mode").Count
				&& CodeFields.HasOnlyCodes(fields[0], "mode", Codes);
		}

		// - a spell gives the mode to its target, not to the one who knows it
		private static bool HasTypeFor(XmlElement entry, XmlElement vision)
		{
			return entry.Name == "spell"
				? vision.Attributes.Count == 1 && vision.GetAttribute("type") == "effect"
				: vision.Attributes.Count == 0;
		}

		private static string TextOf(XmlElement entry)
		{
			return CodeFields.TextOf(entry, Field);
		}

		private static string KeyOf(string label, XmlElement entry)
		{
			return label + " " + entry.Name + " " + entry["name"].InnerText;
		}
	}
}
