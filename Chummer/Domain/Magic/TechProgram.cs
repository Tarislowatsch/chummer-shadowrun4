using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Xml;
using System.Xml.XPath;
using static Chummer.CritterFormula;

namespace Chummer
{
	/// <summary>
	/// A Technoamncer Program or Complex Form.
	/// </summary>
	public class TechProgram : CatalogEntity
	{
		private string _strCategory = "";
		private int _intRating = 1;
		private int _intMaxRating = 0;
		private string _strCapacity = "";
		private string _strSkill = "";
		private string _strExtra = "";
		private List<string> _lstTags = new List<string>();
		private List<TechProgramOption> _lstOptions = new List<TechProgramOption>();

		#region Constructor, Create, Save, Load, and Print Methods
		public TechProgram(Character objCharacter) : base(objCharacter)
		{
		}

		/// Create a Complex Form from an XmlNode.
		/// <param name="objXmlProgramNode">XmlNode to create the object from.</param>
		/// <param name="objCharacter">Character the Gear is being added to.</param>
		/// <param name="strForcedValue">Value to forcefully select for any ImprovementManager prompts.</param>
		public void Create(XmlNode objXmlProgramNode, Character objCharacter, string strForcedValue = "")
		{
			_strName = objXmlProgramNode["name"].InnerText;
			_strCategory = objXmlProgramNode["category"].InnerText;
			_strSource = objXmlProgramNode["source"].InnerText;
			_strPage = objXmlProgramNode["page"].InnerText;
			_strCapacity = objXmlProgramNode["capacity"].InnerText;
			_strSkill = objXmlProgramNode["skill"].InnerText;

			if (objXmlProgramNode["maxrating"].InnerText != "")
				_intMaxRating = Convert.ToInt32(objXmlProgramNode["maxrating"].InnerText);

			if (objXmlProgramNode.InnerXml.Contains("<tags>"))
			{
				foreach (XmlNode objXmlTag in objXmlProgramNode.SelectNodes("tags/tag"))
					_lstTags.Add(objXmlTag.InnerText);
			}

			ImprovementManager objImprovementManager = new ImprovementManager(objCharacter);
			objImprovementManager.ForcedValue = strForcedValue;

			if (objXmlProgramNode["bonus"] != null)
			{
				if (!objImprovementManager.CreateImprovements(Improvement.ImprovementSource.ComplexForm, _guiID.ToString(), objXmlProgramNode["bonus"], false, 1, DisplayNameShort))
				{
					_guiID = Guid.Empty;
					return;
				}
				if (objImprovementManager.SelectedValue != "")
				{
					_strExtra = objImprovementManager.SelectedValue;
				}
			}
		}

		/// <summary>
		/// Give a Critter the Complex Forms that it comes with.
		/// </summary>
		/// <param name="objCharacter">Character to give the Complex Forms to.</param>
		/// <param name="objXmlCritter">XmlNode that lists the Complex Forms.</param>
		/// <param name="intForce">Force of the Critter.</param>
		public static void AddGranted(Character objCharacter, XmlNode objXmlCritter, int intForce)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load("programs.xml");
			foreach (XmlNode objXmlComplexForm in objXmlCritter.SelectNodes("complexforms/complexform"))
			{
				XmlNode objXmlProgram = objXmlDocument.SelectSingleNode("/chummer/programs/program[name = \"" + objXmlComplexForm.InnerText + "\"]");
				TechProgram objProgram = new TechProgram(objCharacter);
				objProgram.Create(objXmlProgram, objCharacter, objXmlComplexForm.Attributes["select"]?.InnerText ?? "");
				objProgram.KeepWithoutChoice();
				objProgram.Rating = 0;
				if (objXmlComplexForm.Attributes["rating"] != null)
					objProgram.Rating = Convert.ToInt32(ExpressionToString(objXmlComplexForm.Attributes["rating"].InnerText, intForce, 0));
				objProgram.KeepWithinMaximum();
				objCharacter.TechPrograms.Add(objProgram);

				// Add the Program Option if applicable.
				if (objXmlComplexForm.Attributes["option"] != null)
				{
					XmlNode objXmlOption = objXmlDocument.SelectSingleNode("/chummer/options/option[name = \"" + objXmlComplexForm.Attributes["option"].InnerText + "\"]");
					TechProgramOption objOption = new TechProgramOption(objCharacter);
					objOption.Create(objXmlOption, objCharacter, objXmlComplexForm.Attributes["optionselect"]?.InnerText ?? "");
					objOption.KeepWithoutChoice();
					objOption.Rating = 0;
					if (objXmlComplexForm.Attributes["optionrating"] != null)
						objOption.Rating = Convert.ToInt32(ExpressionToString(objXmlComplexForm.Attributes["optionrating"].InnerText, intForce, 0));
					objProgram.Options.Add(objOption);
				}
			}
		}

