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
	/// A Technomancer Complex Form Option.
	/// </summary>
	public class TechProgramOption : CatalogEntity
	{
		private int _intRating = 0;
		private int _intMaxRating = 6;
		private string _strExtra = "";
		private List<string> _lstTags = new List<string>();

		#region Constructor, Create, Save, Load, and Print Methods
		public TechProgramOption(Character objCharacter) : base(objCharacter)
		{
		}

		/// Create a Complex Form from an XmlNode.
		/// <param name="objXmlOptionNode">XmlNode to create the object from.</param>
		/// <param name="objCharacter">Character the Gear is being added to.</param>
		/// <param name="objNode">TreeNode to populate a TreeView.</param>
		/// <param name="strForcedValue">Value to forcefully select for any ImprovementManager prompts.</param>
		public void Create(XmlNode objXmlOptionNode, Character objCharacter, TreeNode objNode, string strForcedValue = "")
		{
			_strName = objXmlOptionNode["name"].InnerText;
			_strSource = objXmlOptionNode["source"].InnerText;
			_strPage = objXmlOptionNode["page"].InnerText;

			if (objXmlOptionNode["maxrating"].InnerText != "")
				_intMaxRating = Convert.ToInt32(objXmlOptionNode["maxrating"].InnerText);

			if (_intMaxRating > 0)
				_intRating = 1;

			if (objXmlOptionNode.InnerXml.Contains("<tags>"))
			{
				foreach (XmlNode objXmlTag in objXmlOptionNode.SelectNodes("tags/tag"))
					_lstTags.Add(objXmlTag.InnerText);
			}

			ImprovementManager objImprovementManager = new ImprovementManager(objCharacter);
			objImprovementManager.ForcedValue = strForcedValue;

			if (objXmlOptionNode["bonus"] != null)
			{
				if (!objImprovementManager.CreateImprovements(Improvement.ImprovementSource.ComplexForm, _guiID.ToString(), objXmlOptionNode["bonus"], false, 1, DisplayNameShort))
				{
					_guiID = Guid.Empty;
					return;
				}
				if (objImprovementManager.SelectedValue != "")
				{
					_strExtra = objImprovementManager.SelectedValue;
				}
			}

			objNode.Text = DisplayName;
			if (_strExtra != "")
				objNode.Text += " (" + _strExtra + ")";
			objNode.Tag = _guiID.ToString();
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("programoption");
			objWriter.WriteElementString("guid", _guiID.ToString());
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteElementString("maxrating", _intMaxRating.ToString());
			objWriter.WriteElementString("extra", _strExtra);
			if (_lstTags.Count > 0)
			{
				objWriter.WriteStartElement("tags");
				foreach (string strTag in _lstTags)
					objWriter.WriteElementString("tag", strTag);
				objWriter.WriteEndElement();
			}
			objWriter.WriteElementString("source", _strSource);
			objWriter.WriteElementString("page", _strPage);
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Complex Form Option from the XmlNode.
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
			_intRating = Convert.ToInt32(objNode["rating"].InnerText);
			try
			{
				_intMaxRating = Convert.ToInt32(objNode["maxrating"].InnerText);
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
		/// <param name="strParentGuid">InternalId of the object it is in, empty for none.</param>
		public void Print(XmlTextWriter objWriter, string strParentGuid)
		{
			objWriter.WriteStartElement("programoption");
			PrintHeader(objWriter, DisplayNameShort, strParentGuid);
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteElementString("extra", LanguageManager.Instance.TranslateExtra(_strExtra));
			PrintSource(objWriter);
			PrintNotes(objWriter);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		protected override string SourceId
		{
			get
			{
				return CatalogKey.Of("programs.xml", "options/option", _strName);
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
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/options/option[name = \"" + _strName + "\"]");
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

				if (_intRating > 0)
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
		/// The Complex Form Option's Rating.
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
		/// The Complex Form Option's Maximum Rating.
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
		/// The Complex Form Option's Tags.
		/// </summary>
		public List<string> Tags
		{
			get
			{
				return _lstTags;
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
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/options/option[name = \"" + _strName + "\"]");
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

		#endregion
	}
}