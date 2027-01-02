using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer.Tests.Rulebook
{
	// - fields whose value is one or more codes, or a marker for a text the user types
	public static class CodeFields
	{
		public static string ChosenByTheUser(string tag)
		{
			return "<" + tag + " select=\"text\" />";
		}

		// - attributes, blanks and other tags inside the field fail too
		public static bool HasOnlyCodes(XmlNode parent, string tag, IEnumerable<string> codes)
		{
			string[] fields = FieldsOf(parent, tag).Select(field => field.OuterXml).ToArray();
			return fields.Length > 0 && fields.Distinct().Count() == fields.Length
				&& fields.All(field => codes.Any(code => field == "<" + tag + ">" + code + "</" + tag + ">"));
		}

		public static string TextOf(XmlNode parent, string tag)
		{
			return string.Concat(FieldsOf(parent, tag).Select(field => field.OuterXml));
		}

		public static string CodesOf(XmlNode parent, string tag)
		{
			return string.Join(", ", FieldsOf(parent, tag).Select(field => field.InnerText));
		}

		private static IEnumerable<XmlNode> FieldsOf(XmlNode parent, string tag)
		{
			return parent.SelectNodes(tag).Cast<XmlNode>();
		}
	}
}
