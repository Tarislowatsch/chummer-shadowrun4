using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Everything in a character that follows from its other values, such as the penalty for heavy armor.
	/// </summary>
	public sealed class DependentValues
	{
		private const string EssenceLoss = "Essence Loss";
		private const string Cyberzombie = "Cyberzombie Attributes";

		private static readonly string[] AllAttributes =
			BuildPointCalculator.PrimaryAttributes.Concat(BuildPointCalculator.SpecialAttributes).ToArray();

		private readonly Character _objCharacter;
		private readonly ImprovementManager _objImprovementManager;
		private readonly List<CreationLimit> _lstMetLimits = new List<CreationLimit>();

		public DependentValues(Character objCharacter)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = new ImprovementManager(objCharacter);
		}

		/// <summary>
		/// The limits that lowered an Attribute further than its new bounds did.
		/// </summary>
		public IReadOnlyList<CreationLimit> MetLimits
		{
			get { return _lstMetLimits; }
		}

		/// <summary>
		/// Bring the dependent values up to date. Run it after every change: a second run changes nothing.
		/// </summary>
		/// <returns>The Knowledge Skills that replace the Active Skills of a character that burned out.</returns>
		public IReadOnlyList<Skill> Update()
		{
			List<Skill> lstGained = new List<Skill>();
			if (_objCharacter.Created)
			{
				FollowEssence();
				BurnOut(lstGained);
			}
			else
			{
				// Essence loss can cut MAG that a mutant paid for: the second pass settles that.
				for (int i = 0; i < 2; i++)
				{
					PayForMutation();
					FollowEssence();
					KeepAttributesInBounds();
				}
				FollowAttributesInCreation();
			}

			Encumber("Ballistic Encumbrance", _objCharacter.BallisticArmorEncumbrance);
			Encumber("Impact Encumbrance", _objCharacter.ImpactArmorEncumbrance);
			if (_objCharacter.Created)
				FollowDamage();
			SplitMagic();
			return lstGained;
		}

		private void FollowEssence()
		{
			int intLoss = _objCharacter.ESS.MetatypeMaximum - Convert.ToInt32(Math.Floor(_objCharacter.Essence));
			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.EssenceLoss, EssenceLoss);
			if (intLoss > 0)
				ChangeMaximum(new[] { "MAG", "RES" }, Improvement.ImprovementSource.EssenceLoss, EssenceLoss, -intLoss);

			if (_objCharacter.MetatypeCategory == "Cyberzombie")
			{
				int intModifier = _objCharacter.EssencePenalty - Convert.ToInt32(_objCharacter.EssenceMaximum);
				_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Cyberzombie, Cyberzombie);
				ChangeMaximum(BuildPointCalculator.PrimaryAttributes, Improvement.ImprovementSource.Cyberzombie, Cyberzombie, intModifier);
			}

			// The Edge of an A.I. ends at its Rating.
			if (_objCharacter.Metatype.EndsWith("A.I.") || _objCharacter.MetatypeCategory == "Technocritters" || _objCharacter.MetatypeCategory == "Protosapients")
				_objCharacter.EDG.MetatypeMaximum = _objCharacter.Rating;
		}

		private void ChangeMaximum(IEnumerable<string> lstAttributes, Improvement.ImprovementSource objSource, string strSource, int intChange)
		{
			foreach (string strAttribute in lstAttributes)
				_objImprovementManager.CreateImprovement(strAttribute, objSource, strSource, Improvement.ImprovementType.Attribute, "", 0, 1, 0, intChange);
		}

		private void BurnOut(List<Skill> lstGained)
		{
			int intLoss = _objCharacter.SpecialAttributeLoss;
			if (_objCharacter.MAGEnabled && _objCharacter.MAG.Value - intLoss < 1)
			{
				LoseAttribute("MAG", lstGained);
				_objCharacter.MAGEnabled = false;
				_objCharacter.MagicianEnabled = false;
				_objCharacter.AdeptEnabled = false;
			}
			if (_objCharacter.RESEnabled && _objCharacter.RES.Value - intLoss < 1)
			{
				LoseAttribute("RES", lstGained);
				_objCharacter.RESEnabled = false;
				_objCharacter.TechnomancerEnabled = false;
			}
		}

		private void LoseAttribute(string strAttribute, List<Skill> lstGained)
		{
			_objCharacter.GetAttribute(strAttribute).AssignLimits("0", "0", "0");
			foreach (Skill objSkill in _objCharacter.Skills.Where(objSkill => objSkill.Attribute == strAttribute && objSkill.Rating > 0).ToList())
			{
				Skill objKnowledge = new Skill(_objCharacter)
				{
					Name = objSkill.Name,
					KnowledgeSkill = true,
					SkillCategory = "Professional",
					AllowDelete = true,
				};
				objKnowledge.Rating = Math.Min(objSkill.Rating, objKnowledge.RatingMaximum);
				objSkill.Rating = 0;
				_objCharacter.Skills.Add(objKnowledge);
				lstGained.Add(objKnowledge);
			}
		}

		// A Mutant Critter pays with Essence for every 2 points in Attributes or Skills and for its Qualities.
		private void PayForMutation()
		{
			if (_objCharacter.MetatypeCategory != "Mutant Critters")
				return;
			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.MutantCritter, "");

			// MAG lost to Essence was never given back, so it does not offset other points.
			int intAttributes = AllAttributes.Select(_objCharacter.GetAttribute)
				.Sum(objAttribute => Math.Max(0, objAttribute.Value - objAttribute.MetatypeMinimum));
			int intSkills = _objCharacter.Skills.Sum(objSkill => objSkill.Rating) - _objCharacter.MutantCritterBaseSkills;
			int intQualities = _objCharacter.Qualities
				.Where(objQuality => objQuality.OriginSource != QualitySource.Metatype && objQuality.OriginSource != QualitySource.MetatypeRemovable)
				.Sum(objQuality => objQuality.MutantPoints);
			// Negative Qualities can only offset the cost of Positive ones.
			int intEssence = HalfRoundedUp(intAttributes) + HalfRoundedUp(Math.Max(0, intSkills)) + Math.Max(0, intQualities);
			intEssence = Math.Min(intEssence, _objCharacter.ESS.MetatypeMaximum - 1);
			int intIntuition = Math.Min(HalfRoundedUp(intEssence), _objCharacter.INT.TotalValue - 1);

			if (intEssence > 0)
				_objImprovementManager.CreateImprovement("", Improvement.ImprovementSource.MutantCritter, "", Improvement.ImprovementType.Essence, "", -intEssence);
			if (intIntuition > 0)
				_objImprovementManager.CreateImprovement("INT", Improvement.ImprovementSource.MutantCritter, "", Improvement.ImprovementType.Attribute, "", 0, 1, 0, 0, -intIntuition);
		}

		private static int HalfRoundedUp(int intValue)
		{
			return Convert.ToInt32(Math.Ceiling(intValue / 2m));
		}

		private void KeepAttributesInBounds()
		{
			CreationLimits objLimits = new CreationLimits(_objCharacter);
			foreach (string strAttribute in AllAttributes)
			{
				Attribute objAttribute = _objCharacter.GetAttribute(strAttribute);
				int intValue = Math.Min(Math.Max(objAttribute.Value, objAttribute.TotalMinimum), objAttribute.TotalMaximum);
				if (intValue == objAttribute.Value)
					continue;

				CreationLimit enmLimit = objLimits.AssignAttribute(strAttribute, intValue);
				if (enmLimit != CreationLimit.None && !_lstMetLimits.Contains(enmLimit))
					_lstMetLimits.Add(enmLimit);
				if (strAttribute == "MAG")
					_objCharacter.FollowFreeSpiritMaxima();
			}
		}

		private void FollowAttributesInCreation()
		{
			// Characters built using the Karma system only get free Knowledge Skills with the house rule.
			bool blnFreeKnowledge = _objCharacter.BuildMethod == CharacterBuildMethod.BP || _objCharacter.Options.FreeKarmaKnowledge;
			_objCharacter.KnowledgeSkillPoints = blnFreeKnowledge ? (_objCharacter.INT.Value + _objCharacter.LOG.Value) * 3 : 0;

			// Qualities can lower the maximum.
			if (!_objCharacter.IgnoreRules)
				_objCharacter.NuyenBP = Math.Min(_objCharacter.NuyenBP, _objCharacter.NuyenMaximumBP);

			if (_objCharacter.RESEnabled)
			{
				foreach (TechProgram objProgram in _objCharacter.TechPrograms)
					objProgram.Rating = Math.Min(objProgram.Rating, _objCharacter.RES.TotalValue);
			}
		}

		private void Encumber(string strSource, int intPenalty)
		{
			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.ArmorEncumbrance, strSource);
			if (intPenalty >= 0)
				return;
			foreach (string strAttribute in new[] { "AGI", "REA" })
				_objImprovementManager.CreateImprovement(strAttribute, Improvement.ImprovementSource.ArmorEncumbrance, strSource, Improvement.ImprovementType.Attribute, "", 0, 1, 0, 0, intPenalty);
		}

		private void FollowDamage()
		{
			int intPenalty = 0;
			if (!_objCharacter.HasImprovement(Improvement.ImprovementType.IgnoreCMPenaltyPhysical, true))
				intPenalty += DamagePenalty(_objCharacter.PhysicalCMFilled, _objCharacter.PhysicalCM);
			if (!_objCharacter.HasImprovement(Improvement.ImprovementType.IgnoreCMPenaltyStun, true))
				intPenalty += DamagePenalty(_objCharacter.StunCMFilled, _objCharacter.StunCM);

			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.ConditionMonitor, "");
			if (intPenalty < 0)
				_objImprovementManager.CreateImprovement("", Improvement.ImprovementSource.ConditionMonitor, "", Improvement.ImprovementType.ConditionMonitor, "", intPenalty);
		}

		// Overflow boxes add no penalty.
		private int DamagePenalty(int intFilled, int intBoxes)
		{
			int intCounted = Math.Min(intFilled, intBoxes) - _objCharacter.CMThresholdOffset;
			return Math.Min(0, -(intCounted / _objCharacter.CMThreshold));
		}

		// Essence loss takes the adept's side first: the magician's share drops only above MAG.
		private void SplitMagic()
		{
			if (!_objCharacter.AdeptEnabled || !_objCharacter.MagicianEnabled)
				return;
			int intMAG = _objCharacter.MAG.TotalValue;
			_objCharacter.MAGMagician = Math.Min(_objCharacter.MAGMagician, intMAG);
			_objCharacter.MAGAdept = intMAG - _objCharacter.MAGMagician;
		}
	}
}
