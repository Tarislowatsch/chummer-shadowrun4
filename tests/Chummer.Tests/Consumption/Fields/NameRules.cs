using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Fields
{
	// - the code decides some properties by the name of an entry, an external tool needs them as a field
	// - the field says what the code does, not what the book says
	public static class NameRules
	{
		// One field of the data files next to the code it repeats.
		public sealed class Rule
		{
			public Rule(string file, string field, string code, Func<XmlElement, string> expected)
			{
				File = file;
				Field = field;
				Code = new Regex(code, RegexOptions.Compiled);
				Expected = expected;
			}

			public string File { get; }

			public string Field { get; }

			// - matches the code lines that apply the rule
			public Regex Code { get; }

			// - the field as XML, null for an entry the rule does not touch
			public Func<XmlElement, string> Expected { get; }
		}

		public static readonly IReadOnlyList<Rule> Rules = new[]
		{
			new Rule("armor.xml", "formfitting", @"StartsWith\(""Form-Fitting",
				entry => Flag("formfitting", entry.Name == "armor" && NameOf(entry).StartsWith("Form-Fitting", StringComparison.Ordinal))),
			new Rule("gear.xml", "ammofor", @"""Ammunition""\s*&&|\bAmmoCategory\s*[!=]=", AmmoFor),
			new Rule("gear.xml", "ammocontainer", @"StartsWith\(""Spare Clip",
				entry => Flag("ammocontainer", entry.Name == "gear" && NameOf(entry).StartsWith("Spare Clip", StringComparison.Ordinal))),
			new Rule("weapons.xml", "smartlink", @"StartsWith\(""Smartgun System",
				entry => Flag("smartlink", (entry.Name == "accessory" || entry.Name == "mod")
					&& NameOf(entry).StartsWith("Smartgun System", StringComparison.Ordinal))),
		};

		// - the getter decides what the categories in ammofor are compared with
		public static readonly IReadOnlyList<string> PortedGetters = new[] { "Weapon.AmmoCategory" };

		private static string AmmoFor(XmlElement entry)
		{
			if (entry["category"]?.InnerText != "Ammunition")
				return null;

			// - the user picks the category when buying it
			if (NameOf(entry).StartsWith("Ammo:", StringComparison.Ordinal))
				return "<ammofor select=\"weaponcategory\" />";

			string category = LauncherFor(NameOf(entry));
			return category == null ? null : "<ammofor><category>" + category + "</category></ammofor>";
		}

		private static string LauncherFor(string name)
		{
			switch (name.Split(':')[0])
			{
				case "Minigrenade":
					return "Grenade Launchers";
				case "Missile":
				case "Rocket":
					return "Missile Launchers";
				case "Mortar Round":
					return "Mortar Launchers";
				default:
					return null;
			}
		}

		private static string Flag(string field, bool applies)
		{
			return applies ? "<" + field + " />" : null;
		}

		private static string NameOf(XmlElement entry)
		{
			return entry["name"]?.InnerText ?? "";
		}

		// - every entry of every collection: a field on the wrong kind of entry counts too
		public static IEnumerable<XmlElement> EntriesIn(XmlDocument document)
		{
			return document.SelectNodes("/chummer/*/*[name]").Cast<XmlElement>();
		}

		// - a field written twice or with another content differs from the expected text
		public static IEnumerable<string> MismatchesIn(Rule rule, string label, XmlDocument document)
		{
			return EntriesIn(document)
				.Select(entry => (Entry: entry, Expected: rule.Expected(entry) ?? "nothing", Actual: FieldOf(rule, entry) ?? "nothing"))
				.Where(found => found.Expected != found.Actual)
				.Select(found => label + " " + found.Entry.Name + " " + NameOf(found.Entry)
					+ ": expected " + found.Expected + ", found " + found.Actual);
		}

		public static string FieldOf(Rule rule, XmlElement entry)
		{
			string[] fields = entry.SelectNodes(rule.Field).Cast<XmlElement>().Select(field => field.OuterXml).ToArray();
			return fields.Length == 0 ? null : string.Join("", fields);
		}

		// - "field | Class.Member" -> number and hash of the lines that apply the rule there
		public static IReadOnlyDictionary<string, string> CodeSites(IEnumerable<Rule> rules, IEnumerable<SourceLines> sources)
		{
			SourceLines[] files = sources.ToArray();
			return rules.SelectMany(rule => files.SelectMany(source => SitesIn(rule, source)))
				.GroupBy(site => site.Key, site => site.Value, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count() + " " + SourceLines.Fingerprint(group),
					StringComparer.Ordinal);
		}

		private static IEnumerable<KeyValuePair<string, string>> SitesIn(Rule rule, SourceLines source)
		{
			int[] lines = Enumerable.Range(0, source.Code.Length).Where(i => rule.Code.IsMatch(source.Code[i])).ToArray();
			if (lines.Length == 0)
				return Enumerable.Empty<KeyValuePair<string, string>>();

			string[] members = SourceMembers.EnclosingMembers(source);
			return lines.Select(i => new KeyValuePair<string, string>(
				rule.Field + " | " + (members[i] ?? "(no member)"), source.Code[i].Trim()));
		}
	}
}
