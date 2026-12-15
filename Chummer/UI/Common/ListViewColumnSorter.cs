using System;
using System.Collections;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// Sort ListViewColumns.
	/// </summary>
	public class ListViewColumnSorter : IComparer
	{
		private int _intColumnToSort;
		private SortOrder _objOrderOfSort;
		private readonly CaseInsensitiveComparer _objObjectCompare;

		public ListViewColumnSorter()
		{
			_intColumnToSort = 0;
			_objOrderOfSort = SortOrder.None;
			_objObjectCompare = new CaseInsensitiveComparer();
		}

		public int Compare(object x, object y)
		{
			int compareResult;

			// Cast the objects to be compared to ListViewItem objects
			ListViewItem listviewX = (ListViewItem)x;
			ListViewItem listviewY = (ListViewItem)y;

			// Compare the two items
			if (_intColumnToSort == 0)
				compareResult = DateTime.Compare(DateTime.Parse(listviewX.SubItems[_intColumnToSort].Text), DateTime.Parse(listviewY.SubItems[_intColumnToSort].Text));
			else if (_intColumnToSort == 1)
				compareResult = _objObjectCompare.Compare(Convert.ToInt32(listviewX.SubItems[_intColumnToSort].Text.Replace("¥", string.Empty).Replace(",", string.Empty).Replace(" ", string.Empty)), Convert.ToInt32(listviewY.SubItems[_intColumnToSort].Text.Replace("¥", string.Empty).Replace(",", string.Empty).Replace(" ", string.Empty)));
			else
				compareResult = _objObjectCompare.Compare(listviewX.SubItems[_intColumnToSort].Text, listviewY.SubItems[_intColumnToSort].Text);
			
			// Calculate correct return value based on object comparison
			if (_objOrderOfSort == SortOrder.Ascending)
				return compareResult;
			else if (_objOrderOfSort == SortOrder.Descending)
				return (-compareResult);
			else
				return 0;
		}

		/// <summary>
		/// Column number to sort on.
		/// </summary>
		public int SortColumn
		{
			get
			{
				return _intColumnToSort;
			}
			set
			{
				_intColumnToSort = value;
			}
		}

		/// <summary>
		/// SortOrder to be used.
		/// </summary>
		public SortOrder Order
		{
			get
			{
				return _objOrderOfSort;
			}
			set
			{
				_objOrderOfSort = value;
			}
		}
	}
}