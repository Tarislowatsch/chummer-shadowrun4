using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// What the rules ask the user, for a bonus or for new equipment. Every question returns false if the user cancels it.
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

		/// <param name="objCharacter">Offers the character's Exotic Skills too.</param>
		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickSkill(Character objCharacter, string strDescription, SkillFilter objFilter, string strForced, out string strSkill);

		/// <param name="strExcludedCategories">Only groups with a Skill outside these comma-separated categories.</param>
		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickSkillGroup(string strDescription, string strExcludedCategories, string strForced, out string strSkillGroup);

		/// <param name="strCategory">Only Spells of this category, unless it is empty.</param>
		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickSpell(Character objCharacter, string strCategory, string strForced, out string strSpell);

		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickSide(string strDescription, string strForced, out string strSide);

		/// <param name="strXmlFile">Data file of the mentors: mentors.xml or paragons.xml.</param>
		bool TryPickMentor(Character objCharacter, string strXmlFile, out MentorChoice objMentor);

		/// <param name="blnMayCancel">False if the question needs an answer: the caller takes a cancelled one as 0.</param>
		bool TryPickNumber(string strDescription, int intMinimum, int intMaximum, bool blnMayCancel, out int intNumber);

		/// <param name="strForced">Answers the question without the user, unless it is empty.</param>
		bool TryPickWeaponCategory(string strDescription, string strForced, out string strCategory);
	}
}
