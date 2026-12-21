namespace Chummer
{
	/// <summary>
	/// A Spirit in creation owes at most Summoning in services, a Sprite at most Compiling in tasks.
	/// </summary>
	public static class SpiritServices
	{
		/// <summary>
		/// The Active Skill whose Rating caps the services or tasks.
		/// </summary>
		public static string SkillOf(SpiritType eType)
		{
			return eType == SpiritType.Sprite ? "Compiling" : "Summoning";
		}

		/// <summary>
		/// The most services or tasks a Spirit or Sprite of the character may owe.
		/// </summary>
		public static int Maximum(Character objCharacter, SpiritType eType)
		{
			string strSkill = SkillOf(eType);
			int intRating = 0;
			foreach (Skill objSkill in objCharacter.Skills)
			{
				if (!objSkill.KnowledgeSkill && objSkill.Name == strSkill)
					intRating = objSkill.Rating;
			}
			return intRating;
		}

		/// <summary>
		/// Lower services or tasks above the Maximum, even when the character ignores the rules.
		/// </summary>
		public static void Lower(Character objCharacter, SpiritType eType)
		{
			int intMaximum = Maximum(objCharacter, eType);
			foreach (Spirit objSpirit in objCharacter.Spirits)
			{
				if (objSpirit.EntityType == eType && objSpirit.ServicesOwed > intMaximum)
					objSpirit.ServicesOwed = intMaximum;
			}
		}
	}
}
