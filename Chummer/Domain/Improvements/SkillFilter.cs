using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Which Active Skills a bonus offers. Everything empty: all of them. Otherwise only one of them counts.
	/// </summary>
	public class SkillFilter
	{
		/// <summary>
		/// Only Skills of this Skill Group.
		/// </summary>
		public string SkillGroup { get; set; } = "";

		/// <summary>
		/// Only Skills of this category.
		/// </summary>
		public string Category { get; set; } = "";

		/// <summary>
		/// Only Skills outside these comma-separated categories.
		/// </summary>
		public string ExcludedCategories { get; set; } = "";

		/// <summary>
		/// Only these comma-separated Skills.
		/// </summary>
		public string Skills { get; set; } = "";

		/// <summary>
		/// Whether a Skill stays in the list.
		/// </summary>
		public bool Allows(string strSkill, string strCategory, string strSkillGroup)
		{
			if (Category != "")
				return strCategory == Category;
			if (ExcludedCategories != "")
				return !Contains(ExcludedCategories, strCategory);
			if (SkillGroup != "")
				return strSkillGroup == SkillGroup;
			return Skills == "" || Contains(Skills, strSkill);
		}

		private static bool Contains(string strList, string strName)
		{
			return strList.Split(',').Any(strEntry => strEntry.Trim() == strName);
		}
	}
}
