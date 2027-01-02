using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using static Chummer.CritterFormula;

namespace Chummer
{
	/// <summary>
	/// The Skills a Critter comes with.
	/// </summary>
	public static class CritterSkills
	{
		/// <summary>
		/// Give a new Critter the Skills of its entry in the data.
		/// </summary>
		/// <param name="objCharacter">Critter that gets them.</param>
		/// <param name="objXmlCritter">Its entry in critters.xml.</param>
		/// <param name="intForce">Force of the Critter, 0 for one without Force.</param>
		public static void AddGranted(Character objCharacter, XmlNode objXmlCritter, int intForce)
		{
			AddActiveSkills(objCharacter, objXmlCritter, intForce);
			AddGroups(objCharacter, objXmlCritter, intForce);
			AddKnowledgeSkills(objCharacter, objXmlCritter);
			if (intForce > 0)
				RaiseMaxima(objCharacter, intForce);

			// What a Mutant Critter starts with costs it no Essence.
			if (objCharacter.MetatypeCategory == "Mutant Critters")
				objCharacter.MutantCritterBaseSkills += objCharacter.Skills.Sum(objSkill => objSkill.Rating);
		}

		private static void AddActiveSkills(Character objCharacter, XmlNode objXmlCritter, int intForce)
		{
			foreach (XmlNode objXmlSkill in objXmlCritter.SelectNodes("skills/skill"))
			{
				Skill objSkill;
				if (objXmlSkill.InnerText.Contains("Exotic"))
				{
					objSkill = new Skill(objCharacter) { Name = objXmlSkill.InnerText, ExoticSkill = true, Attribute = "AGI" };
					objCharacter.Skills.Add(objSkill);
				}
				else
				{
					objSkill = objCharacter.Skills.FirstOrDefault(objListed => objListed.Name == objXmlSkill.InnerText);
					if (objSkill == null)
						continue;
				}
				Rate(objSkill, objXmlSkill, Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, intForce, 0)));
			}
		}

		private static void AddGroups(Character objCharacter, XmlNode objXmlCritter, int intForce)
		{
			foreach (XmlNode objXmlSkill in objXmlCritter.SelectNodes("skills/group"))
			{
				SkillGroup objGroup = objCharacter.SkillGroups.FirstOrDefault(objListed => objListed.Name == objXmlSkill.InnerText);
				if (objGroup == null)
					continue;
				objGroup.RatingMaximum = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, intForce, 0));
				objGroup.Rating = objGroup.RatingMaximum;
			}
		}

		private static void AddKnowledgeSkills(Character objCharacter, XmlNode objXmlCritter)
		{
			foreach (XmlNode objXmlSkill in objXmlCritter.SelectNodes("skills/knowledge"))
			{
				Skill objKnowledge = new Skill(objCharacter)
				{
					Name = objXmlSkill.InnerText,
					KnowledgeSkill = true,
					SkillCategory = objXmlSkill.Attributes["category"].InnerText,
				};
				Rate(objKnowledge, objXmlSkill, Convert.ToInt32(objXmlSkill.Attributes["rating"].InnerText));
				objCharacter.Skills.Add(objKnowledge);
			}
		}

		private static void Rate(Skill objSkill, XmlNode objXmlSkill, int intRating)
		{
			if (objXmlSkill.Attributes["spec"] != null)
				objSkill.Specialization = objXmlSkill.Attributes["spec"].InnerText;
			if (intRating > 6)
				objSkill.RatingMaximum = intRating;
			objSkill.Rating = intRating;
		}

		// The highest maximum holds for every Skill, also for one the Critter learns later.
		private static void RaiseMaxima(Character objCharacter, int intForce)
		{
			int intMaximum = Math.Max(intForce, objCharacter.Skills.Max(objSkill => objSkill.RatingMaximum));
			foreach (Skill objSkill in objCharacter.Skills)
				objSkill.RatingMaximum = intMaximum;
			foreach (SkillGroup objGroup in objCharacter.SkillGroups)
				objGroup.RatingMaximum = intMaximum;
			objCharacter.MaxSkillRating = intMaximum;
		}
	}
}
