using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// What the rules ask the user while they evaluate a bonus. Every question returns false if the user cancels it.
	/// </summary>
	public interface ISelectionPrompt
	{
		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickText(string strDescription, string strForced, out string strText);

		/// <param name="lstAttributes">Codes of the attributes on offer, e.g. BOD.</param>
		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickAttribute(string strDescription, List<string> lstAttributes, string strForced, out string strAttribute);

		/// <param name="strDescription">Empty for the prompt's own text.</param>
		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickItem(string strDescription, List<ListItem> lstItems, string strForced, out string strItem);

		/// <summary>
		/// Pick one of the character's Restricted items, or enter another one.
		/// </summary>
		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickRestrictedItem(Character objCharacter, string strForced, out string strItem);
	}
}
