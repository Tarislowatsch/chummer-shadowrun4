using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// What a character in creation spends its Build Points or Karma on.
	/// </summary>
	public sealed class BuildPointCalculator
	{
		public static readonly IReadOnlyList<string> PrimaryAttributes = Array.AsReadOnly(new[] { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL" });
		public static readonly IReadOnlyList<string> SpecialAttributes = Array.AsReadOnly(new[] { "EDG", "MAG", "RES" });

		private readonly Character _objCharacter;
		private readonly CharacterOptions _objOptions;
		private readonly ImprovementManager _objImprovementManager;

		public BuildPointCalculator(Character objCharacter)
		{
			_objCharacter = objCharacter;
			_objOptions = objCharacter.Options;
			_objImprovementManager = new ImprovementManager(objCharacter);
		}

		public int PrimaryAttributeBP()
		{
			// Primary and Special Attributes are calculated separately since you can only spend a maximum of 1/2 your BP allotment on Primary Attributes.
			return AttributeBP(PrimaryAttributes, new Dictionary<string, int>());
		}

		public int SpecialAttributeBP()
		{
			return AttributeBP(SpecialAttributes, new Dictionary<string, int>());
		}

		private int AttributeBP(IEnumerable<string> lstAttributes, IDictionary<string, int> dicCosts)
		{
			int intBP = 0;
			foreach (string strAttribute in lstAttributes)
			{
				// A disabled attribute costs nothing.
				if ((strAttribute == "MAG" && !_objCharacter.MAGEnabled) || (strAttribute == "RES" && !_objCharacter.RESEnabled))
					continue;
				int intThisBP = _objCharacter.GetAttribute(strAttribute).CalculatedBP();
				intBP += intThisBP;
				dicCosts[strAttribute] = intThisBP;
			}
			return intBP;
		}

		public BuildPointBreakdown Calculate()
		{
			BuildPointBreakdown objPoints = new BuildPointBreakdown();
			int intPointsUsed = 0;
			int intNegativePoints = 0;

			if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				objPoints.Budget = _objCharacter.BuildPoints;
			else
				objPoints.Budget = _objCharacter.BuildKarma;

			// Metatype/Metavariant only cost points when working with BP (or when the Metatype Costs Karma option is enabled when working with Karma).
			if (_objCharacter.BuildMethod == CharacterBuildMethod.BP || (_objCharacter.BuildMethod == CharacterBuildMethod.Karma && _objOptions.MetatypeCostsKarma))
			{
				// Subtract the BP used for Metatype.
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					objPoints.Metatype = _objCharacter.MetatypeBP;
				else
					objPoints.Metatype = _objCharacter.MetatypeBP * _objOptions.MetatypeCostsKarmaMultiplier;
			}

			// Calculate the BP used by Contacts.
			int intContactCost = _objCharacter.ContactCost;
			intPointsUsed = 0;
			foreach (Contact objContact in _objCharacter.Contacts)
			{
				if (objContact.EntityType == ContactType.Contact && !objContact.Free)
					intPointsUsed += objContact.Points * intContactCost;
			}

			// If the option for CHA * X free points of Contacts is enabled, deduct that amount of points (or as many points have been spent if not the full amount).
			if (_objOptions.FreeContacts)
			{
				int intFreePoints = (_objCharacter.CHA.TotalValue * _objOptions.FreeContactsMultiplier);
				if (_objCharacter.BuildMethod == CharacterBuildMethod.Karma)
					intFreePoints *= _objOptions.KarmaContact;

				if (intPointsUsed >= intFreePoints)
				{
					intPointsUsed -= intFreePoints;
				}
				else
				{
					intPointsUsed = 0;
				}
			}
			// If the option for free Contacts is enabled, deduct that amount of points (or as many points have been spent if not the full amount).
			if (_objOptions.FreeContactsFlat)
			{
				int intFreePoints = _objOptions.FreeContactsFlatNumber;
				if (_objCharacter.BuildMethod == CharacterBuildMethod.Karma)
					intFreePoints *= _objOptions.KarmaContact;

				if (intPointsUsed >= intFreePoints)
				{
					intPointsUsed -= intFreePoints;
				}
				else
				{
					intPointsUsed = 0;
				}
			}
			objPoints.Contacts = intPointsUsed;

			// Calculate the BP used by Enemies. These are added to the BP since they are tehnically
			// a Negative Quality.
			intPointsUsed = _objCharacter.EnemyCost;
			intNegativePoints += intPointsUsed;
			objPoints.Enemies = intPointsUsed;

			// Calculate the BP used by Positive Qualities.
			intPointsUsed = 0;
			foreach (Quality objQuality in _objCharacter.Qualities)
			{
				if (objQuality.Type == QualityType.Positive && objQuality.ContributeToBP)
				{
					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					{
						intPointsUsed += objQuality.BP;
					}
					else
					{
						intPointsUsed += (objQuality.BP * _objOptions.KarmaQuality);
					}
				}
			}

			// Deduct the amount for free Qualities.
			if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
			{
				intPointsUsed -= _objImprovementManager.ValueOf(Improvement.ImprovementType.FreePositiveQualities);
			}
			else
			{
				intPointsUsed -= _objImprovementManager.ValueOf(Improvement.ImprovementType.FreePositiveQualities) * _objOptions.KarmaQuality;
			}

			// Include the BP used by Martial Arts. Each Rating costs 5 BP.
			foreach (MartialArt objMartialArt in _objCharacter.MartialArts)
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					intPointsUsed += objMartialArt.Rating * _objOptions.BPMartialArt;
				}
				else
				{
					intPointsUsed += (objMartialArt.Rating * 5) * _objOptions.KarmaQuality;
				}
			}
			objPoints.PositiveQualities = intPointsUsed;

			// Calculate the BP used for Negative Qualities.
			intPointsUsed = 0;
			foreach (Quality objQuality in _objCharacter.Qualities)
			{
				if (objQuality.Type == QualityType.Negative && objQuality.ContributeToBP)
				{
					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					{
						intPointsUsed += objQuality.BP;
						intNegativePoints += objQuality.BP;
					}
					else
					{
						intPointsUsed += (objQuality.BP * _objOptions.KarmaQuality);
						intNegativePoints += (objQuality.BP * _objOptions.KarmaQuality);
					}
				}
			}

			// Deduct the amount for free Qualities.
			if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
			{
				intPointsUsed -= _objImprovementManager.ValueOf(Improvement.ImprovementType.FreeNegativeQualities);
				intNegativePoints -= _objImprovementManager.ValueOf(Improvement.ImprovementType.FreeNegativeQualities);
			}
			else
			{
				intPointsUsed -= _objImprovementManager.ValueOf(Improvement.ImprovementType.FreeNegativeQualities) * _objOptions.KarmaQuality;
				intNegativePoints -= _objImprovementManager.ValueOf(Improvement.ImprovementType.FreeNegativeQualities) * _objOptions.KarmaQuality;
			}
			objPoints.NegativeQualities = intPointsUsed;

			// If the character is only allowed to gain 35 BP (70 Karma) from Negative Qualities but allowed to take as many as they'd like, limit their refunded points.
			if (_objOptions.ExceedNegativeQualitiesLimit)
			{
				int intLimit = _objCharacter.BuildMethod == CharacterBuildMethod.BP ? 35 : 70;
				objPoints.NotRefunded = Math.Max(0, -intNegativePoints - intLimit);
			}

			// Update Primary Attributes and Special Attributes values.
			objPoints.Attributes = AttributeBP(PrimaryAttributes, objPoints.AttributeCosts);
			objPoints.FreestyleMinimum = objPoints.Attributes * 2;
			if (_objCharacter.BuildMethod == CharacterBuildMethod.Karma)
				objPoints.FreestyleMinimum -= (_objCharacter.MetatypeBP * 2);
			objPoints.SpecialAttributes = AttributeBP(SpecialAttributes, objPoints.AttributeCosts);

			// Calculate the BP used by Skill Groups.
			intPointsUsed = 0;
			foreach (SkillGroup objGroup in _objCharacter.SkillGroups)
			{
				if (objGroup.Rating > 0)
				{
					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					{
						// Each Group Rating costs 10 BP.
						intPointsUsed += objGroup.Rating * _objOptions.BPSkillGroup;
					}
					else
					{
						// The first point in a Skill Group costs KaramNewSkillGroup.
						// Each additional beyond 1 costs i x KarmaImproveSkillGroup.
						intPointsUsed += _objOptions.KarmaNewSkillGroup;
						for (int i = 2; i <= objGroup.Rating; i++)
						{
							intPointsUsed += i * _objOptions.KarmaImproveSkillGroup;
						}
					}
				}

				// If the Skill Group has been broken, get the Rating value for the lowest Skill in the Group.
				if (objGroup.Broken && _objOptions.BreakSkillGroupsInCreateMode)
				{
					int intMin = 999;
					foreach (Skill objSkill in _objCharacter.Skills)
					{
						if (objSkill.SkillGroup == objGroup.Name)
						{
							if (objSkill.Rating < intMin)
								intMin = objSkill.Rating;
						}
					}

					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					{
						intPointsUsed += intMin * _objOptions.BPSkillGroup;
					}
					else
					{
						intPointsUsed += _objOptions.KarmaNewSkillGroup;
						for (int i = 2; i <= intMin; i++)
						{
							intPointsUsed += i * _objOptions.KarmaImproveSkillGroup;
						}
					}
				}
			}
			objPoints.SkillGroups = intPointsUsed;

			// Calculate the BP used by Active Skills.
			intPointsUsed = 0;
			foreach (Skill objActiveSkill in _objCharacter.Skills.Where(objItem => !objItem.KnowledgeSkill))
			{
				if (objActiveSkill.Rating > 0 && !objActiveSkill.IsGrouped)
				{
					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					{
						int intSkillRating = objActiveSkill.Rating;

						// Each Skill Rating costs 4 BP (only look at Skills that are not part of a Skill Group). (doubled if Uneducated and Technical Active, Uncouth and Social Active, or Inform and Physical Active)
						if ((_objCharacter.Uneducated && objActiveSkill.SkillCategory == "Technical Active") || (_objCharacter.Uncouth && objActiveSkill.SkillCategory == "Social Active") || (_objCharacter.Infirm && objActiveSkill.SkillCategory == "Physical Active"))
						{
							intPointsUsed += (objActiveSkill.Rating * _objOptions.BPActiveSkill) * 2;
							// BP cost is doubled when increasing a Skill's Rating above 6.
							if (objActiveSkill.Rating > 6)
							{
								intPointsUsed += (objActiveSkill.Rating - 6) * (_objOptions.BPActiveSkill * 2);
							}
						}
						else
						{
							intPointsUsed += objActiveSkill.Rating * _objOptions.BPActiveSkill;
							// BP cost is doubled when increasing a Skill's Rating above 6.
							if (objActiveSkill.Rating > 6)
							{
								intPointsUsed += (objActiveSkill.Rating - 6) * _objOptions.BPActiveSkill;
							}
						}

						// If the ability to break Skill Groups is enabled, refund the cost of the first X points of the Skill, where X is the minimum Rating for all Skill that used to a part of the Group.
						if (_objOptions.BreakSkillGroupsInCreateMode)
						{
							int intMin = 999;
							bool blnApplyModifier = false;

							// Find the matching Skill Group.
							foreach (SkillGroup objGroup in _objCharacter.SkillGroups)
							{
								if (objGroup.Broken && objGroup.Name == objActiveSkill.SkillGroup)
								{
									// Determine the lowest Rating amongst the Skills in the Groups.
									foreach (Skill objSkill in _objCharacter.Skills)
									{
										if (objSkill.SkillGroup == objGroup.Name)
										{
											if (objSkill.Rating < intMin)
											{
												intMin = objSkill.Rating;
												blnApplyModifier = true;
											}
										}
									}
									break;
								}
							}

							if (blnApplyModifier)
							{
								intPointsUsed -= intMin * _objOptions.BPActiveSkill;
							}
						}
					}
					else
					{
						// The first point in a Skill costs KarmaNewActiveSkill.
						// Each additional beyond 1 costs i x KarmaImproveActiveSkill.
						if ((_objCharacter.Uneducated && objActiveSkill.SkillCategory == "Technical Active") || (_objCharacter.Uncouth && objActiveSkill.SkillCategory == "Social Active") || (_objCharacter.Infirm && objActiveSkill.SkillCategory == "Physical Active"))
						{
							intPointsUsed += _objOptions.KarmaNewActiveSkill * 2;
						}
						else
						{
							intPointsUsed += _objOptions.KarmaNewActiveSkill;
						}
						for (int i = 2; i <= objActiveSkill.Rating; i++)
						{
							if ((_objCharacter.Uneducated && objActiveSkill.SkillCategory == "Technical Active") || (_objCharacter.Uncouth && objActiveSkill.SkillCategory == "Social Active") || (_objCharacter.Infirm && objActiveSkill.SkillCategory == "Physical Active"))
							{
								intPointsUsed += (i * _objOptions.KarmaImproveActiveSkill * 2);
								// Karma cost is doubled when increasing a Skill's Rating above 6.
								if (i > 6)
								{
									intPointsUsed += (i * _objOptions.KarmaImproveActiveSkill) * 2;
								}
							}
							else
							{
								intPointsUsed += i * _objOptions.KarmaImproveActiveSkill;
								// Karma cost is doubled when increasing a Skill's Rating above 6.
								if (i > 6)
								{
									intPointsUsed += i * _objOptions.KarmaImproveActiveSkill;
								}
							}
						}

						// If the ability to break Skill Groups is enabled, refund the cost of the first X points of the Skill, where X is the minimum Rating for all Skill that used to a part of the Group.
						if (_objOptions.BreakSkillGroupsInCreateMode)
						{
							int intMin = 999;
							bool blnApplyModifier = false;

							// Find the matching Skill Group.
							foreach (SkillGroup objGroup in _objCharacter.SkillGroups)
							{
								if (objGroup.Broken && objGroup.Name == objActiveSkill.SkillGroup)
								{
									// Determine the lowest Rating amongst the Skills in the Groups.
									foreach (Skill objSkill in _objCharacter.Skills)
									{
										if (objSkill.SkillGroup == objGroup.Name)
										{
											if (objSkill.Rating < intMin)
											{
												intMin = objSkill.Rating;
												blnApplyModifier = true;
											}
										}
									}
									break;
								}
							}

							if (blnApplyModifier)
							{
								// Refund the first X points of Karma cost for the Skill.
								if (intMin >= 1)
								{
									intPointsUsed -= _objOptions.KarmaNewActiveSkill;
								}
								if (intMin > 1)
								{
									for (int i = 2; i <= intMin; i++)
									{
										intPointsUsed -= i * _objOptions.KarmaImproveActiveSkill;
									}
								}
							}
						}
					}
				}

				// Specialization Cost (Exotic skills do not count since their "Spec" is actually what the Skill is being used for and cannot be Specialized).
				if (objActiveSkill.Specialization.Trim() != string.Empty && !objActiveSkill.ExoticSkill)
				{
					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					{
						// Each Specialization costs an additional 2 BP.
						intPointsUsed += _objOptions.BPActiveSkillSpecialization;
					}
					else
					{
						// Each Specialization costs KarmaSpecialization.
						intPointsUsed += _objOptions.KarmaSpecialization;
					}
				}
			}
			objPoints.ActiveSkills = intPointsUsed;

			// Calculate the BP used by Knowledge Skills.
			int intPointsInKnowledgeSkills = 0;
			intPointsUsed = 0;
			int intSpecCount = 0;
			List<Skill> lstKnowledgeSkills = _objCharacter.Skills.Where(objItem => objItem.KnowledgeSkill).ToList();
			foreach (Skill objKnowledgeSkill in lstKnowledgeSkills)
			{
				// Add the current Skill's SkillRating to the counter.
				intPointsInKnowledgeSkills += objKnowledgeSkill.Rating;
				
				// The cost is double if the character is Uneducated and is an Academic or Professional Skill.
				if (_objCharacter.Uneducated && (objKnowledgeSkill.SkillCategory == "Academic" || objKnowledgeSkill.SkillCategory == "Professional"))
					intPointsInKnowledgeSkills += objKnowledgeSkill.Rating;

				// The Linguistics Adept Power gives 1 free point in Languages.
				if (_objImprovementManager.ValueOf(Improvement.ImprovementType.AdeptLinguistics) > 0 && objKnowledgeSkill.SkillCategory == "Language" && objKnowledgeSkill.Rating > 0)
					intPointsInKnowledgeSkills--;
				
				if (objKnowledgeSkill.Specialization.Trim() != string.Empty)
				{
					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
						intPointsInKnowledgeSkills++;
					else
						intPointsInKnowledgeSkills += _objOptions.KarmaSpecialization;
					intSpecCount++;
				}
			}

			// Specializations do not count towards free Knowledge Skills in Karma Build mode.
			if (_objCharacter.BuildMethod == CharacterBuildMethod.Karma && _objOptions.FreeKarmaKnowledge)
				intPointsInKnowledgeSkills -= (intSpecCount * _objOptions.KarmaSpecialization);

			// If the number of points in Knowledge Skills exceeds the free amount, the remaining amount is deducted from BP.
			if (intPointsInKnowledgeSkills > _objCharacter.KnowledgeSkillPoints)
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// Each additional Knowledge Skill costs 2 BP.
					intPointsUsed += (intPointsInKnowledgeSkills - _objCharacter.KnowledgeSkillPoints) * _objOptions.BPKnowledgeSkill;
				}
				else
				{
					// Working with Karma is different. Go through all of the Knowledge Skills and calculate their costs individually.
					foreach (Skill objKnowledgeSkill in lstKnowledgeSkills)
					{
						// The first point in a Knowledge Skill costs KarmaNewKnowledgeSkill.
						// Each additional beyond 1 costs i x KarmaImproveKnowledgeSkill.
						if (objKnowledgeSkill.Rating > 0)
						{
							// Adepts with the Linguist Power get the first point of a Language for free.
							if (!(_objImprovementManager.ValueOf(Improvement.ImprovementType.AdeptLinguistics) > 0 && objKnowledgeSkill.SkillCategory == "Language" && objKnowledgeSkill.Rating > 0))
							{
								intPointsUsed += _objOptions.KarmaNewKnowledgeSkill;
							}
							for (int i = 2; i <= objKnowledgeSkill.Rating; i++)
							{
								intPointsUsed += i * _objOptions.KarmaImproveKnowledgeSkill;
							}
							if (objKnowledgeSkill.Specialization.Trim() != string.Empty)
							{
								intPointsUsed += _objOptions.KarmaSpecialization;
							}
						}
					}

					if (_objCharacter.BuildMethod == CharacterBuildMethod.Karma && _objOptions.FreeKarmaKnowledge)
					{
						// Working with Karma and free Knowledge Skills.
						int intKnowledgePointsUsed = intPointsInKnowledgeSkills;
						if (intKnowledgePointsUsed > _objCharacter.KnowledgeSkillPoints)
							intKnowledgePointsUsed = _objCharacter.KnowledgeSkillPoints;

						// Go back through the skills and start adjusting costs for free points.
						int intRating = 0;
						do
						{
							intRating++;
							foreach (Skill objKnowledgeSkill in lstKnowledgeSkills)
							{
								if (intRating <= objKnowledgeSkill.Rating)
								{
									intKnowledgePointsUsed--;
									if (intRating == 1)
									{
										intPointsUsed -= _objOptions.KarmaNewKnowledgeSkill;
									}
									else
									{
										intPointsUsed -= intRating * _objOptions.KarmaImproveKnowledgeSkill;
									}
									if (intKnowledgePointsUsed == 0)
										break;
								}
							}
						}while (intKnowledgePointsUsed > 0);
					}
				}
			}
			objPoints.FreeKnowledgeSkillPointsLeft = Math.Max(0, _objCharacter.KnowledgeSkillPoints - intPointsInKnowledgeSkills);
			objPoints.KnowledgeSkills = intPointsUsed;

			// Calculate the BP used by Resources/Nuyen.
			objPoints.Nuyen = (int)_objCharacter.NuyenBP;

			// Calculate the BP used by Spells.
			intPointsUsed = 0;
			if (_objCharacter.MagicianEnabled)
			{
				int intSpellCount = _objCharacter.Spells.Count;

				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// Each spell costs 3 BP.
					intPointsUsed += intSpellCount * _objOptions.BPSpell;
				}
				else
				{
					// Each spell costs KarmaSpell.
					intPointsUsed += intSpellCount * _objOptions.KarmaSpell;
				}
			}
			objPoints.Spells = intPointsUsed;

			// Calculate the BP used by Foci.
			intPointsUsed = 0;
			foreach (Focus objFocus in _objCharacter.Foci)
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// Each Focus costs a number of BP equal to their Force.
					intPointsUsed += objFocus.Rating * _objOptions.BPFocus;
				}
				else
				{
					// Each Focus costs an amount of Karma equal to their Force x speicific Karma cost.
					intPointsUsed += objFocus.Rating * _objOptions.KarmaFocus(objFocus.Name);
				}
			}

			// Calculate the BP used by Stacked Foci.
			foreach (StackedFocus objFocus in _objCharacter.StackedFoci)
			{
				if (objFocus.Bonded)
				{
					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					{
						intPointsUsed += objFocus.TotalForce * _objOptions.BPFocus;
					}
					else
					{
						intPointsUsed += objFocus.BindingCost;
					}
				}
			}

			objPoints.Foci = intPointsUsed;

			// Calculate the BP used by Spirits.
			intPointsUsed = 0;
			foreach (Spirit objSpirit in _objCharacter.Spirits
				.Where(objItem => objItem.EntityType == SpiritType.Spirit))
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// BP = the number of services owed.
					intPointsUsed += objSpirit.ServicesOwed * _objOptions.BPSpirit;
				}
				else
				{
					// Each Spirit costs KarmaSpirit x Services Owed.
					intPointsUsed += objSpirit.ServicesOwed * _objOptions.KarmaSpirit;
				}
			}
			objPoints.Spirits = intPointsUsed;

			// Calculate the BP used by Sprites.
			intPointsUsed = 0;
			foreach (Spirit objSprite in _objCharacter.Spirits
				.Where(objItem => objItem.EntityType == SpiritType.Sprite))
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// BP = the number of tasks owed.
					intPointsUsed += objSprite.ServicesOwed * _objOptions.BPSpirit;
				}
				else
				{
					// Each Sprite costs KarmaSpirit x Services Owed.
					intPointsUsed += objSprite.ServicesOwed * _objOptions.KarmaSpirit;
				}
			}
			objPoints.Sprites = intPointsUsed;

			// Calculate the BP used by Complex Forms.
			intPointsUsed = 0;
			foreach (TechProgram objProgram in _objCharacter.TechPrograms)
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					if (!_objOptions.AlternateComplexFormCost)
					{
						// BP = the program rating.
						intPointsUsed += objProgram.Rating * _objOptions.BPComplexForm;
					}
					else
					{
						// With the optional rule, BP = the same cost as Spells.
						intPointsUsed += _objOptions.BPSpell;
					}
				}
				else
				{
					if (!_objOptions.AlternateComplexFormCost)
					{
						// The first point in a Complex Form costs KarmaNewComplexForm. (Skillsofts only cost KarmaImproveComplexForm for the first point)
						// Each additional beyond 1 costs i x KarmaImproveComplexForm.
						if (objProgram.Category == "Skillsofts")
						{
							intPointsUsed += _objOptions.KarmaComplexFormSkillsoft * objProgram.Rating;
						}
						else
						{
							intPointsUsed += _objOptions.KarmaNewComplexForm;

							for (int i = 2; i <= objProgram.Rating; i++)
							{
								intPointsUsed += i * _objOptions.KarmaImproveComplexForm;
							}
						}
					}
					else
					{
						// With the optional rule, Complex Forms cost the same amount as Spells.
						intPointsUsed += _objOptions.KarmaSpell;
					}
				}

				// Include any Program Options attached to the Complex Form.
				foreach (TechProgramOption objOption in objProgram.Options)
				{
					if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
					{
						if (objOption.Rating == 0)
						{
							intPointsUsed += _objOptions.BPComplexFormOption;
						}
						else
						{
							intPointsUsed += objOption.Rating * _objOptions.BPComplexFormOption;
						}
					}
					else
					{
						if (objOption.Rating == 0)
						{
							// Skillsofts Options only cost KarmaImproveComplexForm Karma.
							if (objProgram.Category == "Skillsofts")
							{
								intPointsUsed += _objOptions.KarmaComplexFormSkillsoft;
							}
							else
							{
								intPointsUsed += _objOptions.KarmaComplexFormOption;
							}
						}
						else
						{
							if (objProgram.Category == "Skillsofts")
							{
								intPointsUsed += (_objOptions.KarmaComplexFormSkillsoft * objOption.Rating);
							}
							else
							{
								intPointsUsed += (_objOptions.KarmaComplexFormOption * objOption.Rating);
							}
						}
					}
				}
			}
			objPoints.ComplexForms = intPointsUsed;

			// Calculate the BP used by Martial Art Maneuvers.
			if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
			{
				// BP = Maneuvers * 2.
				intPointsUsed = _objCharacter.MartialArtManeuvers.Count * _objOptions.BPMartialArtManeuver;
			}
			else
			{
				// Each Maneuver costs KarmaManeuver.
				intPointsUsed = _objCharacter.MartialArtManeuvers.Count * _objOptions.KarmaManeuver;
			}
			objPoints.Maneuvers = intPointsUsed;

			// Calculate the BP used by Initiation.
			intPointsUsed = 0;
			int intInitiationPoints = 0;
			foreach (InitiationGrade objGrade in _objCharacter.InitiationGrades)
				intInitiationPoints += objGrade.KarmaCost;

			// Add the Karma cost of extra Metamagic/Echoes to the Initiation cost.
			foreach (Metamagic objMetamagic in _objCharacter.Metamagics)
			{
				if (objMetamagic.PaidWithKarma)
					intInitiationPoints += _objOptions.KarmaMetamagic;
			}

			// Check to see if the character is a member of a Group.
			if (_objCharacter.GroupMember && _objCharacter.MAGEnabled)
				intInitiationPoints += _objOptions.KarmaJoinGroup;

			intPointsUsed += intInitiationPoints;
			objPoints.Initiation = intPointsUsed;

			return objPoints;
		}
	}
}
