using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// Character Attribute.
	/// </summary>
	public class Attribute
	{
		private int _intMetatypeMin = 1;
		private int _intMetatypeMax = 6;
		private int _intMetatypeAugMax = 9;
		private int _intValue = 1;
		private int _intAugModifier = 0;
		private string _strAbbrev = "";

		public Character _objCharacter;

		#region Constructor, Save, Load, and Print Methods
		/// <summary>
		/// Character Attribute.
		/// </summary>
		/// <param name="strAbbrev">Attribute abbreviation.</param>
		public Attribute(string strAbbrev)
		{
			_strAbbrev = strAbbrev;
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("attribute");
			objWriter.WriteElementString("name", _strAbbrev);
			objWriter.WriteElementString("metatypemin", _intMetatypeMin.ToString());
			objWriter.WriteElementString("metatypemax", _intMetatypeMax.ToString());
			objWriter.WriteElementString("metatypeaugmax", _intMetatypeAugMax.ToString());
			objWriter.WriteElementString("value", _intValue.ToString());
			objWriter.WriteElementString("augmodifier", _intAugModifier.ToString());
			// External reader friendly stuff.
			objWriter.WriteElementString("totalvalue", TotalValue.ToString());
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Attribute from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_strAbbrev = objNode["name"].InnerText;
			_intMetatypeMin = Convert.ToInt32(objNode["metatypemin"].InnerText);
			_intMetatypeMax = Convert.ToInt32(objNode["metatypemax"].InnerText);
			_intMetatypeAugMax = Convert.ToInt32(objNode["metatypeaugmax"].InnerText);
			_intValue = Convert.ToInt32(objNode["value"].InnerText);
			_intAugModifier = Convert.ToInt32(objNode["augmodifier"].InnerText);
		}

		/// <summary>
		/// Print the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Print(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("attribute");
			objWriter.WriteElementString("name", _strAbbrev);
			objWriter.WriteElementString("base", _intValue.ToString());
			objWriter.WriteElementString("total", TotalValue.ToString());
			objWriter.WriteElementString("min", TotalMinimum.ToString());
			objWriter.WriteElementString("max", TotalMaximum.ToString());
			objWriter.WriteElementString("aug", TotalAugmentedMaximum.ToString());
			objWriter.WriteElementString("bp", CalculatedBP().ToString());
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// Minimum value for the Attribute as set by the character's Metatype.
		/// </summary>
		public int MetatypeMinimum
		{
			get
			{
				return _intMetatypeMin;
			}
			set
			{
				_intMetatypeMin = value;
				// If changing the Minimum would cause the current value to be outside of its bounds, bring it back within acceptable limits.
				if (_intValue < value)
					_intValue = value;
			}
		}

		/// <summary>
		/// Maximum value for the Attribute as set by the character's Metatype.
		/// </summary>
		public int MetatypeMaximum
		{
			get
			{
				return _intMetatypeMax;
			}
			set
			{
				_intMetatypeMax = value;
				// If changing the Maximum would cause the current value to be outside of its bounds, bring it back within acceptable limits.
				if (_intValue > value)
					_intValue = value;
			}
		}

		/// <summary>
		/// Maximum augmented value for the Attribute as set by the character's Metatype.
		/// </summary>
		public int MetatypeAugmentedMaximum
		{
			get
			{
				return _intMetatypeAugMax;
			}
			set
			{
				_intMetatypeAugMax = value;
			}
		}

		/// <summary>
		/// Current value of the Attribute.
		/// </summary>
		public int Value
		{
			get
			{
				return _intValue;
			}
			set
			{
				_intValue = value;
			}
		}

		/// <summary>
		/// Augmentation modifier value for the Attribute.
		/// </summary>
		/// <remarks>This value should not be saved with the character information. It should instead be re-calculated every time the character is loaded and augmentations are added/removed.</remarks>
		public int AugmentModifier
		{
			get
			{
				return _intAugModifier;
			}
			set
			{
				_intAugModifier = value;
			}
		}

		/// <summary>
		/// The Attribute's total value including augmentations.
		/// </summary>
		/// <remarks>This value should not be saved with the character information. It should instead be re-calculated every time the character is loaded and augmentations are added/removed.</remarks>
		public int Augmented
		{
			get
			{
				return _intValue + _intAugModifier;
			}
		}

		/// <summary>
		/// The total amount of the modifiers that affect the Attribute's value.
		/// </summary>
		public int AttributeModifiers
		{
			get
			{
				return ModifierPass().Value + AttributeValueModifiers + CustomModifierPass().Value;
			}
		}

		/// <summary>
		/// The total amount of the modifiers that raise the actual value of the Attribute and increase its Karma cost.
		/// </summary>
		public int AttributeValueModifiers
		{
			get
			{
				return BasePass().Value;
			}
		}

		private StackingRule.Result BasePass()
		{
			return AttributePass(_strAbbrev + "Base", null, false).Apply(StackingRule.Mode.PrecedenceOrGroups, _objCharacter.Options);
		}

		private StackingRule.Result ModifierPass()
		{
			return AttributePass(_strAbbrev, false, true).Apply(StackingRule.Mode.PrecedenceOrGroups, _objCharacter.Options);
		}

		private StackingRule.Result CustomModifierPass()
		{
			return AttributePass(_strAbbrev, true, false).Apply(StackingRule.Mode.Groups, _objCharacter.Options);
		}

		// blnCustom null: AttributeValueModifiers has no custom pass of its own.
		private StackingRule AttributePass(string strImprovedName, bool? blnCustom, bool blnKeepArmor)
		{
			StackingRule objRule = new StackingRule();
			foreach (Improvement objImprovement in _objCharacter.Improvements)
			{
				if (!objImprovement.Enabled || (blnCustom.HasValue && objImprovement.Custom != blnCustom.Value))
					continue;
				if (objImprovement.ImproveType != Improvement.ImprovementType.Attribute || objImprovement.ImprovedName != strImprovedName)
					continue;
				int intValue = objImprovement.Augmented * objImprovement.Rating;
				if (blnKeepArmor && objImprovement.UniqueName == "" && objImprovement.ImproveSource == Improvement.ImprovementSource.ArmorEncumbrance)
					objRule.Keep(objImprovement, intValue);
				else
					objRule.Add(objImprovement, intValue, objImprovement.UniqueName);
			}
			return objRule;
		}

		/// <summary>
		/// Whether or not the Attribute has any modifiers from Improvements.
		/// </summary>
		public bool HasModifiers
		{
			get
			{
				foreach (Improvement objImprovement in _objCharacter.Improvements)
				{
					if (objImprovement.ImproveType == Improvement.ImprovementType.Attribute && (objImprovement.ImprovedName == _strAbbrev || objImprovement.ImprovedName == _strAbbrev + "Base") && objImprovement.Enabled && objImprovement.Augmented != 0)
						return true;
				}

				// If this is AGI, BOD, or STR, factor in any Cyberlimbs.
				if (_strAbbrev == "AGI" || _strAbbrev == "BOD" || _strAbbrev == "STR")
				{
					foreach (Cyberware objCyberware in _objCharacter.Cyberware)
					{
						if (objCyberware.Category == "Cyberlimb" && objCyberware.LimbSlot != "")
							return true;
					}
				}
				return false;
			}
		}

		/// <summary>
		/// The total amount of the modifiers that affect the Attribute's Minimum value.
		/// </summary>
		public int MinimumModifiers
		{
			get
			{
				int intModifier = 0;
				foreach (Improvement objImprovement in _objCharacter.Improvements)
				{
					if (objImprovement.ImproveType == Improvement.ImprovementType.Attribute && objImprovement.ImprovedName == _strAbbrev && objImprovement.Enabled)
					{
						intModifier += objImprovement.Minimum * objImprovement.Rating;
					}
				}
				return intModifier;
			}
		}

		/// <summary>
		/// The total amount of the modifiers that affect the Attribute's Maximum value.
		/// </summary>
		public int MaximumModifiers
		{
			get
			{
				int intModifier = 0;
				foreach (Improvement objImprovement in _objCharacter.Improvements)
				{
					if (objImprovement.ImproveType == Improvement.ImprovementType.Attribute && objImprovement.ImprovedName == _strAbbrev && objImprovement.Enabled)
					{
						intModifier += objImprovement.Maximum * objImprovement.Rating;
					}
				}
				return intModifier;
			}
		}

		/// <summary>
		/// The total amount of the modifiers that affect the Attribute's Augmented Maximum value.
		/// </summary>
		public int AugmentedMaximumModifiers
		{
			get
			{
				int intModifier = 0;
				foreach (Improvement objImprovement in _objCharacter.Improvements)
				{
					if (objImprovement.ImproveType == Improvement.ImprovementType.Attribute && objImprovement.ImprovedName == _strAbbrev && objImprovement.Enabled)
					{
						intModifier += objImprovement.AugmentedMaximum * objImprovement.Rating;
					}
				}
				return intModifier;
			}
		}

		/// <summary>
		/// The Attribute's total value (Value + Modifiers).
		/// </summary>
		public int TotalValue
		{
			get
			{
				int intMeat = _intValue + AttributeModifiers;
				int intReturn = intMeat;

				// If this is AGI, BOD, or STR, factor in any Cyberlimbs.
				if (_strAbbrev == "AGI" || _strAbbrev == "BOD" || _strAbbrev == "STR")
				{
					int intLimbTotal = 0;
					int intLimbCount = 0;
					foreach (Cyberware objCyberware in _objCharacter.Cyberware)
					{
						if (objCyberware.Category == "Cyberlimb" && objCyberware.LimbSlot != "" && objCyberware.LimbSlot != _objCharacter.Options.ExcludeLimbSlot)
						{
							intLimbCount++;
							switch (_strAbbrev)
							{
								case "BOD":
									intLimbTotal += objCyberware.TotalBody;
									break;
								case "STR":
									intLimbTotal += objCyberware.TotalStrength;
									break;
								default:
									intLimbTotal += objCyberware.TotalAgility;
									break;
							}
						}
					}

					if (intLimbCount > 0)
					{
						intReturn = 0;
						if (intLimbCount < _objCharacter.Options.LimbCount)
						{
							// Not all of the limbs have been replaced, so we need to place the Attribute in the other "limbs" to get the average value.
							for (int i = intLimbCount + 1; i <= _objCharacter.Options.LimbCount; i++)
								intLimbTotal += intMeat;
							intLimbCount = _objCharacter.Options.LimbCount;
						}
						int intTotal = Convert.ToInt32(Math.Floor(Convert.ToDecimal((intLimbTotal), GlobalOptions.Instance.CultureInfo) / Convert.ToDecimal(intLimbCount, GlobalOptions.Instance.CultureInfo)));
						intReturn += intTotal;
					}
				}

				// Do not let the Attribute go above the Metatype's Augmented Maximum.
				if (intReturn > TotalAugmentedMaximum)
					intReturn = TotalAugmentedMaximum;

				// An Attribute cannot go below 1 unless it is EDG, MAG, or RES, the character is a Critter, or the Metatype Maximum is 0.
				if (_objCharacter.CritterEnabled || _strAbbrev == "EDG" || _intMetatypeMax == 0 || (_objCharacter.EssencePenalty != 0 && (_strAbbrev == "MAG" || _strAbbrev == "RES")))
				{
					if (intReturn < 0)
						intReturn = 0;
				}
				else
				{
					if (intReturn < 1)
						intReturn = 1;
				}

				// If we're looking at MAG and the character is a Cyberzombie, MAG is always 1, regardless of ESS penalties and bonuses.
				if (_objCharacter.MetatypeCategory == "Cyberzombie" && _strAbbrev == "MAG")
					intReturn = 1;

				return intReturn;
			}
		}

		/// <summary>
		/// The Attribute's combined Minimum value (Metatype Minimum + Modifiers).
		/// </summary>
		public int TotalMinimum
		{
			get
			{
				int intReturn = _intMetatypeMin + MinimumModifiers;
				if (_objCharacter.IsCritter || _intMetatypeMax == 0)
				{
					if (intReturn < 0)
						intReturn = 0;
				}
				else
				{
					if (intReturn < 1)
						intReturn = 1;
				}

				if (_objCharacter.EssencePenalty != 0 && (_strAbbrev == "MAG" || _strAbbrev == "RES"))
				{
					if (_objCharacter.Options.ESSLossReducesMaximumOnly || _objCharacter.OverrideSpecialAttributeEssenceLoss)
					{
						// If the House Rule for Essence Loss Only Affects Maximum MAG/RES is turned on, the minimum should always be 1 unless the total ESS penalty is greater than or equal to
						// the Attribute's total maximum, in which case the minimum becomes 0.
						if (_objCharacter.EssencePenalty >= _objCharacter.MAG.TotalMaximum)
							intReturn = 0;
						else
							intReturn = 1;
					}
					else
						intReturn = 0;
				}

				// If we're looking at MAG and the character is a Cyberzombie, MAG is always 1, regardless of ESS penalties and bonuses.
				if (_objCharacter.MetatypeCategory == "Cyberzombie" && _strAbbrev == "MAG")
					intReturn = 1;

				return intReturn;
			}
		}

		/// <summary>
		/// The Attribute's combined Maximum value (Metatype Maximum + Modifiers).
		/// </summary>
		public int TotalMaximum
		{
			get
			{
				int intReturn = _intMetatypeMax + MaximumModifiers;

				if (intReturn < 0)
					intReturn = 0;

				// If we're looking at MAG and the character is a Cyberzombie, MAG is always 1, regardless of ESS penalties and bonuses.
				if (_objCharacter.MetatypeCategory == "Cyberzombie" && _strAbbrev == "MAG")
					intReturn = 1;

				return intReturn;
			}
		}

		/// <summary>
		/// The Attribute's combined Augmented Maximum value (Metatype Augmented Maximum + Modifiers).
		/// </summary>
		public int TotalAugmentedMaximum
		{
			get
			{
				int intReturn = 0;
				if (_strAbbrev == "EDG" || _strAbbrev == "MAG" || _strAbbrev == "RES")
					intReturn = TotalMaximum + AugmentedMaximumModifiers;
				else
					intReturn = TotalMaximum + Convert.ToInt32(Math.Floor((Convert.ToDecimal(TotalMaximum, GlobalOptions.Instance.CultureInfo) / 2))) + AugmentedMaximumModifiers;

				if (intReturn < 0)
					intReturn = 0;

				// If we're looking at MAG and the character is a Cyberzombie, MAG is always 1, regardless of ESS penalties and bonuses.
				if (_objCharacter.MetatypeCategory == "Cyberzombie" && _strAbbrev == "MAG")
					intReturn = 1;

				return intReturn;
			}
		}

		/// <summary>
		/// Attribute abbreviation.
		/// </summary>
		public string Abbrev
		{
			get
			{
				return _strAbbrev;
			}
		}
		#endregion

		#region Methods
		/// <summary>
		/// The value, or the nearest one between the total minimum and maximum.
		/// </summary>
		public int WithinBounds(int intValue)
		{
			return Math.Min(Math.Max(intValue, TotalMinimum), TotalMaximum);
		}

		/// <summary>
		/// Set the minimum, maximum, and augmented values for the Attribute based on string values from the Metatype XML file.
		/// </summary>
		/// <param name="strMin">Metatype's minimum value for the Attribute.</param>
		/// <param name="strMax">Metatype's maximum value for the Attribute.</param>
		/// <param name="strAug">Metatype's maximum augmented value for the Attribute.</param>
		public void AssignLimits(string strMin, string strMax, string strAug)
		{
			MetatypeMinimum = Convert.ToInt32(strMin);
			MetatypeMaximum = Convert.ToInt32(strMax);
			MetatypeAugmentedMaximum = Convert.ToInt32(strAug);
		}

		/// <summary>
		/// ToolTip that shows how the Attribute is calculating its Modified Rating.
		/// </summary>
		public string ToolTip()
		{
			string strReturn = "";
			strReturn += _strAbbrev + " (" + _intValue.ToString() + ")";
			string strModifier = "";
			List<StackingRule.Entry> lstEntries = new List<StackingRule.Entry>(ModifierPass().Listed);
			lstEntries.AddRange(BasePass().Listed);
			lstEntries.AddRange(CustomModifierPass().Listed);
			foreach (StackingRule.Entry objEntry in lstEntries)
				strModifier += " + " + _objCharacter.GetObjectName(objEntry.Improvement) + " (" + objEntry.Value.ToString() + ")";

			// If this is AGI, BOD, or STR, factor in any Cyberlimbs.
			string strCyberlimb = "";
			if (_strAbbrev == "AGI" || _strAbbrev == "BOD" || _strAbbrev == "STR")
			{
				foreach (Cyberware objCyberware in _objCharacter.Cyberware)
				{
					if (objCyberware.Category == "Cyberlimb" && objCyberware.LimbSlot != "")
					{
						LanguageManager.Instance.Load(GlobalOptions.Instance.Language, null);
						strCyberlimb = LanguageManager.Instance.GetString("String_CyberlimbAttributeModifier");
					}
				}
				if (strCyberlimb != "")
					strModifier += " " + strCyberlimb;
			}

			return strReturn + strModifier;
		}

		/// <summary>
		/// Amount of BP/Karma spent on this Attribute.
		/// </summary>
		internal int CalculatedBP()
		{
			int intBP = 0;

			if (_strAbbrev != "EDG" && _strAbbrev != "MAG" && _strAbbrev != "RES")
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// Each Attribute point costs 10 BP (the first point is free).
					intBP = (_objCharacter.GetAttribute(_strAbbrev).Value - _objCharacter.GetAttribute(_strAbbrev).TotalMinimum) * _objCharacter.Options.BPAttribute;
					// Having an Attribute at its racial maximum costs 25 BP instead of 10 (+15 BP total).
					// Attributes with a maximum of 0 are inactive and should not impact the BP.
					if (_objCharacter.GetAttribute(_strAbbrev).Value == _objCharacter.GetAttribute(_strAbbrev).TotalMaximum && _objCharacter.GetAttribute(_strAbbrev).TotalMaximum > 0)
					{
						bool blnAddPoints = true;
						// This is skipped if the Metatype's minimum and maximum are the same.
						if (_objCharacter.GetAttribute(_strAbbrev).TotalMinimum == _objCharacter.GetAttribute(_strAbbrev).TotalMaximum)
							blnAddPoints = false;

						if (blnAddPoints)
							intBP += _objCharacter.Options.BPAttributeMax;
					}
				}
				else
				{
					if (_objCharacter.Options.AlternateMetatypeAttributeKarma)
					{
						// Weird house rule method that treats the Metatype's minimum as being 1 for the purpose of calculating Karma costs.
						for (int i = 1; i <= _objCharacter.GetAttribute(_strAbbrev).Value - _objCharacter.GetAttribute(_strAbbrev).TotalMinimum; i++)
							intBP += (i + 1) * _objCharacter.Options.KarmaAttribute;
					}
					else
					{
						// Karma calculation starts from the minimum score + 1 and steps through each up to the current score. At each step, the current number is multplied by the Karma Cost to
						// give us the cost of at each step.
						for (int i = _objCharacter.GetAttribute(_strAbbrev).TotalMinimum + 1; i <= _objCharacter.GetAttribute(_strAbbrev).Value; i++)
							intBP += i * _objCharacter.Options.KarmaAttribute;
					}
				}
			}
			else
			{
				// Find the character's Essence Loss. This applies unless the house rule to have ESS Loss only affect the Maximum of the Attribute is turned on.
				int intEssenceLoss = 0;
				if (!_objCharacter.Options.ESSLossReducesMaximumOnly && !_objCharacter.OverrideSpecialAttributeEssenceLoss)
					intEssenceLoss = _objCharacter.EssencePenalty;

				// Don't apply the ESS loss penalty to EDG.
				int intUseEssenceLoss = intEssenceLoss;
				if (_strAbbrev == "EDG")
					intUseEssenceLoss = 0;

				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// If the Essence Loss in use is not 0, reduce it by 1 to correct the BP cost since the first point of Special Attributes is always free.
					if (intUseEssenceLoss != 0)
						intUseEssenceLoss -= 1;

					if ((_objCharacter.GetAttribute(_strAbbrev).TotalMinimum == 0 && _objCharacter.GetAttribute(_strAbbrev).TotalMaximum == 0) || _objCharacter.GetAttribute(_strAbbrev).Value == 0)
					{
						intBP += 0;
					}
					else
					{
						// Each Attribute point costs 10 BP (the first point is free).
						intBP += (_objCharacter.GetAttribute(_strAbbrev).Value + intUseEssenceLoss - _objCharacter.GetAttribute(_strAbbrev).TotalMinimum) * _objCharacter.Options.BPAttribute;
						// Having an Attribute at its racial maximum costs 25 BP instead of 10 (+15 BP total).
						// Attributes with a maximum of 0 are inactive and should not impact the BP.
						if (_objCharacter.GetAttribute(_strAbbrev).Value == _objCharacter.GetAttribute(_strAbbrev).TotalMaximum && _objCharacter.GetAttribute(_strAbbrev).TotalMaximum > 0)
						{
							bool blnAddPoints = true;
							// This is skipped if the Metatype's minimum and maximum are the same.
							if (_objCharacter.GetAttribute(_strAbbrev).TotalMinimum == _objCharacter.GetAttribute(_strAbbrev).TotalMaximum)
								blnAddPoints = false;

							if (blnAddPoints)
							{
								intBP += _objCharacter.Options.BPAttributeMax;
							}
						}
					}
				}
				else
				{
					// If the character has an ESS penalty, the minimum needs to be bumped up by 1 so that the cost calculation is correct.
					int intMinModifier = 0;
					if (intUseEssenceLoss > 0)
						intMinModifier = 1;

					if (_objCharacter.GetAttribute(_strAbbrev).TotalMinimum == 0 && _objCharacter.GetAttribute(_strAbbrev).TotalMaximum == 0)
					{
						intBP += 0;
					}
					else
					{
						// Karma calculation starts from the minimum score + 1 and steps through each up to the current score. At each step, the current number is multplied by the Karma Cost to
						// give us the cost of at each step.
						for (int i = _objCharacter.GetAttribute(_strAbbrev).TotalMinimum + 1 + intMinModifier; i <= _objCharacter.GetAttribute(_strAbbrev).Value + intUseEssenceLoss; i++)
							intBP += i * _objCharacter.Options.KarmaAttribute;
					}
				}
			}

			return intBP;
		}
		#endregion
	}
}