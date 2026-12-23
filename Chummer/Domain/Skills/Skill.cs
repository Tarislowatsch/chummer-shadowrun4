using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// Object that represents a single Skill.
	/// </summary>
	public class Skill
	{
		private string _strSkillGroup = "";
		private string _strSkillCategory = "";
		private bool _blnIsGrouped = false;
		private bool _blnDefault = false;
		private string _strName = "";
		private string _strAltName = "";
		private int _intRating = 0;
		private int _intRatingMaximum = 6;
		private bool _blnKnowledgeSkill = false;
		private bool _blnExoticSkill = false;
		private string _strSkillSpec = "";
		private bool _blnAllowDelete = false;
		private string _strAttribute = "";
		private string _strSource = "";
		private string _strPage = "";
		private string _strAltPage = "";

		private readonly Character _objCharacter;

		#region Constructor, Create, Save, Load, and Print Methods
		public Skill(Character objCharacter)
		{
			_objCharacter = objCharacter;
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("skill");
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("skillgroup", _strSkillGroup);
			objWriter.WriteElementString("skillcategory", _strSkillCategory);
			objWriter.WriteElementString("grouped", _blnIsGrouped.ToString());
			objWriter.WriteElementString("default", _blnDefault.ToString());
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteElementString("ratingmax", _intRatingMaximum.ToString());
			objWriter.WriteElementString("knowledge", _blnKnowledgeSkill.ToString());
			objWriter.WriteElementString("exotic", _blnExoticSkill.ToString());
			objWriter.WriteElementString("spec", _strSkillSpec);
			objWriter.WriteElementString("allowdelete", _blnAllowDelete.ToString());
			objWriter.WriteElementString("attribute", _strAttribute);
			objWriter.WriteElementString("source", _strSource);
			objWriter.WriteElementString("page", _strPage);
			// External reader friendly stuff.
			objWriter.WriteElementString("totalvalue", TotalRating.ToString());
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Attribute from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_strName = objNode["name"].InnerText;
			_strSkillGroup = objNode["skillgroup"].InnerText;
			_strSkillCategory = objNode["skillcategory"].InnerText;
			_blnIsGrouped = Convert.ToBoolean(objNode["grouped"].InnerText);
			_blnDefault = Convert.ToBoolean(objNode["default"].InnerText);
			_intRating = Convert.ToInt32(objNode["rating"].InnerText);
			_intRatingMaximum = Convert.ToInt32(objNode["ratingmax"].InnerText);
			_blnKnowledgeSkill = Convert.ToBoolean(objNode["knowledge"].InnerText);
			try
			{
				_blnExoticSkill = Convert.ToBoolean(objNode["exotic"].InnerText);
			}
			catch
			{
			}
			if (objNode["spec"].InnerText.Contains("Hold-Outs"))
				objNode["spec"].InnerText = "Holdouts";
			_strSkillSpec = objNode["spec"].InnerText;
			_blnAllowDelete = Convert.ToBoolean(objNode["allowdelete"].InnerText);
			_strAttribute = objNode["attribute"].InnerText;
			try
			{
				_strSource = objNode["source"].InnerText;
				_strPage = objNode["page"].InnerText;
			}
			catch
			{
			}
		}

		/// <summary>
		/// An extra print entry for a special use of the Skill, such as Leadership, Command.
		/// </summary>
		/// <param name="strUse">English name of the use.</param>
		/// <param name="strTranslatedUse">Name of the use in the program's language.</param>
		/// <param name="strAttribute">Attribute the use is linked to.</param>
		public Skill Variant(string strUse, string strTranslatedUse, string strAttribute)
		{
			Skill objVariant = new Skill(_objCharacter);
			objVariant._strName = _strName + ", " + strUse;
			objVariant._strAltName = DisplayName + ", " + strTranslatedUse;
			objVariant.SkillGroup = SkillGroup;
			objVariant.SkillCategory = SkillCategory;
			objVariant.IsGrouped = IsGrouped;
			objVariant.Default = Default;
			objVariant.Rating = Rating;
			objVariant.RatingMaximum = RatingMaximum;
			objVariant.KnowledgeSkill = KnowledgeSkill;
			objVariant.ExoticSkill = ExoticSkill;
			objVariant.Specialization = Specialization;
			objVariant.Attribute = strAttribute;
			objVariant.Source = Source;
			objVariant._strPage = _strPage;
			objVariant._strAltPage = Page;
			return objVariant;
		}

		/// <summary>
		/// Print the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Print(XmlTextWriter objWriter)
		{
			// Get the translated Attribute name.
			string strAttribute = Attribute;
			strAttribute = LanguageManager.Instance.GetString("String_Attribute" + strAttribute + "Short");

			// Get the translated Skill Group name.
			string strSkillGroup = _strSkillGroup;
			foreach (SkillGroup objGroup in _objCharacter.SkillGroups)
			{
				if (objGroup.Name == _strSkillGroup)
					strSkillGroup = objGroup.DisplayName;
			}

			// Get the translated Skill Category name.
			string strSkillCategory = _strSkillCategory;
			XmlDocument objSkillDoc = XmlManager.Instance.Load("skills.xml");
			XmlNode objSkill = objSkillDoc.SelectSingleNode("/chummer/skills/skill[name = \"" + _strName + "\"]");
			if (objSkill != null)
			{
				XmlNode objCategory = objSkillDoc.SelectSingleNode("/chummer/categories/category[. = \"" + objSkill["category"].InnerText + "\"]");
				if (objCategory.Attributes["translate"] != null)
					strSkillCategory = objCategory.Attributes["translate"].InnerText;
				else
					strSkillCategory = objSkill["category"].InnerText;
			}
			else
				strSkillCategory = DisplayCategory;

			objWriter.WriteStartElement("skill");
			objWriter.WriteTranslated("name", DisplayName, _strName);
			objWriter.WriteElementString("skillgroup", strSkillGroup);
			objWriter.WriteElementString("skillgroup_english", _strSkillGroup);
			objWriter.WriteElementString("skillcategory", strSkillCategory);
			objWriter.WriteElementString("skillcategory_english", _strSkillCategory);
			objWriter.WriteElementString("grouped", _blnIsGrouped.ToString());
			objWriter.WriteElementString("default", Default.ToString());
			objWriter.WriteElementString("rating", CalculatedRating.ToString());
			objWriter.WriteElementString("ratingmax", RatingMaximum.ToString());
			objWriter.WriteElementString("total", TotalRating.ToString());
			objWriter.WriteElementString("knowledge", _blnKnowledgeSkill.ToString());
			objWriter.WriteElementString("exotic", _blnExoticSkill.ToString());
			objWriter.WriteElementString("spec", _strSkillSpec);
			objWriter.WriteTranslated("attribute", strAttribute, Attribute);
			objWriter.WriteTranslated("source", _objCharacter.Options.LanguageBookShort(_strSource), _strSource);
			objWriter.WriteTranslated("page", Page, _strPage);
			if (Attribute == "MAG" && _objCharacter.AdeptEnabled && _objCharacter.MagicianEnabled)
				objWriter.WriteElementString("attributemod", _objCharacter.MAGMagician.ToString());
			else
				objWriter.WriteElementString("attributemod", _objCharacter.GetAttribute(Attribute).TotalValue.ToString());
			objWriter.WriteElementString("ratingmod", RatingModifiers.ToString());
			objWriter.WriteElementString("poolmod", DicePoolModifiers.ToString());
			objWriter.WriteElementString("islanguage", (_strSkillCategory == "Language").ToString());
			objWriter.WriteElementString("bp", CalculatedBP().ToString());
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// The Character object being used by the Skill.
		/// </summary>
		public Character CharacterObject
		{
			get
			{
				return _objCharacter;
			}
		}

		/// <summary>
		/// Skill's name.
		/// </summary>
		public string Name
		{
			get
			{
				return _strName;
			}
			set
			{
				_strName = value;
			}
		}

		/// <summary>
		/// The name of the object as it should be displayed in lists. Name (Extra).
		/// </summary>
		public string DisplayName
		{
			get
			{
				if (_strAltName != "")
					return _strAltName;

				string strReturn = _strName;
				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					string strXPath = "/chummer/skills/skill";
					if (_blnKnowledgeSkill)
						strXPath = "/chummer/knowledgeskills/skill";
					XmlDocument objXmlDocument = XmlManager.Instance.Load("skills.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode(strXPath + "[name = " + XPathLiteral.Of(_strName) + "]");
					if (objNode != null)
					{
						if (objNode["translate"] != null)
							strReturn = objNode["translate"].InnerText;
					}
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Skill's current rating.
		/// </summary>
		public int Rating
		{
			get
			{
				return _intRating;
			}
			set
			{
				_intRating = value;
			}
		}

		/// <summary>
		/// Is this Skill a Knowledge Skill?
		/// </summary>
		public bool KnowledgeSkill
		{
			get
			{
				return _blnKnowledgeSkill;
			}
			set
			{
				_blnKnowledgeSkill = value;
			}
		}

		/// <summary>
		/// Is this Skill an Exotic Skill?
		/// </summary>
		public bool ExoticSkill
		{
			get
			{
				return _blnExoticSkill;
			}
			set
			{
				_blnExoticSkill = value;
			}
		}

		/// <summary>
		/// Skill's Specialization (if any).
		/// </summary>
		public string Specialization
		{
			get
			{
				return _strSkillSpec;
			}
			set
			{
				_strSkillSpec = value;
			}
		}

		/// <summary>
		/// Name of the Skill Group the Skill belongs to.
		/// </summary>
		public string SkillGroup
		{
			get
			{
				return _strSkillGroup;
			}
			set
			{
				_strSkillGroup = value;
			}
		}

		/// <summary>
		/// Whether or not the Skill is currently rolled into its Skill Group.
		/// </summary>
		public bool IsGrouped
		{
			get
			{
				return _blnIsGrouped;
			}
			set
			{
				_blnIsGrouped = value;
			}
		}

		/// <summary>
		/// Name of the Skill Category the Skill belongs to.
		/// </summary>
		public string SkillCategory
		{
			get
			{
				return _strSkillCategory;
			}
			set
			{
				_strSkillCategory = value;

				// If this is a Knowledge Skill, determine the Attribute based on the selected Category.
				if (_blnKnowledgeSkill)
				{
					if (value == "Street" || value == "Interest" || value == "Language")
						_strAttribute = "INT";
					else
						_strAttribute = "LOG";
				}
			}
		}

		/// <summary>
		/// Translated name of the Skill Category the Skill belongs to.
		/// </summary>
		public string DisplayCategory
		{
			get
			{
				string strReturn = _strSkillCategory;
				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("skills.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/categories/category[. = \"" + _strSkillCategory + "\"]");
					if (objNode != null)
					{
						if (objNode.Attributes["translate"] != null)
							strReturn = objNode.Attributes["translate"].InnerText;
					}
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Attribute the Skill is linked to.
		/// </summary>
		public string Attribute
		{
			get
			{
				string strAttribute = _strAttribute;
				foreach (Improvement objImprovement in _objCharacter.Improvements)
				{
					if (objImprovement.ImproveType == Improvement.ImprovementType.SwapSkillAttribute && objImprovement.ImprovedName == _strAttribute && objImprovement.Enabled)
					{
						// Swap a Physical Attribute for a Mental Attribute for the Skill.
						switch (_strAttribute)
						{
							case "BOD":
								strAttribute = "WIL";
								break;
							case "AGI":
								strAttribute = "LOG";
								break;
							case "REA":
								strAttribute = "INT";
								break;
							case "STR":
								strAttribute = "CHA";
								break;
						}
					}
				}

				return strAttribute;
			}
			set
			{
				_strAttribute = value;
			}
		}

		/// <summary>
		/// Whether or not this Skill allows defaulting.
		/// </summary>
		public bool Default
		{
			get
			{
				if (RatingMaximum == 0)
					return false;
				else
					return _blnDefault;
			}
			set
			{
				_blnDefault = value;
			}
		}

		/// <summary>
		/// Whether or not the Skill can be deleted.
		/// </summary>
		public bool AllowDelete
		{
			get
			{
				return _blnAllowDelete;
			}
			set
			{
				_blnAllowDelete = value;
			}
		}

		/// <summary>
		/// Sourcebook.
		/// </summary>
		public string Source
		{
			get
			{
				return _strSource;
			}
			set
			{
				_strSource = value;
			}
		}

		/// <summary>
		/// Page Number.
		/// </summary>
		public string Page
		{
			get
			{
				if (_strAltPage != "")
					return _strAltPage;

				string strReturn = _strPage;
				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("skills.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/skills/skill[name = \"" + _strName + "\"]");
					if (objNode != null)
					{
						if (objNode["altpage"] != null)
							strReturn = objNode["altpage"].InnerText;
					}
				}

				return strReturn;
			}
			set
			{
				_strPage = value;
			}
		}
		#endregion

		#region Complex Properties
		/// <summary>
		/// Retrieve the highest Rating for the Skill (used only for printing either the Rating or Skillsoft Rating, whichever is lower).
		/// </summary>
		private int CalculatedRating
		{
			get
			{
				int intRating = _intRating;
				ImprovementManager objImprovementManager = new ImprovementManager(_objCharacter);
				if (objImprovementManager.ValueOf(Improvement.ImprovementType.Skillwire) > 0 || _objCharacter.SkillsoftAccess)
				{
					foreach (Gear objGear in _objCharacter.Gear)
					{
						// Look for any Skillsoft that would conflict with the Skill's Rating.
						if (objGear.Equipped && objGear.Category == "Skillsofts" && (objGear.Extra == _strName || objGear.Extra == _strName + ", " + LanguageManager.Instance.GetString("Label_SelectGear_Hacked")))
						{
							if (objGear.Rating > _intRating)
							{
								// Use the Skillsoft's Rating or Skilwire Rating, whichever is lower.
								// If this is a Knowsoft or Linguasoft, it is not limited to the Skillwire Rating.
								if (objGear.Name == "Activesoft")
									intRating = Math.Min(objGear.Rating, objImprovementManager.ValueOf(Improvement.ImprovementType.Skillwire));
								else
									intRating = objGear.Rating;
								break;
							}
						}

						foreach (Gear objChild in objGear.Children)
						{
							if (objChild.Equipped && objChild.Category == "Skillsofts" && (objChild.Extra == _strName || objChild.Extra == _strName + ", " + LanguageManager.Instance.GetString("Label_SelectGear_Hacked")))
							{
								if (objChild.Rating > _intRating)
								{
									// Use the Skillsoft's Rating or Skillwire Rating, whichever is lower.
									// If this is a Knowsoft or Linguasoft, it is not limited to the Skillwire Rating.
									if (objChild.Name == "Activesoft")
										intRating = Math.Min(objChild.Rating, objImprovementManager.ValueOf(Improvement.ImprovementType.Skillwire));
									else
										intRating = objChild.Rating;
									break;
								}
							}
						}
					}

					foreach (TechProgram objProgram in _objCharacter.TechPrograms)
					{
						// Look for any Skillsoft Complex Forms that would conflict with the Skill's Rating.
						if (objProgram.Category == "Skillsofts" && (objProgram.Extra == _strName || objProgram.Extra == _strName + ", " + LanguageManager.Instance.GetString("Label_SelectGear_Hacked")))
						{
							if (objProgram.Rating > _intRating)
							{
								// Use the Complex Form's Rating or Skillwire Rating, whichever is lower.
								// If this is a Knowsoft or Linguasoft, it is not limited to the Skillwire Rating.
								if (objProgram.Name == "Activesoft")
									intRating = Math.Min(objProgram.Rating, objImprovementManager.ValueOf(Improvement.ImprovementType.Skillwire));
								else
									intRating = objProgram.Rating;
								break;
							}
						}
					}
				}

				return intRating;
			}
		}

		/// <summary>
		/// Skill's total Rating (Rating + Modifiers).
		/// </summary>
		public int TotalRating
		{
			get
			{
				string strAttribute = _strAttribute;
				foreach (Improvement objImprovement in _objCharacter.Improvements)
				{
					if (objImprovement.ImproveType == Improvement.ImprovementType.SwapSkillAttribute && objImprovement.ImprovedName == _strAttribute && objImprovement.Enabled)
					{
						switch (_strAttribute)
						{
							case "BOD":
								strAttribute = "WIL";
								break;
							case "AGI":
								strAttribute = "LOG";
								break;
							case "REA":
								strAttribute = "INT";
								break;
							case "STR":
								strAttribute = "CHA";
								break;
						}
					}
				}

				int intRating = CalculatedRating;

				int intTotal = 0;
				int intAttribute = _objCharacter.GetAttribute(strAttribute).TotalValue;

				// If the Attribute is MAG and the character is a Mystic Adept, then only the Magician's portion of MAG counts towards the Skill.
				if (strAttribute == "MAG" && _objCharacter.AdeptEnabled && _objCharacter.MagicianEnabled)
					intAttribute = _objCharacter.MAGMagician;

				// If defaulting is allowed and the Skill has a Rating of 0, then use the Attribute - 1 as the total.
				if (Default && intRating == 0)
				{
					intTotal = intAttribute - 1;
					// If the Options to include Modifiers when Defaulting is turned on, include the Modifiers.
					if (_objCharacter.Options.SkillDefaultingIncludesModifiers)
						intTotal += RatingModifiers + DicePoolModifiers;

					// If the option to cap Skill dice pools to 20 or 2 x (Natural Attribute + Rating) is on, enforce it.
					if (_objCharacter.Options.CapSkillRating)
					{
						int intMax = (_objCharacter.GetAttribute(strAttribute).Value + _intRating) * 2;
						intMax = Math.Max(20, intMax);
						intTotal = Math.Min(intMax, intTotal);
					}

					intTotal += _objCharacter.WoundModifiers;
				}
				else
				{
					intTotal = intRating;
					intTotal += RatingModifiers;

					// If the option to enforce the maximum modified Skill Rating is turned on, make sure the total value (less Attribute) does
					// not exceed 1.5X the current Rating. The maximum modifier should be rounded down. According to SR4 118, the maximum possible Rating 9 , or 10 with the Aptitude Quality.
					if (_objCharacter.Options.EnforceMaximumSkillRatingModifier)
					{
						if (intTotal > Convert.ToInt32(Math.Floor(Convert.ToDouble(intRating, GlobalOptions.Instance.CultureInfo) * 1.5)))
							intTotal = Convert.ToInt32(Math.Floor(Convert.ToDouble(intRating, GlobalOptions.Instance.CultureInfo) * 1.5));
					}
					intTotal += DicePoolModifiers;

					// Add the linked Attribute's total.
					intTotal += intAttribute;

					// If the option to cap Skill dice pools to 20 or 2 x (Natural Attribute + Rating) is on, enforce it.
					if (_objCharacter.Options.CapSkillRating)
					{
						if (intRating > 0)
						{
						}
						int intMax = (_objCharacter.GetAttribute(strAttribute).Value + _intRating) * 2;
						intMax = Math.Max(20, intMax);
						intTotal = Math.Min(intMax, intTotal);
					}

					// Subtract Wound Modifiers.
					intTotal += _objCharacter.WoundModifiers;
				}

				// If defaulting is not allowed and the Skill has a Rating of 0, the Skill's total should also be 0.
				if (!Default && intRating == 0)
					intTotal = 0;

				// Skills cannot have a negative dice pool.
				if (intTotal < 0)
					intTotal = 0;

				return intTotal;
			}
		}

		/// <summary>
		/// Skill's Modifiers that come from its linked Attribute.
		/// </summary>
		public int AttributeModifiers
		{
			get
			{
				return _objCharacter.GetAttribute(Attribute).TotalValue;
			}
		}

		/// <summary>
		/// Skill's Rating Modifiers.
		/// </summary>
		public int RatingModifiers
		{
			get
			{
				int intModifier = 0;
				foreach (Improvement objImprovement in _objCharacter.Improvements)
				{
					bool blnGroups;
					if (objImprovement.AddToRating && objImprovement.Enabled && AppliesToSkill(objImprovement, false, true, out blnGroups))
						intModifier += objImprovement.Value;
				}

				return intModifier;
			}
		}

		/// <summary>
		/// Skill's Dice Pool Modifiers.
		/// </summary>
		public int DicePoolModifiers
		{
			get
			{
				return DicePoolPass(false).Value + DicePoolPass(true).Value;
			}
		}

		/// <summary>
		/// Skill's Dice Pool Modifiers Tooltip.
		/// </summary>
		public string DicePoolModifiersTooltip
		{
			get
			{
				string strReturn = "";
				foreach (bool blnCustom in new[] { false, true })
				{
					foreach (StackingRule.Entry objEntry in DicePoolPass(blnCustom).Listed)
					{
						if (objEntry.Value != 0)
							strReturn += " + " + _objCharacter.GetObjectName(objEntry.Improvement) + " (" + objEntry.Value.ToString() + ")";
					}
				}
				return strReturn;
			}
		}

		private StackingRule.Result DicePoolPass(bool blnCustom)
		{
			StackingRule objRule = new StackingRule();
			foreach (Improvement objImprovement in _objCharacter.Improvements)
			{
				if (objImprovement.AddToRating || !objImprovement.Enabled || objImprovement.Custom != blnCustom)
					continue;
				bool blnGroups;
				if (AppliesToSkill(objImprovement, blnCustom, false, out blnGroups))
					objRule.Add(objImprovement, objImprovement.Value, blnGroups ? objImprovement.UniqueName : "");
			}
			return objRule.Apply(blnCustom ? StackingRule.Mode.GroupsDropped : StackingRule.Mode.PrecedenceReplaces, _objCharacter.Options);
		}

		// - only these targets group: the custom pass groups the skill itself alone
		// - only the rating drops a skill group by the skill's category
		private bool AppliesToSkill(Improvement objImprovement, bool blnCustom, bool blnRating, out bool blnGroups)
		{
			blnGroups = false;
			switch (objImprovement.ImproveType)
			{
				case Improvement.ImprovementType.Skill:
					if (_blnExoticSkill)
						return objImprovement.ImprovedName == _strName + " (" + _strSkillSpec + ")";
					blnGroups = true;
					return objImprovement.ImprovedName == _strName;
				case Improvement.ImprovementType.SkillGroup:
					return objImprovement.ImprovedName == _strSkillGroup && !objImprovement.Exclude.Contains(_strName)
						&& !(blnRating && objImprovement.Exclude.Contains(_strSkillCategory));
				case Improvement.ImprovementType.SkillCategory:
					blnGroups = !blnCustom;
					return objImprovement.ImprovedName == _strSkillCategory && !objImprovement.Exclude.Contains(_strName);
				case Improvement.ImprovementType.SkillAttribute:
					blnGroups = !blnCustom;
					return objImprovement.ImprovedName == _strAttribute && !objImprovement.Exclude.Contains(_strName);
				case Improvement.ImprovementType.EnhancedArticulation:
					return _strSkillCategory == "Physical Active" && (_strAttribute == "BOD" || _strAttribute == "AGI" || _strAttribute == "REA" || _strAttribute == "STR");
				default:
					return false;
			}
		}

		/// <summary>
		/// Maximum Rating for the Skill.
		/// </summary>
		public int RatingMaximum
		{
			get
			{
				int intModifier = 0;
				foreach (Improvement objImprovement in _objCharacter.Improvements)
				{
					if (objImprovement.ImproveType == Improvement.ImprovementType.Skill && objImprovement.ImprovedName == _strName && objImprovement.Enabled)
						intModifier += objImprovement.Maximum;
				}
				return _intRatingMaximum + intModifier;
			}
			set
			{
				_intRatingMaximum = value;
			}
		}

		/// <summary>
		/// Translated Attribute.
		/// </summary>
		public string DisplayAttribute
		{
			get
			{
				string strReturn = "";
				strReturn = LanguageManager.Instance.GetString("String_Attribute" + Attribute + "Short");

				return strReturn;
			}
		}
		#endregion

		#region Methods
		/// <summary>
		/// Whether Uneducated, Uncouth or Infirm double what the skill costs.
		/// </summary>
		public bool CostsDoubleByTrait
		{
			get
			{
				return (_objCharacter.Uneducated && (_strSkillCategory == "Technical Active" || _strSkillCategory == "Academic" || _strSkillCategory == "Professional"))
					|| (_objCharacter.Uncouth && _strSkillCategory == "Social Active")
					|| (_objCharacter.Infirm && _strSkillCategory == "Physical Active");
			}
		}

		/// <summary>
		/// Calculate the amount of BP/Karma spent on the Skill.
		/// </summary>
		private int CalculatedBP()
		{
			int intBP = 0;
			// The print prices a knowledge skill like an active one, without its trait rule.
			bool blnDoubled = !_blnKnowledgeSkill && CostsDoubleByTrait;

			if (_intRating > 0 && !_blnIsGrouped)
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// Each Skill Rating costs 4 BP (only look at Skills that are not part of a Skill Group). (doubled if Uneducated and Technical Active, Uncouth and Social Active, or Inform and Physical Active)
					if (blnDoubled)
					{
						intBP += (_intRating * _objCharacter.Options.BPActiveSkill) * 2;
						// BP cost is doubled when increasing a Skill's Rating above 6.
						if (_intRating > 6)
							intBP += (_intRating - 6) * (_objCharacter.Options.BPActiveSkill * 2);
					}
					else
					{
						intBP += _intRating * _objCharacter.Options.BPActiveSkill;
						// BP cost is doubled when increasing a Skill's Rating above 6.
						if (_intRating > 6)
							intBP += (_intRating - 6) * _objCharacter.Options.BPActiveSkill;
					}
				}
				else
				{
					// The first point in a Skill costs KarmaNewActiveSkill.
					// Each additional beyond 1 costs i x KarmaImproveActiveSkill.
					if (blnDoubled)
						intBP += _objCharacter.Options.KarmaNewActiveSkill * 2;
					else
						intBP += _objCharacter.Options.KarmaNewActiveSkill;
					for (int i = 2; i <= _intRating; i++)
					{
						if (blnDoubled)
						{
							intBP += (i * _objCharacter.Options.KarmaImproveActiveSkill * 2);
							// Karma cost is doubled when increasing a Skill's Rating above 6.
							if (i > 6)
								intBP += (i * _objCharacter.Options.KarmaImproveActiveSkill) * 2;
						}
						else
						{
							intBP += i * _objCharacter.Options.KarmaImproveActiveSkill;
							// Karma cost is doubled when increasing a Skill's Rating above 6.
							if (i > 6)
								intBP += i * _objCharacter.Options.KarmaImproveActiveSkill;
						}
					}
				}
			}

			// Specialization Cost (Exotic skills do not count since their "Spec" is actually what the Skill is being used for and cannot be Specialized).
			if (_strSkillSpec.Trim() != string.Empty && !_blnExoticSkill)
			{
				if (_objCharacter.BuildMethod == CharacterBuildMethod.BP)
				{
					// Each Specialization costs an additional 2 BP.
					intBP += _objCharacter.Options.BPActiveSkillSpecialization;
				}
				else
				{
					// Each Specialization costs KarmaSpecialization.
					intBP += _objCharacter.Options.KarmaSpecialization;
				}
			}

			return intBP;
		}
		#endregion
	}
}