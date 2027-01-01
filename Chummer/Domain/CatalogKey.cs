using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	// - the key an external tool builds from the same data file, see docs/EXPORT-FORMAT.md
	// - built from the data entry: an old save can hold a category the data has renamed
	public static class CatalogKey
	{
		private const string Separator = "|";

		/// <summary>
		/// Key of the entry with this name, empty if the data has none or several in other categories.
		/// </summary>
		/// <param name="strFileName">Data file, such as gear.xml.</param>
		/// <param name="strPath">Collection and tag of the entry, such as gears/gear.</param>
		/// <param name="strName">English name of the entry.</param>
		/// <param name="strCategory">Category that decides between entries of the same name.</param>
		public static string Of(string strFileName, string strPath, string strName, string strCategory = "")
		{
			XmlNodeList objNamesakes = CatalogLookup.FindAll(strFileName, strPath, strName);
			foreach (XmlNode objEntry in objNamesakes)
			{
				if (CategoryOf(objEntry) == strCategory)
					return Of(objEntry);
			}
			return objNamesakes.Count == 1 ? Of(objNamesakes[0]) : "";
		}

		/// <summary>
		/// Key of the entry with this name, or with the name before a suffix that Create added in brackets.
		/// </summary>
		/// <param name="strFileName">Data file, such as gear.xml.</param>
		/// <param name="strPath">Collection and tag of the entry, such as gears/gear.</param>
		/// <param name="strName">English name of the entry, maybe with the suffix.</param>
		public static string OfSuffixed(string strFileName, string strPath, string strName)
		{
			// - the full name first: some entries have brackets in their own name
			// - then from the right: the suffix can hold brackets too
			string strKey = Of(strFileName, strPath, strName);
			while (strKey == "" && strName.Contains(" ("))
			{
				strName = strName.Substring(0, strName.LastIndexOf(" (", StringComparison.Ordinal));
				strKey = Of(strFileName, strPath, strName);
			}
			return strKey;
		}

		/// <summary>
		/// Key of a data entry. One inside another entry starts with the key of that one.
		/// </summary>
		/// <param name="objEntry">Entry of a data file.</param>
		public static string Of(XmlNode objEntry)
		{
			XmlNode objCollection = objEntry.ParentNode;
			string strKey = objCollection.ParentNode == objEntry.OwnerDocument.DocumentElement
				? objCollection.Name + Separator + objEntry.Name + Separator + CategoryOf(objEntry)
				: Of(objCollection.ParentNode) + Separator + objEntry.Name;
			return strKey + Separator + objEntry["name"].InnerText;
		}

		/// <summary>
		/// Keys of all entries of a data file, in the order of the file.
		/// </summary>
		/// <param name="objData">Document of the data file.</param>
		public static IEnumerable<string> AllIn(XmlDocument objData)
		{
			// Grades have no key: cyberware.xml and bioware.xml share five of them.
			const string Entries = "/chummer/*[not(self::grades)]/*[name]";
			return objData.SelectNodes(Entries + " | " + Entries + "/metavariants/metavariant | " + Entries + "/advantages/advantage")
				.Cast<XmlNode>().Select(Of);
		}

		private static string CategoryOf(XmlNode objEntry)
		{
			return objEntry["category"] == null ? "" : objEntry["category"].InnerText;
		}
	}
}
