using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Finds the entries of a data file by their English name.
	/// </summary>
	public static class CatalogLookup
	{
		/// <summary>
		/// The first entry with this name, null if the data has none.
		/// </summary>
		/// <param name="strFileName">Data file, such as gear.xml.</param>
		/// <param name="strPath">Collection and tag of the entry, such as gears/gear.</param>
		/// <param name="strName">English name of the entry.</param>
		public static XmlNode Find(string strFileName, string strPath, string strName)
		{
			return FindAll(strFileName, strPath, strName)[0];
		}

		/// <summary>
		/// The entry with this name in a category, null if the data has none.
		/// </summary>
		/// <param name="strFileName">Data file, such as gear.xml.</param>
		/// <param name="strPath">Collection and tag of the entry, such as gears/gear.</param>
		/// <param name="strName">English name of the entry.</param>
		/// <param name="strCategory">English name of its category.</param>
		public static XmlNode Find(string strFileName, string strPath, string strName, string strCategory)
		{
			return Find(strFileName, strPath + "[category = " + XPathLiteral.Of(strCategory) + "]", strName);
		}

		/// <summary>
		/// All entries with this name: some differ only in their category.
		/// </summary>
		/// <param name="strFileName">Data file, such as gear.xml.</param>
		/// <param name="strPath">Collection and tag of the entry, such as gears/gear.</param>
		/// <param name="strName">English name of the entry.</param>
		public static XmlNodeList FindAll(string strFileName, string strPath, string strName)
		{
			return XmlManager.Instance.Load(strFileName).SelectNodes("/chummer/" + strPath + "[name = " + XPathLiteral.Of(strName) + "]");
		}

		/// <summary>
		/// Entries of the categories a data file declares, in its order. Custom data may repeat one.
		/// </summary>
		public static IEnumerable<XmlNode> Categories(XmlDocument objXmlDocument)
		{
			return objXmlDocument.SelectNodes("/chummer/categories/category").Cast<XmlNode>()
				.GroupBy(objXmlCategory => objXmlCategory.InnerText).Select(objRepeated => objRepeated.First());
		}

		/// <summary>
		/// XPath condition for the entries of a category in the selected books.
		/// </summary>
		public static string InCategory(string strCategory, CharacterOptions objOptions)
		{
			return "category = " + XPathLiteral.Of(strCategory) + " and (" + objOptions.BookXPath() + ")";
		}
	}
}
