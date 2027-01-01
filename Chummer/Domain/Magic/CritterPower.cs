using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// A Critter Power.
	/// </summary>
	public class CritterPower : CatalogEntity
	{
		private string _strCategory = "";
		private string _strType = "";
		private string _strAction = "";
		private string _strRange = "";
		private string _strDuration = "";
		private string _strExtra = "";
		private double _dblPowerPoints = 0.0;
		private XmlNode _nodBonus;
		private bool _blnCountTowardsLimit = true;

		#region Constructor, Create, Save, Load, and Print Methods
		public CritterPower(Character objCharacter) : base(objCharacter)
		{
		}

		/// Create a Critter Power from an XmlNode.
		/// <param name="objXmlPowerNode">XmlNode to create the object from.</param>
		/// <param name="objCharacter">Character the Gear is being added to.</param>
		/// <param name="intRating">Selected Rating for the Gear.</param>
		/// <param name="strForcedValue">Value to forcefully select for any ImprovementManager prompts.</param>
		public void Create(XmlNode objXmlPowerNode, Character objCharacter, int intRating = 0, string strForcedValue = "")
		{
			_strName = objXmlPowerNode["name"].InnerText;
			_strCategory = objXmlPowerNode["category"].InnerText;
			_strType = objXmlPowerNode["type"].InnerText;
			_strAction = objXmlPowerNode["action"].InnerText;
			_strRange = objXmlPowerNode["range"].InnerText;
			_strDuration = objXmlPowerNode["duration"].InnerText;
			_strSource = objXmlPowerNode["source"].InnerText;
			_strPage = objXmlPowerNode["page"].InnerText;
			_nodBonus = objXmlPowerNode["bonus"];

			if (intRating != 0)
				_strExtra = intRating.ToString();

			// If the piece grants a bonus, pass the information to the Improvement Manager.
			if (objXmlPowerNode.InnerXml.Contains("<bonus>"))
			{
				ImprovementManager objImprovementManager = new ImprovementManager(objCharacter);
				objImprovementManager.ForcedValue = strForcedValue;
				if (!objImprovementManager.CreateImprovements(Improvement.ImprovementSource.CritterPower, _guiID.ToString(), _nodBonus, true, intRating, DisplayNameShort))
				{
					_guiID = Guid.Empty;
					return;
				}
				if (objImprovementManager.SelectedValue != "")
					_strExtra = objImprovementManager.SelectedValue;
			}
		}

		/// <summary>
		/// Give a character a Critter Power, even if it already has it.
		/// </summary>
		/// <param name="objCharacter">Character to give the Power to.</param>
		/// <param name="strName">Name in critterpowers.xml.</param>
		/// <param name="intRating">Rating of the Power.</param>
		/// <param name="strExtra">Choice the Power must have, empty to ask for it.</param>
		public static CritterPower Add(Character objCharacter, string strName, int intRating = 0, string strExtra = "")
		{
			XmlNode objXmlPower = XmlManager.Instance.Load("critterpowers.xml").SelectSingleNode("/chummer/powers/power[name = \"" + strName + "\"]");
			CritterPower objPower = new CritterPower(objCharacter);
			objPower.Create(objXmlPower, objCharacter, intRating, strExtra);
			objPower.KeepWithoutChoice();
			objCharacter.CritterPowers.Add(objPower);
			return objPower;
		}

		/// <summary>
		/// Give a character the Critter Powers that a Metatype, Quality or Vessel comes with.
		/// </summary>
		/// <param name="objCharacter">Character to give the Powers to.</param>
		/// <param name="objXmlOwner">XmlNode that lists the Powers.</param>
		/// <returns>The new Powers.</returns>
		public static List<CritterPower> AddGranted(Character objCharacter, XmlNode objXmlOwner)
		{
			List<CritterPower> lstPowers = new List<CritterPower>();
			foreach (XmlNode objXmlPower in objXmlOwner.SelectNodes("powers/power"))
			{
				int intRating = 0;
				if (objXmlPower.Attributes["rating"] != null)
					intRating = Convert.ToInt32(objXmlPower.Attributes["rating"].InnerText);
				string strExtra = objXmlPower.Attributes["select"]?.InnerText ?? "";
				lstPowers.Add(Add(objCharacter, objXmlPower.InnerText, intRating, strExtra));
			}
			return lstPowers;
		}

		/// <summary>
		/// Take away the Critter Powers that a Quality came with.
		/// </summary>
		/// <param name="objXmlOwner">XmlNode that lists the Powers.</param>
		/// <returns>InternalIds of the removed Powers.</returns>
		public static List<string> RemoveGranted(Character objCharacter, ImprovementManager objImprovementManager, XmlNode objXmlOwner)
		{
			// The last one: the character may have had the same Power before.
			return RemoveListed(objCharacter, objImprovementManager, objXmlOwner, lstOwned => lstOwned.LastOrDefault());
		}

		/// <summary>
		/// Take away the Critter Powers that a Metatype or Metavariant came with.
		/// </summary>
		/// <param name="objXmlOwner">XmlNode that lists the Powers.</param>
		/// <returns>InternalIds of the removed Powers.</returns>
		public static List<string> RemoveOfMetatype(Character objCharacter, ImprovementManager objImprovementManager, XmlNode objXmlOwner)
		{
			// The same Power picked by the user counts towards the limit and stays.
			return RemoveListed(objCharacter, objImprovementManager, objXmlOwner, lstOwned => lstOwned.OrderBy(objPower => objPower.CountTowardsLimit).FirstOrDefault());
		}

		private static List<string> RemoveListed(Character objCharacter, ImprovementManager objImprovementManager, XmlNode objXmlOwner, Func<IEnumerable<CritterPower>, CritterPower> funcChoose)
		{
			List<string> lstRemoved = new List<string>();
			foreach (XmlNode objXmlPower in objXmlOwner.SelectNodes("powers/power"))
			{
				CritterPower objPower = funcChoose(objCharacter.CritterPowers.Where(objOwned => objOwned.Is(objXmlPower.InnerText, objXmlPower.Attributes["select"]?.InnerText ?? "")));
				if (objPower == null)
					continue;
				objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.CritterPower, objPower.InternalId);
				objCharacter.CritterPowers.Remove(objPower);
				lstRemoved.Add(objPower.InternalId);
			}
			return lstRemoved;
		}

		// An empty choice stands for any.
		private bool Is(string strName, string strExtra)
		{
			return Name == strName && (strExtra == "" || Extra == strExtra);
		}

		/// <summary>
		/// Give a character a Critter Power that it does not have yet.
		/// </summary>
		/// <param name="objCharacter">Character to give the Power to.</param>
		/// <param name="strName">Name in critterpowers.xml.</param>
		/// <param name="strExtra">Choice the Power must have, empty if any will do.</param>
		/// <returns>The new Power, null if the character already has it.</returns>
		public static CritterPower AddIfMissing(Character objCharacter, string strName, string strExtra = "")
		{
			if (objCharacter.CritterPowers.Any(objOwned => objOwned.Is(strName, strExtra)))
				return null;

			return Add(objCharacter, strName, strExtra: strExtra);
		}

		/// <summary>
		/// Give a new Cyberzombie the Critter Powers that it does not have yet.
		/// </summary>
		/// <returns>The new Powers.</returns>
		public static List<CritterPower> AddCyberzombiePowers(Character objCharacter)
		{
			return new[] { AddIfMissing(objCharacter, "Dual Natured"), AddIfMissing(objCharacter, "Immunity", "Normal Weapons") }
				.Where(objPower => objPower != null).ToList();
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("critterpower");
			objWriter.WriteElementString("guid", _guiID.ToString());
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("extra", _strExtra);
			objWriter.WriteElementString("category", _strCategory);
			objWriter.WriteElementString("type", _strType);
			objWriter.WriteElementString("action", _strAction);
			objWriter.WriteElementString("range", _strRange);
			objWriter.WriteElementString("duration", _strDuration);
			objWriter.WriteElementString("source", _strSource);
			objWriter.WriteElementString("page", _strPage);
			objWriter.WriteElementString("points", _dblPowerPoints.ToString(GlobalOptions.Instance.CultureInfo));
			objWriter.WriteElementString("counttowardslimit", _blnCountTowardsLimit.ToString());
			if (_nodBonus != null)
				objWriter.WriteRaw("<bonus>" + _nodBonus.InnerXml + "</bonus>");
			else
				objWriter.WriteElementString("bonus", "");
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Critter Power from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_guiID = LoadGuid(objNode);
			_strName = objNode["name"].InnerText;
			_strExtra = objNode["extra"].InnerText;
			_strCategory = objNode["category"].InnerText;
			_strType = objNode["type"].InnerText;
			_strAction = objNode["action"].InnerText;
			_strRange = objNode["range"].InnerText;
			_strDuration = objNode["duration"].InnerText;
			_strSource = objNode["source"].InnerText;
			_strPage = objNode["page"].InnerText;
			try
			{
				_dblPowerPoints = Convert.ToDouble(objNode["points"].InnerText, GlobalOptions.Instance.CultureInfo);
			}
			catch
			{
			}
			try
			{
				_blnCountTowardsLimit = Convert.ToBoolean(objNode["counttowardslimit"].InnerText);
			}
			catch
			{
			}
			_nodBonus = objNode["bonus"];
			try
			{
				_strNotes = objNode["notes"].InnerText;
			}
			catch
			{
			}
		}

		/// <summary>
		/// Print the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Print(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("critterpower");
			PrintHeader(objWriter, DisplayNameShort);
			PrintExtra(objWriter, _strExtra);
			objWriter.WriteTranslated("category", DisplayCategory, _strCategory);
			objWriter.WriteTranslated("type", DisplayType, _strType);
			objWriter.WriteTranslated("action", DisplayAction, _strAction);
			objWriter.WriteTranslated("range", DisplayRange, _strRange);
			objWriter.WriteTranslated("duration", DisplayDuration, _strDuration);
			PrintSource(objWriter);
			PrintBlock(objWriter, _nodBonus);
			PrintNotes(objWriter);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		protected override string SourceId
		{
			get
			{
				return CatalogKey.Of("critterpowers.xml", "powers/power", _strName);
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
				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("critterpowers.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/powers/power[name = \"" + _strName + "\"]");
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
		/// The name of the object as it should be displayed in lists. Name (Extra).
		/// </summary>
		public string DisplayName
		{
			get
			{
				string strReturn = DisplayNameShort;
				if (_strExtra != "")
				{
					LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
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

		/// <summary>
		/// Extra information that should be applied to the name, like a linked Attribute.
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
		/// Page Number.
		/// </summary>
		public override string Page
		{
			get
			{
				string strReturn = _strPage;
				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("critterpowers.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/powers/power[name = \"" + _strName + "\"]");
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

		/// <summary>
		/// Bonus node from the XML file.
		/// </summary>
		public XmlNode Bonus
		{
			get
			{
				return _nodBonus;
			}
			set
			{
				_nodBonus = value;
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
				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("critterpowers.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/categories/category[. = \"" + _strCategory + "\"]");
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
		/// Category.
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
		/// Type.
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
					case "P":
						strReturn = LanguageManager.Instance.GetString("String_SpellTypePhysical");
						break;
					default:
						strReturn = "";
						break;
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Action.
		/// </summary>
		public string Action
		{
			get
			{
				return _strAction;
			}
			set
			{
				_strAction = value;
			}
		}

		/// <summary>
		/// Translated Action.
		/// </summary>
		public string DisplayAction
		{
			get
			{
				string strReturn = "";

				switch (_strAction)
				{
					case "Auto":
						strReturn = LanguageManager.Instance.GetString("String_ActionAutomatic");
						break;
					case "Free":
						strReturn = LanguageManager.Instance.GetString("String_ActionFree");
						break;
					case "Simple":
						strReturn = LanguageManager.Instance.GetString("String_ActionSimple");
						break;
					case "Complex":
						strReturn = LanguageManager.Instance.GetString("String_ActionComplex");
						break;
					case "Special":
						strReturn = LanguageManager.Instance.GetString("String_SpellDurationSpecial");
						break;
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Range.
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
				strReturn = strReturn.Replace("Special", LanguageManager.Instance.GetString("String_SpellDurationSpecial"));
				strReturn = strReturn.Replace("LOS", LanguageManager.Instance.GetString("String_SpellRangeLineOfSight"));
				strReturn = strReturn.Replace("LOI", LanguageManager.Instance.GetString("String_SpellRangeLineOfInfluence"));
				strReturn = strReturn.Replace("T", LanguageManager.Instance.GetString("String_SpellRangeTouch"));
				strReturn = strReturn.Replace("(A)", "(" + LanguageManager.Instance.GetString("String_SpellRangeArea") + ")");
				strReturn = strReturn.Replace("MAG", LanguageManager.Instance.GetString("String_AttributeMAGShort"));

				return strReturn;
			}
		}

		/// <summary>
		/// Duration.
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
					case "Instant":
						strReturn = LanguageManager.Instance.GetString("String_SpellDurationInstantLong");
						break;
					case "Sustained":
						strReturn = LanguageManager.Instance.GetString("String_SpellDurationSustained");
						break;
					case "Always":
						strReturn = LanguageManager.Instance.GetString("String_SpellDurationAlways");
						break;
					case "Special":
						strReturn = LanguageManager.Instance.GetString("String_SpellDurationSpecial");
						break;
					default:
						strReturn = _strDuration;
						break;
				}

				return strReturn;
			}
		}

		/// <summary>
		/// Power Points used by the Critter Power (Free Spirits only).
		/// </summary>
		public double PowerPoints
		{
			get
			{
				return _dblPowerPoints;
			}
			set
			{
				_dblPowerPoints = value;
			}
		}

		/// <summary>
		/// Whether or not the Critter Power counts towards their total number of Critter Powers.
		/// </summary>
		public bool CountTowardsLimit
		{
			get
			{
				return _blnCountTowardsLimit;
			}
			set
			{
				_blnCountTowardsLimit = value;
			}
		}
		#endregion
	}
}