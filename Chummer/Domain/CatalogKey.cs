using System.Xml;

namespace Chummer
{
	// - the key an external tool builds from the same data file, see docs/EXPORT-FORMAT.md
	// - built from the data entry: an old save can hold a category the data has renamed
	public static class CatalogKey
	{
		private const string Separator = "|";

		/// <summary>
		/// Key of the entry with this name, empty if the data has none.
		/// </summary>
		/// <param name="strFileName">Data file, such as gear.xml.</param>
		/// <param name="strPath">Collection and tag of the entry, such as gears/gear.</param>
		/// <param name="strName">English name of the entry.</param>
		/// <param name="strCategory">Category that decides between entries of the same name.</param>
		public static string Of(string strFileName, string strPath, string strName, string strCategory = "")
		{
			XmlNode objFirst = null;
			foreach (XmlNode objEntry in XmlManager.Instance.Load(strFileName).SelectNodes("/chummer/" + strPath + "[name = " + XPathLiteral.Of(strName) + "]"))
			{
				if (CategoryOf(objEntry) == strCategory)
					return Of(objEntry);
				objFirst = objFirst ?? objEntry;
			}
			return Of(objFirst);
		}

		/// <summary>
		/// Key of a data entry, empty for none. One inside another entry starts with the key of that one.
		/// </summary>
		/// <param name="objEntry">Entry of a data file.</param>
		public static string Of(XmlNode objEntry)
		{
			if (objEntry == null)
				return "";

			XmlNode objCollection = objEntry.ParentNode;
			string strKey = objCollection.ParentNode == objEntry.OwnerDocument.DocumentElement
				? objCollection.Name + Separator + objEntry.Name + Separator + CategoryOf(objEntry)
				: Of(objCollection.ParentNode) + Separator + objEntry.Name;
			return strKey + Separator + objEntry["name"].InnerText;
		}

		private static string CategoryOf(XmlNode objEntry)
		{
			return objEntry["category"] == null ? "" : objEntry["category"].InnerText;
		}
	}
}
