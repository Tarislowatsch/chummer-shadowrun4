namespace Chummer
{
	/// <summary>
	/// What the next raise of an attribute, skill or skill group costs in career mode.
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
			if (DoubledByTrait(objSkill.SkillCategory))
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

		private bool DoubledByTrait(string strCategory)
		{
			return (_objCharacter.Uneducated && (strCategory == "Technical Active" || strCategory == "Academic" || strCategory == "Professional"))
				|| (_objCharacter.Uncouth && strCategory == "Social Active")
				|| (_objCharacter.Infirm && strCategory == "Physical Active");
		}
	}
}
