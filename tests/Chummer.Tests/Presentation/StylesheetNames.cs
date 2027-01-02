using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace Chummer.Tests.Presentation
{
	// - the element names a stylesheet reads from the print
	// - an unknown one reads as empty: nothing fails, the value is just missing
	public static class StylesheetNames
	{
		private static readonly string[] PathAttributes = { "select", "test", "match", "use" };

		private static readonly HashSet<string> Operators =
			new HashSet<string>(StringComparer.Ordinal) { "and", "or", "div", "mod" };

		private static readonly Regex Literal = new Regex("'[^']*'|\"[^\"]*\"", RegexOptions.Compiled);

		// - not a variable, an attribute, a function or an axis
		private static readonly Regex Name = new Regex(@"(?<![$@\w-])[A-Za-z_][\w-]*(?![\w-]|\s*\(|::)", RegexOptions.Compiled);

		public static IEnumerable<string> ReadBy(XmlDocument stylesheet)
		{
			return stylesheet.SelectNodes("//*").Cast<XmlElement>()
				.Where(element => element.NamespaceURI == "http://www.w3.org/1999/XSL/Transform")
				.SelectMany(element => PathAttributes.Select(element.GetAttribute))
				.SelectMany(path => Name.Matches(Literal.Replace(path, "''")).Cast<Match>())
				.Select(match => match.Value)
				.Where(name => !Operators.Contains(name))
				.Distinct(StringComparer.Ordinal);
		}

		public static IEnumerable<string> PrintedIn(XmlDocument schema)
		{
			return schema.SelectNodes("/printschema/element").Cast<XmlElement>()
				.Select(element => element.GetAttribute("kind").Split('/')[1])
				.Concat(schema.SelectNodes("//field/@name").Cast<XmlNode>().Select(name => name.Value));
		}
	}
}
