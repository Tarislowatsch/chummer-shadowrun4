using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// Asks through the selection windows.
	/// </summary>
	public class FormSelectionPrompt : ISelectionPrompt
	{
		public bool TryPickText(string strDescription, string strForced, out string strText)
		{
			frmSelectText frmPickText = new frmSelectText();
			frmPickText.Description = strDescription;
			frmPickText.SelectedValue = strForced;
			return TryShow(frmPickText, strForced != "", () => frmPickText.SelectedValue, out strText);
		}

		public bool TryPickAttribute(string strDescription, List<string> lstAttributes, string strForced, out string strAttribute)
		{
			frmSelectAttribute frmPickAttribute = new frmSelectAttribute();
			frmPickAttribute.Description = strDescription;
			if (strForced != "")
				frmPickAttribute.SingleAttribute(strForced);
			else
				frmPickAttribute.LimitToList(lstAttributes);
			return TryShow(frmPickAttribute, strForced != "", () => frmPickAttribute.SelectedAttribute, out strAttribute);
		}

		public bool TryPickItem(string strDescription, List<ListItem> lstItems, string strForced, out string strItem)
		{
			frmSelectItem frmPickItem = new frmSelectItem();
			if (strDescription != "")
				frmPickItem.Description = strDescription;
			frmPickItem.GeneralItems = lstItems;
			frmPickItem.ForceItem = strForced;
			return TryShow(frmPickItem, strForced != "", () => frmPickItem.SelectedItem, out strItem);
		}

		public bool TryPickRestrictedItem(Character objCharacter, string strForced, out string strItem)
		{
			frmSelectItem frmPickItem = new frmSelectItem();
			frmPickItem.Character = objCharacter;
			frmPickItem.ForceItem = strForced;
			frmPickItem.AllowAutoSelect = false;
			return TryShow(frmPickItem, false, () => frmPickItem.SelectedItem, out strItem);
		}

		// A window with a forced value accepts itself: hidden, it does not flash up.
		private static bool TryShow(Form frmPrompt, bool blnHidden, Func<string> funAnswer, out string strAnswer)
		{
			using (frmPrompt)
			{
				if (blnHidden)
					frmPrompt.Opacity = 0;
				bool blnAccepted = frmPrompt.ShowDialog() != DialogResult.Cancel;
				strAnswer = blnAccepted ? funAnswer() : "";
				return blnAccepted;
			}
		}
	}
}
