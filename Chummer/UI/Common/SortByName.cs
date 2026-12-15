using System;
using System.Collections;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// Sort TreeNodes in alphabetical order, ignoring [].
	/// </summary>
	public class SortByName : IComparer
	{
		public int Compare(object objX, object objY)
		{
			TreeNode tx = objX as TreeNode;
			TreeNode ty = objY as TreeNode;

			return string.Compare(tx.Text.Replace("[", string.Empty).Replace("]", string.Empty), ty.Text.Replace("[", string.Empty).Replace("]", string.Empty));
		}
	}
}