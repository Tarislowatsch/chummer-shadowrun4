using System;
using System.Collections;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// Sort ListViewItems in reverse chronological order.
	/// </summary>
	public class SortByDate : IComparer
	{
		public int Compare(object objX, object objY)
		{
			ListViewItem lx = objX as ListViewItem;
			ListViewItem ly = objY as ListViewItem;

			return DateTime.Compare(DateTime.Parse(ly.Text), DateTime.Parse(lx.Text));
		}
	}
}