using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// How a Skill Group and its Active Skills hold together.
	/// </summary>
	public static class SkillGroupRules
	{
		/// <summary>
		/// The character's Skill Group of that name. A saved character can lack it.
		/// </summary>
		public static SkillGroup Find(Character objCharacter, string strGroup)
		{
			return objCharacter.SkillGroups.FirstOrDefault(objGroup => objGroup.Name == strGroup);
		}

		public static IEnumerable<Skill> Members(Character objCharacter, string strGroup)
		{
			return objCharacter.Skills.Where(objSkill => !objSkill.KnowledgeSkill && objSkill.SkillGroup == strGroup);
		}

		/// <summary>
		/// Break the group: its skills keep their ratings and go on alone.
		/// </summary>
		// - a skill raised on its own breaks its group, grouped or not
		public static void Break(Character objCharacter, string strGroup)
		{
			SkillGroup objGroup = Find(objCharacter, strGroup);
			if (objGroup != null)
			{
				objGroup.Broken = true;
				objGroup.Rating = 0;
			}
			foreach (Skill objSkill in Members(objCharacter, strGroup))
				objSkill.IsGrouped = false;
		}

		/// <summary>
		/// The rating at which the skills form the group again: the same for all, without a specialization.
		/// </summary>
		public static int? FittingRating(Character objCharacter, SkillGroup objGroup)
		{
			Skill[] objMembers = Members(objCharacter, objGroup.Name).ToArray();
			int[] intRatings = objMembers.Select(objSkill => objSkill.Rating).Distinct().ToArray();
			if (intRatings.Length != 1 || intRatings[0] > objGroup.RatingMaximum
				|| objMembers.Any(objSkill => objSkill.Specialization != string.Empty))
				return null;
			return intRatings[0];
		}

		/// <summary>
		/// Restore every broken group that fits, if the character's options allow it.
		/// </summary>
		public static void Regroup(Character objCharacter)
		{
			if (!objCharacter.Options.AllowSkillRegrouping)
				return;
			foreach (SkillGroup objGroup in objCharacter.SkillGroups.Where(objGroup => objGroup.Broken))
			{
				int? intRating = FittingRating(objCharacter, objGroup);
				if (intRating.HasValue)
					Restore(objCharacter, objGroup, intRating.Value);
			}
		}

		/// <summary>
		/// Bring the group to what an undone raise or specialization left of its skills.
		/// </summary>
		// - a fitting group returns: at rating 0 always, above only with the regrouping option
		// - a group that no longer fits breaks again: the undone raise may have regrouped it
		public static void FollowUndo(Character objCharacter, string strGroup)
		{
			SkillGroup objGroup = Find(objCharacter, strGroup);
			if (objGroup == null)
				return;
			int? intRating = FittingRating(objCharacter, objGroup);
			if (!intRating.HasValue)
				Break(objCharacter, strGroup);
			else if (intRating == 0 || objCharacter.Options.AllowSkillRegrouping)
				Restore(objCharacter, objGroup, intRating.Value);
		}

		/// <summary>
		/// Make the group whole at this rating.
		/// </summary>
		public static void Restore(Character objCharacter, SkillGroup objGroup, int intRating)
		{
			objGroup.Broken = false;
			objGroup.Rating = intRating;
			Follow(objCharacter, objGroup);
		}

		/// <summary>
		/// Bring the skills to the rating of their group. At rating 0 they are free of it.
		/// </summary>
		public static void Follow(Character objCharacter, SkillGroup objGroup)
		{
			foreach (Skill objSkill in Members(objCharacter, objGroup.Name))
			{
				objSkill.Rating = Math.Min(objGroup.Rating, objSkill.RatingMaximum);
				objSkill.IsGrouped = objGroup.Rating > 0;
			}
		}
	}
}
