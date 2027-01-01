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
	}
}