		/// <summary>
		/// Lower the Rating to the maximum of this Complex Form. Resonance does not matter here.
		/// </summary>
		public void KeepWithinMaximum()
		{
			if (_intMaxRating > 0)
				Rating = Math.Min(Rating, _intMaxRating);
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("techprogram");
			objWriter.WriteElementString("guid", _guiID.ToString());
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("category", _strCategory);
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteElementString("maxrating", _intMaxRating.ToString());
			objWriter.WriteElementString("capacity", _strCapacity);
			objWriter.WriteElementString("extra", _strExtra);
			objWriter.WriteElementString("skill", _strSkill);
			if (_lstTags.Count > 0)
			{
				objWriter.WriteStartElement("tags");
				foreach (string strTag in _lstTags)
					objWriter.WriteElementString("tag", strTag);
				objWriter.WriteEndElement();
			}
			if (_lstOptions.Count > 0)
			{
				objWriter.WriteStartElement("programoptions");
				foreach (TechProgramOption objOption in _lstOptions)
					objOption.Save(objWriter);
				objWriter.WriteEndElement();
			}
			objWriter.WriteElementString("source", _strSource);
			objWriter.WriteElementString("page", _strPage);
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Complex Form from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			try
			{
				_guiID = LoadGuid(objNode);
			}
			catch
			{
			}
			_strName = objNode["name"].InnerText;
			try
			{
				_strCategory = objNode["category"].InnerText;
			}
			catch
			{
			}
			_intRating = Convert.ToInt32(objNode["rating"].InnerText);
			try
			{
				_intMaxRating = Convert.ToInt32(objNode["maxrating"].InnerText);
			}
			catch
			{
			}
			try
			{
				_strCapacity = objNode["capacity"].InnerText;
			}
			catch
			{
			}
			if (objNode["tags"] != null)
			{
				foreach (XmlNode objXmlTag in objNode.SelectNodes("tags/tag"))
					_lstTags.Add(objXmlTag.InnerText);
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
				_strSkill = objNode["skill"].InnerText;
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
				if (objNode["programoptions"] != null)
				{
					foreach (XmlNode objXmlOption in objNode.SelectNodes("programoptions/programoption"))
					{
						TechProgramOption objOption = new TechProgramOption(_objCharacter);
						objOption.Load(objXmlOption);
						_lstOptions.Add(objOption);
					}
				}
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
		}

		/// <summary>
		/// Print the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Print(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("techprogram");
			PrintHeader(objWriter, DisplayNameShort);
			objWriter.WriteTranslated("category", DisplayCategory, _strCategory);
			if (!_objCharacter.Options.AlternateComplexFormCost)
				objWriter.WriteElementString("rating", _intRating.ToString());
			else
				objWriter.WriteElementString("rating", "0");
			PrintExtra(objWriter, _strExtra);
			objWriter.WriteTranslated("skill", DisplaySkill, _strSkill);
			PrintSource(objWriter);
			objWriter.WriteStartElement("programoptions");
			foreach (TechProgramOption objOption in _lstOptions)
				objOption.Print(objWriter, InternalId);
			objWriter.WriteEndElement();
			PrintNotes(objWriter);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		protected override string SourceId
		{
			get
			{
				return CatalogKey.Of("programs.xml", "programs/program", _strName);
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
					XmlDocument objXmlDocument = XmlManager.Instance.Load("programs.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/programs/program[name = \"" + _strName + "\"]");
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

				if (_intRating > 0 && !_objCharacter.Options.AlternateComplexFormCost)
					strReturn += " (" + LanguageManager.Instance.GetString("String_Rating") + " " + _intRating.ToString() + ")";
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
					XmlDocument objXmlDocument = XmlManager.Instance.Load("programs.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/categories/categories[. = \"" + _strCategory + "\"]");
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
		/// Complex Form's Category.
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
		/// The Complex Form's Rating.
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
		/// The Complex Form's Maximum Rating.
		/// </summary>
		public int MaxRating
		{
			get
			{
				return _intMaxRating;
			}
			set
			{
				_intMaxRating = value;
			}
		}

		/// <summary>
		/// The Complex Form's Tags including any added by Options.
		/// </summary>
		public List<string> Tags
		{
			get
			{
				List<string> lstTags = _lstTags;
				// Add in any Tags from Options.
				foreach (TechProgramOption objOption in _lstOptions)
				{
					foreach (string strTag in objOption.Tags)
						lstTags.Add(strTag);
				}

				return lstTags;
			}
		}

		/// <summary>
		/// The TechProgramOptions attached to the Complex Form.
		/// </summary>
		public List<TechProgramOption> Options
		{
			get
			{
				return _lstOptions;
			}
		}

		/// <summary>
		/// The Complex Form's Capacity for Options.
		/// </summary>
		public string Capacity
		{
			get
			{
				return _strCapacity;
			}
			set
			{
				_strCapacity = value;
			}
		}

		/// <summary>
		/// Capacity Remaining.
		/// </summary>
		public int CapacityRemaining
		{
			get
			{
				return CalculatedCapacity - _lstOptions.Count;
			}
		}
		
		/// <summary>
		/// Sourcebook Page Number.
		/// </summary>
		public override string Page
		{
			get
			{
				string strReturn = _strPage;
				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("programs.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/programs/program[name = \"" + _strName + "\"]");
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
		/// Common Skill.
		/// </summary>
		public string Skill
		{
			get
			{
				return _strSkill;
			}
			set
			{
				_strSkill = value;
			}
		}

		/// <summary>
		/// Translated Common Skill.
		/// </summary>
		public string DisplaySkill
		{
			get
			{
				string strReturn = "";

				if (_strSkill == "None")
					strReturn = LanguageManager.Instance.GetString("String_None");
				else if (_strSkill == "Varies")
					strReturn = LanguageManager.Instance.GetString("String_Varies");
				else if (_strSkill == "System")
					strReturn = LanguageManager.Instance.GetString("String_System");
				else if (_strSkill == "Response")
					strReturn = LanguageManager.Instance.GetString("String_Response");
				else if (_strSkill == "Firewall")
					strReturn = LanguageManager.Instance.GetString("String_Firewall");
				else if (_strSkill == "Signal")
					strReturn = LanguageManager.Instance.GetString("String_Signal");
				else
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("skills.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/skills/skill[name = \"" + _strSkill + "\"]");
					if (objNode["translate"] != null)
						strReturn = objNode["translate"].InnerText;
					else
						strReturn = _strSkill;
				}

				return strReturn;
			}
		}

		#endregion

		#region Complex Properties
		/// <summary>
		/// Caculated Capacity of the Complex Form.
		/// </summary>
		public int CalculatedCapacity
		{
			get
			{
				if (_strCapacity.Contains("Rating"))
				{
					// If the Capaicty is determined by the Rating, evaluate the expression.
					XmlDocument objXmlDocument = new XmlDocument();
					XPathNavigator nav = objXmlDocument.CreateNavigator();

					// XPathExpression cannot evaluate while there are square brackets, so remove them if necessary.
					bool blnSquareBrackets = _strCapacity.Contains('[');
					string strCapacity = _strCapacity;
					if (blnSquareBrackets)
						strCapacity = strCapacity.Substring(1, strCapacity.Length - 2);
					strCapacity = strCapacity.Replace("/", " div ");
					XPathExpression xprCapacity = nav.Compile(strCapacity.Replace("Rating", _intRating.ToString()));

					int intReturn = Convert.ToInt32(Math.Ceiling(Convert.ToDouble(Convert.ToString(nav.Evaluate(xprCapacity), GlobalOptions.Instance.CultureInfo), GlobalOptions.Instance.CultureInfo)));

					return intReturn;
				}
				else
				{
					// Just a straight Capacity, so return the value.
					return Convert.ToInt32(_strCapacity);
				}
			}
		}
		#endregion
	}
}