using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// What a character in creation spends its Build Points or Karma on, one value per item.
	/// </summary>
	public sealed class BuildPointBreakdown
	{
		public int Budget { get; set; }

		/// <summary>
		/// Lowers the rest, but does not count as spent.
		/// </summary>
		public int Metatype { get; set; }

		public int Contacts { get; set; }
		public int Enemies { get; set; }
		public int PositiveQualities { get; set; }
		public int NegativeQualities { get; set; }
		public int Attributes { get; set; }
		public int SpecialAttributes { get; set; }
		public int SkillGroups { get; set; }
		public int ActiveSkills { get; set; }
		public int KnowledgeSkills { get; set; }
		public int Nuyen { get; set; }
		public int Spells { get; set; }
		public int Foci { get; set; }
		public int Spirits { get; set; }
		public int Sprites { get; set; }
		public int ComplexForms { get; set; }
		public int Maneuvers { get; set; }
		public int Initiation { get; set; }

		/// <summary>
		/// Points from Enemies and Negative Qualities above the limit. They are gained, but not given back.
		/// </summary>
		public int NotRefunded { get; set; }

		/// <summary>
		/// Cost of each enabled Primary and Special Attribute.
		/// </summary>
		public Dictionary<string, int> AttributeCosts { get; } = new Dictionary<string, int>();

		/// <summary>
		/// Without a budget the spent points show at least this much.
		/// </summary>
		public int FreestyleMinimum { get; set; }

		public int FreeKnowledgeSkillPointsLeft { get; set; }

		public int Spent
		{
			get
			{
				return Contacts + Enemies + PositiveQualities + NegativeQualities
					+ Attributes + SpecialAttributes + SkillGroups + ActiveSkills + KnowledgeSkills
					+ Nuyen + Spells + Foci + Spirits + Sprites
					+ ComplexForms + Maneuvers + Initiation;
			}
		}

		public int Remaining
		{
			get { return Budget - Metatype - Spent - NotRefunded; }
		}
	}
}
