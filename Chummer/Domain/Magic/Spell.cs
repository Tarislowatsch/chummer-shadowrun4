using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// A Magician Spell.
	/// </summary>
	public class Spell
	{
		private Guid _guiID = new Guid();
		private string _strName = "";
		private string _strDescriptors = "";
		private string _strCategory = "";
		private string _strType = "";
		private string _strRange = "";
		private string _strDamage = "";
		private string _strDuration = "";
		private string _strDV = "";
		private string _strSource = "";
		private string _strPage = "";
		private string _strExtra = "";
		private bool _blnLimited = false;
		private bool _blnExtended = false;
		private string _strNotes = "";
		private readonly Character _objCharacter;
		private string _strAltName = "";
		private string _strAltCategory = "";
		private string _strAltPage = "";

		#region Constructor, Create, Save, Load, and Print Methods
		public Spell(Character objCharacter)
		{
			// Create the GUID for the new Spell.
			_guiID = Guid.NewGuid();
			_objCharacter = objCharacter;
		}

		/// Create a Spell from an XmlNode and return the TreeNodes for it.
		/// <param name="objXmlSpellNode">XmlNode to create the object from.</param>
		/// <param name="objCharacter">Character the Gear is being added to.</param>
		/// <param name="objNode">TreeNode to populate a TreeView.</param>
		/// <param name="strForcedValue">Value to forcefully select for any ImprovementManager prompts.</param>
		/// <param name="blnLimited">Whether or not the Spell should be marked as Limited.</param>
		/// <param name="blnExtended">Whether or not the Spell should be marked as Extended.</param>
		public void Create(XmlNode objXmlSpellNode, Character objCharacter, TreeNode objNode, string strForcedValue = "", bool blnLimited = false, bool blnExtended = false)
		{
			_strName = objXmlSpellNode["name"].InnerText;
			_strDescriptors = objXmlSpellNode["descriptor"].InnerText;
			_strCategory = objXmlSpellNode["category"].InnerText;
			_strType = objXmlSpellNode["type"].InnerText;
			_strRange = objXmlSpellNode["range"].InnerText;
			_strDamage = objXmlSpellNode["damage"].InnerText;
			_strDuration = objXmlSpellNode["duration"].InnerText;
			_strDV = objXmlSpellNode["dv"].InnerText;
			_blnLimited = blnLimited;
			_blnExtended = blnExtended;
			_strSource = objXmlSpellNode["source"].InnerText;
			_strPage = objXmlSpellNode["page"].InnerText;

			ImprovementManager objImprovementManager = new ImprovementManager(objCharacter);
			objImprovementManager.ForcedValue = strForcedValue;

			if (GlobalOptions.Instance.Language != "en-us")
			{
				XmlDocument objXmlDocument = XmlManager.Instance.Load("spells.xml");
				XmlNode objSpellNode = objXmlDocument.SelectSingleNode("/chummer/spells/spell[name = \"" + _strName + "\"]");
				if (objSpellNode != null)
				{
					if (objSpellNode["translate"] != null)
						_strAltName = objSpellNode["translate"].InnerText;
					if (objSpellNode["altpage"] != null)
						_strAltPage = objSpellNode["altpage"].InnerText;
				}

				objSpellNode = objXmlDocument.SelectSingleNode("/chummer/categories/category[. = \"" + _strCategory + "\"]");
				if (objSpellNode != null)
				{
					if (objSpellNode.Attributes["translate"] != null)
						_strAltCategory = objSpellNode.Attributes["translate"].InnerText;
				}
			}

			if (objXmlSpellNode["bonus"] != null)
			{
				if (!objImprovementManager.CreateImprovements(Improvement.ImprovementSource.Spell, _guiID.ToString(), objXmlSpellNode["bonus"], false, 1, DisplayNameShort))
				{
					_guiID = Guid.Empty;
					return;
				}
				if (objImprovementManager.SelectedValue != "")
				{
					_strExtra = objImprovementManager.SelectedValue;
				}
			}

			//TreeNode objNode = new TreeNode();
			objNode.Text = DisplayName;
			objNode.Tag = _guiID.ToString();

			//return objNode;
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("spell");
			objWriter.WriteElementString("guid", _guiID.ToString());
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("descriptors", _strDescriptors);
			objWriter.WriteElementString("category", _strCategory);
			objWriter.WriteElementString("type", _strType);
			objWriter.WriteElementString("range", _strRange);
			objWriter.WriteElementString("damage", _strDamage);
			objWriter.WriteElementString("duration", _strDuration);
			objWriter.WriteElementString("dv", _strDV);
			objWriter.WriteElementString("limited", _blnLimited.ToString());
			objWriter.WriteElementString("extended", _blnExtended.ToString());
			objWriter.WriteElementString("source", _strSource);
			objWriter.WriteElementString("page", _strPage);
			objWriter.WriteElementString("extra", _strExtra);
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Spell from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_guiID = Guid.Parse(objNode["guid"].InnerText);
			_strName = objNode["name"].InnerText;
			_strDescriptors = objNode["descriptors"].InnerText;
			_strCategory = objNode["category"].InnerText;
			_strType = objNode["type"].InnerText;
			_strRange = objNode["range"].InnerText;
			_strDamage = objNode["damage"].InnerText;
			_strDuration = objNode["duration"].InnerText;
			_strDV = objNode["dv"].InnerText;
			try
			{
				_blnLimited = Convert.ToBoolean(objNode["limited"].InnerText);
			}
			catch
			{
			}
			try
			{
				_blnExtended = Convert.ToBoolean(objNode["extended"].InnerText);
			}
			catch
			{
			}
			_strSource = objNode["source"].InnerText;
			try
			{
				_strPage = objNode["page"].InnerText;
			}
			catch
			{
			}

			try
			{
				_strExtra = objNode["extra"].InnerText;
			}
			catch
			{
			}
			try
			{
				_strNotes = objNode["notes"].InnerText;
			}
			catch
			{
			}

			if (GlobalOptions.Instance.Language != "en-us")
			{
				XmlDocument objXmlDocument = XmlManager.Instance.Load("spells.xml");
				XmlNode objSpellNode = objXmlDocument.SelectSingleNode("/chummer/spells/spell[name = \"" + _strName + "\"]");
				if (objSpellNode != null)
				{
					if (objSpellNode["translate"] != null)
						_strAltName = objSpellNode["translate"].InnerText;
					if (objSpellNode["altpage"] != null)
						_strAltPage = objSpellNode["altpage"].InnerText;
				}

				objSpellNode = objXmlDocument.SelectSingleNode("/chummer/categories/category[. = \"" + _strCategory + "\"]");
				if (objSpellNode != null)
				{
					if (objSpellNode.Attributes["translate"] != null)
						_strAltCategory = objSpellNode.Attributes["translate"].InnerText;
				}
			}
		}

		/// <summary>
		/// Print the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Print(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("spell");
			if (_blnLimited)
				objWriter.WriteElementString("name", DisplayNameShort + " (" + LanguageManager.Instance.GetString("String_SpellLimited") + ")");
			else
				objWriter.WriteElementString("name", DisplayNameShort);
			objWriter.WriteElementString("descriptors", DisplayDescriptors);
			objWriter.WriteElementString("category", DisplayCategory);
			objWriter.WriteElementString("type", DisplayType);
			objWriter.WriteElementString("range", DisplayRange);
			objWriter.WriteElementString("damage", DisplayDamage);
			objWriter.WriteElementString("duration", DisplayDuration);
			objWriter.WriteElementString("dv", DisplayDV);
			objWriter.WriteElementString("source", _objCharacter.Options.LanguageBookShort(_strSource));
			objWriter.WriteElementString("page", Page);
			objWriter.WriteElementString("extra", LanguageManager.Instance.TranslateExtra(_strExtra));
			if (_objCharacter.Options.PrintNotes)
				objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// Internal identifier which will be used to identify this Spell in the Improvement system.
		/// </summary>
		public string InternalId
		{
			get
			{
				return _guiID.ToString();
			}
		}

		/// <summary>
		/// Spell's name.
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
		/// Spell's descriptors.
		/// </summary>
		public string Descriptors
		{
			get
			{
				return _strDescriptors;
			}
			set
			{
				_strDescriptors = value;
			}
		}

		/// <summary>
		/// Translated Descriptors.
		/// </summary>
		public string DisplayDescriptors
		{
			get
			{
				string strReturn = "";
				bool blnExtendedFound = false;

				string[] strDescriptorsIn = _strDescriptors.Split(',');
				foreach (string strDescriptor in strDescriptorsIn)
				{
					switch (strDescriptor.Trim())
					{
						case "Active":
							strReturn += LanguageManager.Instance.GetString("String_DescActive") + ", ";
							break;
						case "Area":
							if (_blnExtended)
							{
								// Replace Area with Extended Area if the Extended flag is enabled.
								strReturn += LanguageManager.Instance.GetString("String_DescExtendedArea") + ", ";
								blnExtendedFound = true;
							}
							else
								strReturn += LanguageManager.Instance.GetString("String_DescArea") + ", ";
							break;
						case "Direct":
							strReturn += LanguageManager.Instance.GetString("String_DescDirect") + ", ";
							break;
						case "Directional":
							strReturn += LanguageManager.Instance.GetString("String_DescDirectional") + ", ";
							break;
						case "Elemental":
							strReturn += LanguageManager.Instance.GetString("String_DescElemental") + ", ";
							break;
						case "Environmental":
							strReturn += LanguageManager.Instance.GetString("String_DescEnvironmental") + ", ";
							break;
						case "Extended Area":
							strReturn += LanguageManager.Instance.GetString("String_DescExtendedArea") + ", ";
							blnExtendedFound = true;
							break;
						case "Indirect":
							strReturn += LanguageManager.Instance.GetString("String_DescIndirect") + ", ";
							break;
						case "Mana":
							strReturn += LanguageManager.Instance.GetString("String_DescMana") + ", ";
							break;
						case "Mental":
							strReturn += LanguageManager.Instance.GetString("String_DescMental") + ", ";
							break;
						case "Multi-Sense":
							strReturn += LanguageManager.Instance.GetString("String_DescMultiSense") + ", ";
							break;
						case "Negative":
							strReturn += LanguageManager.Instance.GetString("String_DescNegative") + ", ";
							break;
						case "Obvious":
							strReturn += LanguageManager.Instance.GetString("String_DescObvious") + ", ";
							break;
						case "Passive":
							strReturn += LanguageManager.Instance.GetString("String_DescPassive") + ", ";
							break;
						case "Physical":
							strReturn += LanguageManager.Instance.GetString("String_DescPhysical") + ", ";
							break;
						case "Psychic":
							strReturn += LanguageManager.Instance.GetString("String_DescPsychic") + ", ";
							break;
						case "Realistic":
							strReturn += LanguageManager.Instance.GetString("String_DescRealistic") + ", ";
							break;
						case "Single-Sense":
							strReturn += LanguageManager.Instance.GetString("String_DescSingleSense") + ", ";
							break;
						case "Touch":
							strReturn += LanguageManager.Instance.GetString("String_DescTouch") + ", ";
							break;
					}
				}

				// If Extended Area was not found and the Extended flag is enabled, add Extended Area to the list of Descriptors.
				if (_blnExtended && !blnExtendedFound)
					strReturn += LanguageManager.Instance.GetString("String_DescExtendedArea") + ", ";

				// Remove the trailing comma.
				if (strReturn != string.Empty)
					strReturn = strReturn.Substring(0, strReturn.Length - 2);

				return strReturn;
			}
		}

		/// <summary>
		/// Translated Category.
		/// </summary>
		public string DisplayCategory
		{
			get
			{
				string strReturn = _strCategory;
				if (_strAltCategory != string.Empty)
					strReturn = _strAltCategory;

				return strReturn;
			}
		}

		/// <summary>
		/// Spell's category.
		/// </summary>
		public string Category
		{
			get
			{
				return _strCategory;
			}
			set
			{
				_strCategory = value;
			}
		}

		/// <summary>
		/// Spell's type.
		/// </summary>
		public string Type
		{
			get
			{
				return _strType;
			}
			set
			{
				_strType = value;
			}
		}

		/// <summary>
		/// Translated Type.
		/// </summary>
		public string DisplayType
		{
			get
			{
				string strReturn = "";

				switch (_strType)
				{
					case "M":
						strReturn = LanguageManager.Instance.GetString("String_SpellTypeMana");
						break;
					default:
						strReturn = LanguageManager.Instance.GetString("String_SpellTypePhysical");
						break;
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Translated Drain Value.
		/// </summary>
		public string DisplayDV
		{
			get
			{
				string strReturn = _strDV.Replace("/", "÷");
				strReturn = strReturn.Replace("F", LanguageManager.Instance.GetString("String_SpellForce"));
				strReturn = strReturn.Replace("Overflow damage", LanguageManager.Instance.GetString("String_SpellOverflowDamage"));
				strReturn = strReturn.Replace("Damage Value", LanguageManager.Instance.GetString("String_SpellDamageValue"));
				strReturn = strReturn.Replace("Toxin DV", LanguageManager.Instance.GetString("String_SpellToxinDV"));
				strReturn = strReturn.Replace("Disease DV", LanguageManager.Instance.GetString("String_SpellDiseaseDV"));
				strReturn = strReturn.Replace("Radiation Power", LanguageManager.Instance.GetString("String_SpellRadiationPower"));

				if (_blnExtended)
				{
					// Add +2 to the DV value if Extended is selected.
					int intPos = strReturn.IndexOf(')') + 1;
					string strAfter = strReturn.Substring(intPos, strReturn.Length - intPos);
					strReturn = strReturn.Remove(intPos, strReturn.Length - intPos);
					if (strAfter == string.Empty)
						strAfter = "+2";
					else
					{
						int intValue = Convert.ToInt32(strAfter) + 2;
						if (intValue == 0)
							strAfter = "";
						else if (intValue > 0)
							strAfter = "+" + intValue.ToString();
						else
							strAfter = intValue.ToString();
					}
					strReturn += strAfter;
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Drain Tooltip.
		/// </summary>
		public string DVTooltip
		{
			get
			{
				string strTip = LanguageManager.Instance.GetString("Tip_SpellDrainBase");
				int intMAG = _objCharacter.MAG.TotalValue;

				if (_objCharacter.AdeptEnabled && _objCharacter.MagicianEnabled)
				{
					if (_objCharacter.Options.SpiritForceBasedOnTotalMAG)
						intMAG = _objCharacter.MAG.TotalValue;
					else
						intMAG = _objCharacter.MAGMagician;
				}

				XmlDocument objXmlDocument = new XmlDocument();
				XPathNavigator nav = objXmlDocument.CreateNavigator();
				XPathExpression xprDV;

				try
				{
					for (int i = 1; i <= intMAG * 2; i++)
					{
						// Calculate the Spell's Drain for the current Force.
						xprDV = nav.Compile(_strDV.Replace("F", i.ToString()).Replace("/", " div "));
						decimal decDV = Convert.ToDecimal(nav.Evaluate(xprDV).ToString());
						decDV = Math.Floor(decDV);
						int intDV = Convert.ToInt32(decDV);
						// Drain cannot be lower than 1.
						if (intDV < 1)
							intDV = 1;
						strTip += "\n   " + LanguageManager.Instance.GetString("String_Force") + " " + i.ToString() + ": " + intDV.ToString();
					}
				}
				catch
				{
					strTip = LanguageManager.Instance.GetString("Tip_SpellDrainSeeDescription");
				}

				return strTip;
			}
		}

		/// <summary>
		/// Spell's range.
		/// </summary>
		public string Range
		{
			get
			{
				return _strRange;
			}
			set
			{
				_strRange = value;
			}
		}

		/// <summary>
		/// Translated Range.
		/// </summary>
		public string DisplayRange
		{
			get
			{
				string strReturn = _strRange;
				strReturn = strReturn.Replace("Self", LanguageManager.Instance.GetString("String_SpellRangeSelf"));
				strReturn = strReturn.Replace("LOS", LanguageManager.Instance.GetString("String_SpellRangeLineOfSight"));
				strReturn = strReturn.Replace("LOI", LanguageManager.Instance.GetString("String_SpellRangeLineOfInfluence"));
				strReturn = strReturn.Replace("T", LanguageManager.Instance.GetString("String_SpellRangeTouch"));
				strReturn = strReturn.Replace("(A)", "(" + LanguageManager.Instance.GetString("String_SpellRangeArea") + ")");
				strReturn = strReturn.Replace("MAG", LanguageManager.Instance.GetString("String_AttributeMAGShort"));

				return strReturn;
			}
		}

		/// <summary>
		/// Spell's damage.
		/// </summary>
		public string Damage
		{
			get
			{
				return _strDamage;
			}
			set
			{
				_strDamage = value;
			}
		}

		/// <summary>
		/// Translated Damage.
		/// </summary>
		public string DisplayDamage
		{
			get
			{
				string strReturn = "";

				switch (_strDamage)
				{
					case "P":
						strReturn = LanguageManager.Instance.GetString("String_DamagePhysical");
						break;
					case "S":
						strReturn = LanguageManager.Instance.GetString("String_DamageStun");
						break;
					default:
						strReturn = "";
						break;
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Spell's duration.
		/// </summary>
		public string Duration
		{
			get
			{
				return _strDuration;
			}
			set
			{
				_strDuration = value;
			}
		}

		/// <summary>
		/// Translated Duration.
		/// </summary>
		public string DisplayDuration
		{
			get
			{
				string strReturn = "";

				switch (_strDuration)
				{
					case "P":
						strReturn = LanguageManager.Instance.GetString("String_SpellDurationPermanent");
						break;
					case "S":
						strReturn = LanguageManager.Instance.GetString("String_SpellDurationSustained");
						break;
					default:
						strReturn = LanguageManager.Instance.GetString("String_SpellDurationInstant");
						break;
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Spell's drain value.
		/// </summary>
		public string DV
		{
			get
			{
				return _strDV;
			}
			set
			{
				_strDV = value;
			}
		}

		/// <summary>
		/// Spell's Source.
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
		/// Sourcebook Page Number.
		/// </summary>
		public string Page
		{
			get
			{
				string strReturn = _strPage;
				if (_strAltPage != string.Empty)
					strReturn = _strAltPage;

				return strReturn;
			}
			set
			{
				_strPage = value;
			}
		}

		/// <summary>
		/// Extra information from Improvement dialogues.
		/// </summary>
		public string Extra
		{
			get
			{
				return _strExtra;
			}
			set
			{
				_strExtra = value;
			}
		}

		/// <summary>
		/// Whether or not the Spell is Limited.
		/// </summary>
		public bool Limited
		{
			get
			{
				return _blnLimited;
			}
			set
			{
				_blnLimited = value;
			}
		}

		/// <summary>
		/// Whether or not the Spell is Extended.
		/// </summary>
		public bool Extended
		{
			get
			{
				return _blnExtended;
			}
			set
			{
				_blnExtended = value;
			}
		}

		/// <summary>
		/// Notes.
		/// </summary>
		public string Notes
		{
			get
			{
				return _strNotes;
			}
			set
			{
				_strNotes = value;
			}
		}

		/// <summary>
		/// The name of the object as it should be displayed on printouts (translated name only).
		/// </summary>
		public string DisplayNameShort
		{
			get
			{
				string strReturn = _strName;
				if (_strAltName != string.Empty)
					strReturn = _strAltName;

				if (_blnExtended)
					strReturn += ", " + LanguageManager.Instance.GetString("String_SpellExtended");

				return strReturn;
			}
		}

		/// <summary>
		/// The name of the object as it should be displayed in lists.
		/// </summary>
		public string DisplayName
		{
			get
			{
				LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);

				string strReturn = DisplayNameShort;

				if (_blnLimited)
					strReturn += " (" + LanguageManager.Instance.GetString("String_SpellLimited") + ")";
				if (_strExtra != "")
				{
					// Attempt to retrieve the Attribute name.
					try
					{
						if (LanguageManager.Instance.GetString("String_Attribute" + _strExtra + "Short") != "")
							strReturn += " (" + LanguageManager.Instance.GetString("String_Attribute" + _strExtra + "Short") + ")";
						else
							strReturn += " (" + LanguageManager.Instance.TranslateExtra(_strExtra) + ")";
					}
					catch
					{
						strReturn += " (" + LanguageManager.Instance.TranslateExtra(_strExtra) + ")";
					}
				}
				return strReturn;
			}
		}
		#endregion

		#region ComplexProperties
		/// <summary>
		/// The Dice Pool size for the Active Skill required to cast the Spell.
		/// </summary>
		public int DicePool
		{
			get
			{
				int intReturn = 0;
				string strPoolTip = "";
				foreach (Skill objSkill in _objCharacter.Skills)
				{
					if (objSkill.Name == "Spellcasting")
					{
						intReturn = objSkill.TotalRating;
						// Add any Specialization bonus if applicable.
						if (objSkill.Specialization == _strCategory)
							intReturn += 2;
					}
				}

				// Include any Improvements to the Spell Category.
				ImprovementManager objImprovementManager = new ImprovementManager(_objCharacter);
				intReturn += objImprovementManager.ValueOf(Improvement.ImprovementType.SpellCategory, false, _strCategory);

				return intReturn;
			}
		}

		/// <summary>
		/// Tooltip information for the Dice Pool.
		/// </summary>
		public string DicePoolTooltip
		{
			get
			{
				string strReturn = "";

				foreach (Skill objSkill in _objCharacter.Skills)
				{
					if (objSkill.Name == "Spellcasting")
					{
						strReturn = objSkill.DisplayName + " (" + objSkill.TotalRating.ToString() + ")";
						// Add any Specialization bonus if applicable.
						if (objSkill.Specialization == _strCategory)
							strReturn += " + " + LanguageManager.Instance.GetString("String_ExpenseSpecialization") + ": " + DisplayCategory + " (2)";
					}
				}

				// Include any Improvements to the Spell Category.
				ImprovementManager objImprovementManager = new ImprovementManager(_objCharacter);
				if (objImprovementManager.ValueOf(Improvement.ImprovementType.SpellCategory, false, _strCategory) != 0)
					strReturn += " + " + DisplayCategory + " (" + objImprovementManager.ValueOf(Improvement.ImprovementType.SpellCategory, false, _strCategory).ToString() + ")";

				return strReturn;
			}
		}
		#endregion
	}
}