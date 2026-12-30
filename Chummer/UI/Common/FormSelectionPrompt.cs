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

		public bool TryPickSkill(Character objCharacter, string strDescription, SkillFilter objFilter, string strForced, out string strSkill)
		{
			frmSelectSkill frmPickSkill = new frmSelectSkill(objCharacter);
			frmPickSkill.Description = strDescription;
			frmPickSkill.OnlySkillGroup = objFilter.SkillGroup;
			frmPickSkill.OnlyCategory = objFilter.Category;
			frmPickSkill.ExcludeCategory = objFilter.ExcludedCategories;
			frmPickSkill.LimitToSkill = objFilter.Skills;
			frmPickSkill.OnlySkill = strForced;
			return TryShow(frmPickSkill, strForced != "", () => frmPickSkill.SelectedSkill, out strSkill);
		}

		public bool TryPickSkillGroup(string strDescription, string strExcludedCategories, string strForced, out string strSkillGroup)
		{
			frmSelectSkillGroup frmPickSkillGroup = new frmSelectSkillGroup();
			frmPickSkillGroup.Description = strDescription;
			frmPickSkillGroup.ExcludeCategory = strExcludedCategories;
			frmPickSkillGroup.OnlyGroup = strForced;
			return TryShow(frmPickSkillGroup, strForced != "", () => frmPickSkillGroup.SelectedSkillGroup, out strSkillGroup);
		}

		public bool TryPickSpell(Character objCharacter, string strCategory, string strForced, out string strSpell)
		{
			frmSelectSpell frmPickSpell = new frmSelectSpell(objCharacter);
			frmPickSpell.LimitCategory = strCategory;
			frmPickSpell.ForceSpellName = strForced;
			return TryShow(frmPickSpell, strForced != "", () => frmPickSpell.SelectedSpell, out strSpell);
		}

		public bool TryPickSide(string strDescription, string strForced, out string strSide)
		{
			frmSelectSide frmPickSide = new frmSelectSide();
			frmPickSide.Description = strDescription;
			if (strForced == "")
				return TryShow(frmPickSide, false, () => frmPickSide.SelectedSide, out strSide);

			// This window takes a forced value without being shown.
			using (frmPickSide)
			{
				frmPickSide.ForceValue(strForced);
				strSide = frmPickSide.SelectedSide;
				return true;
			}
		}

		public bool TryPickMentor(Character objCharacter, string strXmlFile, out MentorChoice objMentor)
		{
			frmSelectMentorSpirit frmPickMentorSpirit = new frmSelectMentorSpirit(objCharacter);
			frmPickMentorSpirit.XmlFile = strXmlFile;
			return TryShow(frmPickMentorSpirit, false, () => new MentorChoice
			{
				Name = frmPickMentorSpirit.SelectedMentor,
				Bonus = frmPickMentorSpirit.BonusNode,
				Choice1 = frmPickMentorSpirit.Choice1,
				Choice1Bonus = frmPickMentorSpirit.Choice1BonusNode,
				Choice2 = frmPickMentorSpirit.Choice2,
				Choice2Bonus = frmPickMentorSpirit.Choice2BonusNode,
			}, out objMentor);
		}

		public bool TryPickNumber(string strDescription, int intMinimum, int intMaximum, bool blnMayCancel, out int intNumber)
		{
			frmSelectNumber frmPickNumber = new frmSelectNumber();
			frmPickNumber.Description = strDescription;
			frmPickNumber.Minimum = intMinimum;
			frmPickNumber.Maximum = intMaximum;
			frmPickNumber.AllowCancel = blnMayCancel;
			return TryShow(frmPickNumber, false, () => frmPickNumber.SelectedValue, out intNumber);
		}

		public bool TryPickWeaponCategory(string strDescription, string strForced, out string strCategory)
		{
			frmSelectWeaponCategory frmPickWeaponCategory = new frmSelectWeaponCategory();
			frmPickWeaponCategory.Description = strDescription;
			frmPickWeaponCategory.OnlyCategory = strForced;
			return TryShow(frmPickWeaponCategory, strForced != "", () => frmPickWeaponCategory.SelectedCategory, out strCategory);
		}

		// A window with a forced value accepts itself: hidden, it does not flash up.
		private static bool TryShow<T>(Form frmPrompt, bool blnHidden, Func<T> funAnswer, out T objAnswer)
		{
			using (frmPrompt)
			{
				if (blnHidden)
					frmPrompt.Opacity = 0;
				bool blnAccepted = frmPrompt.ShowDialog() != DialogResult.Cancel;
				objAnswer = blnAccepted ? funAnswer() : default(T);
				return blnAccepted;
			}
		}
	}
}
