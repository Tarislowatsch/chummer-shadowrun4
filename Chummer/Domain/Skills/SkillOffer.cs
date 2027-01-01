using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Skills and Skill Groups a character can choose from.
	/// </summary>
	public static class SkillOffer
	{
		/// <summary>
		/// Active Skills, of the exotic ones only those the character has.
		/// </summary>
		/// <param name="strForced">The only Skill to offer, with its specialization if it is exotic. Empty: the filter counts.</param>
		public static List<ListItem> ActiveSkills(Character objCharacter, SkillFilter objFilter, string strForced = "")
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load("skills.xml");
			List<ListItem> lstSkills = new List<ListItem>();
			foreach (XmlNode objXmlSkill in objXmlDocument.SelectNodes("/chummer/skills/skill[not(exotic)]"))
			{
				string strName = objXmlSkill["name"].InnerText;
				if (strForced != "" ? strName == strForced : objFilter.Allows(strName, objXmlSkill["category"].InnerText, objXmlSkill["skillgroup"]?.InnerText))
					lstSkills.Add(ListItem.Of(objXmlSkill));
			}

			foreach (Skill objSkill in objCharacter.Skills.Where(objSkill => objSkill.ExoticSkill))
			{
				string strSpecialization = " (" + objSkill.Specialization + ")";
				string strName = objSkill.Name + strSpecialization;
				if (strForced != "" ? strName != strForced : !objFilter.Allows(objSkill.Name, objSkill.SkillCategory, objSkill.SkillGroup))
					continue;

				XmlNode objXmlSkill = objXmlDocument.SelectSingleNode("/chummer/skills/skill[exotic = \"Yes\" and name = " + XPathLiteral.Of(objSkill.Name) + "]");
				lstSkills.Add(new ListItem { Value = strName, Name = (objXmlSkill?["translate"]?.InnerText ?? objSkill.Name) + strSpecialization });
			}
			return lstSkills;
		}

		/// <summary>
		/// Knowledge Skills the character has.
		/// </summary>
		public static List<ListItem> KnowledgeSkills(Character objCharacter)
		{
			return objCharacter.Skills.Where(objSkill => objSkill.KnowledgeSkill)
				.Select(objSkill => new ListItem { Value = objSkill.Name, Name = objSkill.DisplayName }).ToList();
		}

		/// <summary>
		/// Skill Groups with at least one Skill outside the excluded categories.
		/// </summary>
		/// <param name="strExcludedCategories">Comma-separated, may be empty.</param>
		public static List<ListItem> SkillGroups(string strExcludedCategories)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load("skills.xml");
			SkillFilter objFilter = new SkillFilter { ExcludedCategories = strExcludedCategories };
			HashSet<string> lstGroups = new HashSet<string>(objXmlDocument.SelectNodes("/chummer/skills/skill[skillgroup]").Cast<XmlNode>()
				.Where(objXmlSkill => objFilter.Allows(objXmlSkill["name"].InnerText, objXmlSkill["category"].InnerText, objXmlSkill["skillgroup"].InnerText))
				.Select(objXmlSkill => objXmlSkill["skillgroup"].InnerText));
			return objXmlDocument.SelectNodes("/chummer/skillgroups/name").Cast<XmlNode>()
				.Where(objXmlGroup => strExcludedCategories == "" || lstGroups.Contains(objXmlGroup.InnerText))
				.Select(ListItem.OfCategory).ToList();
		}
	}
}
