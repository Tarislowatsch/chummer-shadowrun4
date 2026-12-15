using System.Collections.Generic;
using System.Xml;

namespace Chummer
{
	// traditions.xml and streams.xml share one shape: /chummer/traditions/tradition
	public static class TraditionList
	{
		// - the entries of active books, a blank first, sorted by shown name
		// - a saved name outside those books, or in no data file, joins the list
		public static List<ListItem> Of(string strFile, CharacterOptions objOptions, string strSaved)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load(strFile);
			List<ListItem> lstItems = new List<ListItem>();
			lstItems.Add(Item("", ""));
			foreach (XmlNode objXmlTradition in objXmlDocument.SelectNodes("/chummer/traditions/tradition[" + objOptions.BookXPath() + "]"))
				lstItems.Add(Item(objXmlTradition));
			if (strSaved != "" && !lstItems.Exists(objItem => objItem.Value == strSaved))
			{
				XmlNode objXmlSaved = Find(objXmlDocument, strSaved);
				lstItems.Add(objXmlSaved != null ? Item(objXmlSaved) : Item(strSaved, strSaved));
			}
			lstItems.Sort(new SortListItem().Compare);
			return lstItems;
		}

		// Empty for a name no data file knows.
		public static string DrainOf(string strFile, string strName)
		{
			// Load copies the whole document: skip it when there is no name.
			if (strName == "")
				return "";
			XmlNode objXmlTradition = Find(XmlManager.Instance.Load(strFile), strName);
			return objXmlTradition == null ? "" : objXmlTradition["drain"].InnerText;
		}

		private static XmlNode Find(XmlDocument objXmlDocument, string strName)
		{
			return objXmlDocument.SelectSingleNode("/chummer/traditions/tradition[name = " + XPathLiteral.Of(strName) + "]");
		}

		private static ListItem Item(XmlNode objXmlTradition)
		{
			XmlNode objXmlName = objXmlTradition["translate"] ?? objXmlTradition["name"];
			return Item(objXmlTradition["name"].InnerText, objXmlName.InnerText);
		}

		private static ListItem Item(string strValue, string strName)
		{
			ListItem objItem = new ListItem();
			objItem.Value = strValue;
			objItem.Name = strName;
			return objItem;
		}
	}
}
