using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer.Tests.Kernel
{
	// - no resolver, like the XmlReader tests' default: two loaders must not disagree on a DTD
	public static class Xml
	{
		public static XmlDocument Load(string path)
		{
			XmlDocument document = new XmlDocument { XmlResolver = null };
			document.Load(path);
			return document;
		}

		// - every entry of every collection: a field on the wrong kind of entry counts too
		public static IEnumerable<XmlElement> EntriesIn(XmlDocument document)
		{
			return document.SelectNodes("/chummer/*/*[name]").Cast<XmlElement>();
		}

		public static XmlDocument Parse(string text)
		{
			XmlDocument document = new XmlDocument { XmlResolver = null };
			document.LoadXml(text);
			return document;
		}
	}
}
