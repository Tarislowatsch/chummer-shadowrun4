using System;

namespace Chummer
{
	/// <summary>
	/// What a character pays in Karma.
	/// </summary>
	public sealed class KarmaCost
	{
		private readonly Character _objCharacter;
		private readonly CharacterOptions _objOptions;
		private readonly ImprovementManager _objImprovementManager;

		public KarmaCost(Character objCharacter)
		{
			_objCharacter = objCharacter;
			_objOptions = objCharacter.Options;
			_objImprovementManager = new ImprovementManager(objCharacter);
		}

		/// <summary>
		/// The value the price of the next point builds on.
		/// </summary>
		public int AttributeValue(string strAttribute)
		{
			Attribute objAttribute = _objCharacter.GetAttribute(strAttribute);
			if (IsMagicOrResonance(strAttribute) && _objOptions.SpecialKarmaCostBasedOnShownValue)
				return objAttribute.Value - _objCharacter.EssencePenalty;
			return objAttribute.Value + objAttribute.AttributeValueModifiers;
		}

		public int Attribute(string strAttribute)
		{
			int intCost = (AttributeValue(strAttribute) + 1) * _objOptions.KarmaAttribute;
			// The house rule prices the metatype minimum as 1.
			if (!IsMagicOrResonance(strAttribute) && _objOptions.AlternateMetatypeAttributeKarma)
				intCost -= (_objCharacter.GetAttribute(strAttribute).MetatypeMinimum - 1) * _objOptions.KarmaAttribute;
			return intCost;
		}

		public int Skill(Skill objSkill)
		{
			int intCost = objSkill.KnowledgeSkill ? KnowledgeSkill(objSkill) : ActiveSkill(objSkill);
			if (objSkill.CostsDoubleByTrait)
				intCost *= 2;
			if (objSkill.KnowledgeSkill && objSkill.Rating == 0 && objSkill.SkillCategory == "Language"
				&& _objImprovementManager.ValueOf(Improvement.ImprovementType.AdeptLinguistics) > 0)
				intCost = 0;
			return intCost;
		}

		public static int Specialization(CharacterOptions objOptions)
		{
			return objOptions.KarmaSpecialization;
		}

		// A group's price depends on the options alone: its control knows no character.
		public static int SkillGroup(CharacterOptions objOptions, int intRating)
		{
			if (intRating == 0)
				return objOptions.KarmaNewSkillGroup;
			return (intRating + 1) * objOptions.KarmaImproveSkillGroup;
		}

		/// <summary>
		/// The price of an Initiate or Submersion Grade.
		/// </summary>
		public static int Grade(CharacterOptions objOptions, int intGrade, bool blnGroup, bool blnOrdeal)
		{
			// In whole percent: 1.0 - 0.2 - 0.2 is slightly more than 0.6 and rounds up too far.
			int intPercent = 100;
			if (blnGroup)
				intPercent -= 20;
			if (blnOrdeal)
				intPercent -= 20;
			return Convert.ToInt32(Math.Ceiling((10 + intGrade * objOptions.KarmaInitiation) * intPercent / 100.0));
		}

		/// <summary>
		/// The price of bonding a Focus.
		/// </summary>
		public static int Focus(CharacterOptions objOptions, Gear objFocus)
		{
			return objFocus.Rating * objOptions.KarmaFocus(objFocus.Name);
		}

		public static int NewComplexForm(CharacterOptions objOptions, TechProgram objProgram)
		{
			// The house rule prices every new Complex Form like a Spell.
			if (objOptions.AlternateComplexFormCost)
				return objOptions.KarmaSpell;
			return IsSkillsoft(objProgram) ? objOptions.KarmaComplexFormSkillsoft : objOptions.KarmaNewComplexForm;
		}

		/// <summary>
		/// The price of raising a Complex Form by one.
		/// </summary>
		public static int ComplexForm(CharacterOptions objOptions, TechProgram objProgram)
		{
			return IsSkillsoft(objProgram) ? objOptions.KarmaComplexFormSkillsoft : (objProgram.Rating + 1) * objOptions.KarmaImproveComplexForm;
		}

		/// <summary>
		/// The price of a new option for a Complex Form and of raising one.
		/// </summary>
		public static int ComplexFormOption(CharacterOptions objOptions, TechProgram objProgram)
		{
			return IsSkillsoft(objProgram) ? objOptions.KarmaComplexFormSkillsoft : objOptions.KarmaComplexFormOption;
		}

		/// <summary>
		/// The price of a new Martial Art and of raising one: a Quality of 5 BP.
		/// </summary>
		public static int MartialArt(CharacterOptions objOptions)
		{
			return Quality(objOptions, 5);
		}

		/// <summary>
		/// The price of a Quality worth this many BP.
		/// </summary>
		public static int Quality(CharacterOptions objOptions, int intBP)
		{
			return intBP * objOptions.KarmaQuality;
		}

		/// <summary>
		/// The price of a new Quality in career mode. A Negative one gives no Karma.
		/// </summary>
		public static int NewQuality(CharacterOptions objOptions, Quality objQuality)
		{
			return Math.Max(0, Quality(objOptions, objQuality.BP));
		}

		/// <summary>
		/// The price of getting rid of a Quality in career mode. A Positive one is given up for free.
		/// </summary>
		public static int LostQuality(CharacterOptions objOptions, Quality objQuality)
		{
			return Math.Max(0, Quality(objOptions, -objQuality.BP));
		}

		/// <summary>
		/// The price of getting rid of an Enemy.
		/// </summary>
		public static int Enemy(CharacterOptions objOptions, Contact objEnemy)
		{
			return objEnemy.Points * objOptions.KarmaContact;
		}

		/// <summary>
		/// The difference between two Qualities. A cheaper one gives no Karma back.
		/// </summary>
		public static int QualitySwap(CharacterOptions objOptions, Quality objOld, Quality objNew)
		{
			return Math.Max(0, Quality(objOptions, objNew.BP - objOld.BP));
		}

		private static bool IsSkillsoft(TechProgram objProgram)
		{
			return objProgram.Category == "Skillsofts";
		}

		// The shown-value option applies to MAG and RES only, the metatype rule to all others.
		private static bool IsMagicOrResonance(string strAttribute)
		{
			return strAttribute == "MAG" || strAttribute == "RES";
		}

		private int ActiveSkill(Skill objSkill)
		{
			if (objSkill.Rating == 0)
				return _objOptions.KarmaNewActiveSkill;
			int intCost = (objSkill.Rating + 1) * _objOptions.KarmaImproveActiveSkill;
			// A raise past 6 needs Aptitude and costs double.
			if (objSkill.Rating >= 6)
				intCost *= 2;
			return intCost;
		}

		private int KnowledgeSkill(Skill objSkill)
		{
			if (objSkill.Rating == 0)
				return _objOptions.KarmaNewKnowledgeSkill;
			return (objSkill.Rating + 1) * _objOptions.KarmaImproveKnowledgeSkill;
		}
	}
}
