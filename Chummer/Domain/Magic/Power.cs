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
	/// An Adept Power.
	/// </summary>
	public class Power
	{
		private Guid _guiID = new Guid();
		private string _strName = "";
		private string _strExtra = "";
		private string _strSource = "";
		private string _strPage = "";
		private decimal _decPointsPerLevel = 0;
		private decimal _intRating = 1;
		private bool _blnLevelsEnabled = false;
		private int _intMaxLevel = 0;
		private bool _blnDiscountedAdeptWay = false;
		private bool _blnDiscountedGeas = false;
		private XmlNode _nodBonus;
		private string _strNotes = "";
		private bool _blnDoubleCost = true;

		private readonly Character _objCharacter;

		#region Constructor, Create, Save, Load, and Print Methods
		public Power(Character objCharacter)
		{
			// Create the GUID for the new Power.
			_guiID = Guid.NewGuid();
			_objCharacter = objCharacter;
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("power");
			objWriter.WriteElementString("guid", _guiID.ToString());
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("extra", _strExtra);
			objWriter.WriteElementString("pointsperlevel", _decPointsPerLevel.ToString(GlobalOptions.Instance.CultureInfo));
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteElementString("levels", _blnLevelsEnabled.ToString());
			objWriter.WriteElementString("maxlevel", _intMaxLevel.ToString());
			objWriter.WriteElementString("discounted", _blnDiscountedAdeptWay.ToString());
			objWriter.WriteElementString("discountedgeas", _blnDiscountedGeas.ToString());
			objWriter.WriteElementString("source", _strSource);
			objWriter.WriteElementString("page", _strPage);
			objWriter.WriteElementString("doublecost", _blnDoubleCost.ToString());
			if (_nodBonus != null)
				objWriter.WriteRaw("<bonus>" + _nodBonus.InnerXml + "</bonus>");
			else
				objWriter.WriteElementString("bonus", "");
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Power from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_guiID = Guid.Parse(objNode["guid"].InnerText);
			_strName = objNode["name"].InnerText;
			_strExtra = objNode["extra"].InnerText;
			_decPointsPerLevel = Convert.ToDecimal(objNode["pointsperlevel"].InnerText, GlobalOptions.Instance.CultureInfo);
			_intRating = Convert.ToInt32(objNode["rating"].InnerText);
			_blnLevelsEnabled = Convert.ToBoolean(objNode["levels"].InnerText);
			_intMaxLevel = Convert.ToInt32(objNode["maxlevel"].InnerText);
			try
			{
				_blnDiscountedAdeptWay = Convert.ToBoolean(objNode["discounted"].InnerText);
			}
			catch
			{
			}
			try
			{
				_blnDiscountedGeas = Convert.ToBoolean(objNode["discountedgeas"].InnerText);
			}
			catch
			{
			}
			try
			{
				_strSource = objNode["source"].InnerText;
			}
			catch
			{
			}
			try
			{
				_strPage = objNode["page"].InnerText;
			}
			catch
			{
			}
			try
			{
				_blnDoubleCost = Convert.ToBoolean(objNode["doublecost"].InnerText);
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
			objWriter.WriteStartElement("power");
			objWriter.WriteElementString("name", DisplayNameShort);
			objWriter.WriteElementString("extra", LanguageManager.Instance.TranslateExtra(_strExtra));
			objWriter.WriteElementString("pointsperlevel", _decPointsPerLevel.ToString());
			if (_blnLevelsEnabled)
				objWriter.WriteElementString("rating", _intRating.ToString());
			else
				objWriter.WriteElementString("rating", "0");
			objWriter.WriteElementString("totalpoints", PowerPoints.ToString());
			objWriter.WriteElementString("source", _objCharacter.Options.LanguageBookShort(_strSource));
			objWriter.WriteElementString("page", Page);
			if (_objCharacter.Options.PrintNotes)
				objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// The Character object being used by the Power.
		/// </summary>
		public Character CharacterObject
		{
			get
			{
				return _objCharacter;
			}
		}

		/// <summary>
		/// Internal identifier which will be used to identify this Power in the Improvement system.
		/// </summary>
		public string InternalId
		{
			get
			{
				return _guiID.ToString();
			}
		}

		/// <summary>
		/// Power's name.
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
					XmlDocument objXmlDocument = XmlManager.Instance.Load("powers.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/powers/power[name = \"" + _strName + "\"]");
					if (objNode["translate"] != null)
						strReturn = objNode["translate"].InnerText;
				}

				return strReturn;
			}
		}

		/// <summary>
		/// The full name of the Power (Name + any Extra text).
		/// </summary>
		public string FullName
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
		/// Power Point cost per level of the Power.
		/// </summary>
		public decimal PointsPerLevel
		{
			get
			{
				return _decPointsPerLevel;
			}
			set
			{
				_decPointsPerLevel = value;
			}
		}

		/// <summary>
		/// Calculated Power Point cost per level of the Power (including discounts).
		/// </summary>
		public decimal CalculatedPointsPerLevel
		{
			get
			{
				return _decPointsPerLevel * Discount;
			}
		}

		/// <summary>
		/// Calculate the discount that is applied to the Power.
		/// </summary>
		private decimal Discount
		{
			get
			{
				if (!_blnDiscountedAdeptWay && !_blnDiscountedGeas)
					return 1.0m;
				else
				{
					decimal decMultiplier = 1.0m;
					if (_blnDiscountedAdeptWay)
						decMultiplier -= 0.25m;
					if (_blnDiscountedGeas)
						decMultiplier -= 0.25m;
					return decMultiplier;
				}
			}
		}

		/// <summary>
		/// The current Rating of the Power.
		/// </summary>
		public decimal Rating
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
		/// Total number of Power Points the Power costs.
		/// </summary>
		public decimal PowerPoints
		{
			get
			{
				decimal decReturn = _intRating * PointsPerLevel;
				decReturn *= Discount;

				// Look at the Improvements created by the Power and determine if it has taken an Attribute above its Metatype Maximum.
				if (_blnDoubleCost)
				{
					foreach (Improvement objImprovement in _objCharacter.Improvements)
					{
						if (objImprovement.SourceName == InternalId && objImprovement.ImproveType == Improvement.ImprovementType.Attribute && objImprovement.Enabled)
						{
							Attribute objAttribute = _objCharacter.GetAttribute(objImprovement.ImprovedName);
							if (objAttribute.Value + objAttribute.AttributeValueModifiers > objAttribute.MetatypeMaximum + objAttribute.MaximumModifiers)
							{
								// Use the lower of the difference between Augmented Maximum and the Power's Rating.
								int intDiff = (objAttribute.Value + objAttribute.AttributeValueModifiers) - (objAttribute.MetatypeMaximum + objAttribute.MaximumModifiers);
								intDiff = Math.Min(intDiff, Convert.ToInt32(_intRating));

								// Double the number of Power Points used to make up this difference.
								decReturn += CalculatedPointsPerLevel * intDiff;
							}
						}
					}
				}

				return decReturn;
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
				string strReturn = _strPage;

				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("powers.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/powers/power[name = \"" + _strName + "\"]");
					if (objNode["altpage"] != null)
						strReturn = objNode["altpage"].InnerText;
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
		/// Whether or not Levels enabled for the Power.
		/// </summary>
		public bool LevelsEnabled
		{
			get
			{
				return _blnLevelsEnabled;
			}
			set
			{
				_blnLevelsEnabled = value;
			}
		}

		/// <summary>
		/// Maximum Level for the Power.
		/// </summary>
		public int MaxLevels
		{
			get
			{
				return _intMaxLevel;
			}
			set
			{
				_intMaxLevel = value;
			}
		}

		/// <summary>
		/// Whether or not the Power Cost is discounted by 25% from Adept Way.
		/// </summary>
		public bool DiscountedAdeptWay
		{
			get
			{
				return _blnDiscountedAdeptWay;
			}
			set
			{
				_blnDiscountedAdeptWay = value;
			}
		}

		/// <summary>
		/// Whether or not the Power Cost is discounted by 25% from Geas.
		/// </summary>
		public bool DiscountedGeas
		{
			get
			{
				return _blnDiscountedGeas;
			}
			set
			{
				_blnDiscountedGeas = value;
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
		/// Whether or not the Power Point cost is doubled when an Attribute exceeds its Metatype Maximum.
		/// </summary>
		public bool DoubleCost
		{
			get
			{
				return _blnDoubleCost;
			}
			set
			{
				_blnDoubleCost = value;
			}
		}

		/// <summary>
		/// The number of Power Points that have been doubled because of exceeding the Metatype's Maximum Attribute values.
		/// </summary>
		public int DoubledPoints
		{
			get
			{
				decimal decReturn = _intRating * PointsPerLevel;
				decReturn *= Discount;
				int intDoubledPoints = 0;

				// Look at the Improvements created by the Power and determine if it has taken an Attribute above its Metatype Maximum.
				if (_blnDoubleCost)
				{
					foreach (Improvement objImprovement in _objCharacter.Improvements)
					{
						if (objImprovement.SourceName == InternalId && objImprovement.ImproveType == Improvement.ImprovementType.Attribute && objImprovement.Enabled)
						{
							Attribute objAttribute = _objCharacter.GetAttribute(objImprovement.ImprovedName);
							if (objAttribute.Value + objAttribute.AttributeValueModifiers > objAttribute.MetatypeMaximum + objAttribute.MaximumModifiers)
							{
								// Use the lower of the difference between Augmented Maximum and the Power's Rating.
								int intDiff = (objAttribute.Value + objAttribute.AttributeValueModifiers) - (objAttribute.MetatypeMaximum + objAttribute.MaximumModifiers);
								intDiff = Math.Min(intDiff, Convert.ToInt32(_intRating));

								// Double the number of Power Points used to make up this difference.
								decReturn += CalculatedPointsPerLevel * intDiff;
								intDoubledPoints = intDiff;
							}
						}
					}
				}

				return intDoubledPoints;
			}
		}
		#endregion
	}
}