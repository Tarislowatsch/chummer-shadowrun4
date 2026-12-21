using System;

namespace Chummer
{
	/// <summary>
	/// A Magician in creation may have 2 x the higher Rating of Spellcasting and Ritual Spellcasting in Spells.
	/// </summary>
	public static class SpellLimit
	{
		/// <summary>
		/// Whether the character may not add another Spell.
		/// </summary>
		public static bool IsReached(Character objCharacter)
		{
			if (objCharacter.IgnoreRules)
				return false;

			int intRating = 0;
			foreach (Skill objSkill in objCharacter.Skills)
			{
				if (!objSkill.KnowledgeSkill && (objSkill.Name == "Spellcasting" || objSkill.Name == "Ritual Spellcasting"))
					intRating = Math.Max(intRating, objSkill.Rating);
			}

			int intMaximum = 2 * intRating + new ImprovementManager(objCharacter).ValueOf(Improvement.ImprovementType.SpellLimit);
			return objCharacter.Spells.Count >= intMaximum;
		}
	}
}
