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
			Flag("armor.xml", "formfitting", "Form-Fitting", "armor"),
			new Rule("gear.xml", "ammofor", @"""Ammunition""\s*&&|objGear\.Category != ""Ammunition""|\bAmmoCategory\s*[!=]="
				+ @"|StartsWith\(""(?:Minigrenade|Missile|Rocket|Mortar Round):""|\.Extra == strCategory\b", AmmoFor),
			new Rule("gear.xml", "ammocontainer", @"StartsWith\(""Spare Clip", ContainerFor),
			Flag("weapons.xml", "smartlink", "Smartgun System", "accessory", "mod"),
		};

		// - an empty field on every entry of these tags whose name starts with the prefix
		private static Rule Flag(string file, string field, string prefix, params string[] tags)
		{
			return new Rule(file, field, @"StartsWith\(""" + Regex.Escape(prefix),
				entry => tags.Contains(entry.Name) && NameOf(entry).StartsWith(prefix, StringComparison.Ordinal)
					? "<" + field + " />"
					: null);
		}

		// - the getter decides what the categories in ammofor are compared with
		public static readonly IReadOnlyList<string> PortedGetters = new[] { "Weapon.AmmoCategory" };

		private static string AmmoFor(XmlElement entry)
		{
			if (entry["category"]?.InnerText != "Ammunition")
				return null;

			// - the user picks the category when buying it
			if (NameOf(entry).StartsWith("Ammo:", StringComparison.Ordinal))
				return "<ammofor select=\"weaponcategory\" />";

			string weapons = WeaponsFor(NameOf(entry));
			return weapons == null ? null : "<ammofor>" + weapons + "</ammofor>";
		}

		private static string WeaponsFor(string name)
		{
			switch (name.Split(':')[0])
			{
				case "Minigrenade":
					return "<category>Grenade Launchers</category>";
				case "Missile":
				case "Rocket":
					return "<category>Missile Launchers</category>";
				case "Mortar Round":
					return "<category>Mortar Launchers</category>";
				case "Flamethrower Tank":
					return "<category>Flamethrowers</category>";
				case "Gyrojet Rocket":
					return "<weapon>FN-AAL Gyrojet Pistol</weapon>";
				case "Howitzer Round":
					return "<weapon>Howitzer</weapon>";
				case "Vehicle Heavy Mortar Round":
					return "<weapon>Heavy Mortar</weapon>";
				default:
					return null;
			}
		}

		private static string ContainerFor(XmlElement entry)
		{
			if (entry.Name != "gear")
				return null;
			if (NameOf(entry) == "Ammo Drum/Box")
				return "<ammocontainer feed=\"belt\" />";
			return NameOf(entry).StartsWith("Spare Clip", StringComparison.Ordinal) ? "<ammocontainer />" : null;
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
				.Select(entry => (Entry: entry, Expected: rule.Expected(entry) ?? "nothing",
					Actual: FieldOf(rule, entry) ?? "nothing"))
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
		public static IReadOnlyDictionary<string, string> CodeSites(IEnumerable<Rule> rules,
			IEnumerable<SourceLines> sources)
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
