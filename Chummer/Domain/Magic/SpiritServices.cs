namespace Chummer
{
	/// <summary>
	/// A Spirit in creation owes at most Summoning in services, a Sprite at most Compiling in tasks.
	/// </summary>
	public static class SpiritServices
	{
		/// <summary>
		/// The most services or tasks a Spirit or Sprite of the character may owe.
		/// </summary>
		public static int Maximum(Character objCharacter, SpiritType eType)
		{
			string strSkill = eType == SpiritType.Sprite ? "Compiling" : "Summoning";
			int intRating = 0;
			foreach (Skill objSkill in objCharacter.Skills)
			{
				if (!objSkill.KnowledgeSkill && objSkill.Name == strSkill)
					intRating = objSkill.Rating;
			}
			return intRating;
		}
	}
}
