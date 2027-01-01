using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Fills the lists of the selection windows.
	/// </summary>
	internal static class OfferList
	{
		/// <summary>
		/// Show the entries of a data file sorted by their translated name.
		/// </summary>
		internal static void ShowSorted(ListControl lstEntries, IEnumerable<XmlNode> objXmlEntries)
		{
			ShowSorted(lstEntries, objXmlEntries.Select(ListItem.Of).ToList());
		}

		internal static void ShowSorted(ListControl lstEntries, List<ListItem> lstItems)
		{
			lstItems.Sort(new SortListItem().Compare);
			Show(lstEntries, lstItems);
		}

		internal static void Show(ListControl lstEntries, List<ListItem> lstItems)
		{
			lstEntries.DataSource = null;
			lstEntries.ValueMember = "Value";
			lstEntries.DisplayMember = "Name";
			lstEntries.DataSource = lstItems;
		}

		/// <summary>
		/// Every category of a data file, in its order.
		/// </summary>
		internal static List<ListItem> Categories(XmlDocument objXmlDocument)
		{
			return objXmlDocument.SelectNodes("/chummer/categories/category").Cast<XmlNode>().Select(ListItem.OfCategory).ToList();
		}

		/// <summary>
		/// The entries whose shown name contains the text in any case.
		/// </summary>
		internal static IEnumerable<XmlNode> Matching(IEnumerable<XmlNode> objXmlEntries, string strText)
		{
			string strSearch = strText.ToUpper();
			return objXmlEntries.Where(objXmlEntry => ListItem.Of(objXmlEntry).Name.ToUpper().Contains(strSearch));
		}

		/// <summary>
		/// The matching entries of several categories, each with its category behind the name.
		/// </summary>
		/// <param name="funcEntries">What a category offers.</param>
		/// <param name="blnCategoryInValue">Add the category to the value: some names exist in two of them.</param>
		internal static List<ListItem> Search(IEnumerable<ListItem> lstCategories, Func<string, IEnumerable<XmlNode>> funcEntries, string strText, bool blnCategoryInValue = false)
		{
			return lstCategories.SelectMany(objCategory => Matching(funcEntries(objCategory.Value), strText).Select(ListItem.Of).Select(objItem => new ListItem
			{
				Value = blnCategoryInValue ? objItem.Value + "^" + objCategory.Value : objItem.Value,
				Name = objItem.Name + " [" + objCategory.Name + "]",
			})).ToList();
		}
	}
}
