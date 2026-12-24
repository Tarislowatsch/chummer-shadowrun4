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
	}
}
