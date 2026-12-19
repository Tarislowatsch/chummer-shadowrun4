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
	/// A Martial Art.
	/// </summary>
	public class MartialArt
	{
		private string _strName = "";
		private string _strSource = "";
		private string _strPage = "";
		private int _intRating = 1;
		private List<MartialArtAdvantage> _lstAdvantages = new List<MartialArtAdvantage>();
		private string _strNotes = "";
		private Character _objCharacter;

		#region Create, Save, Load, and Print Methods
		public MartialArt(Character objCharacter)
		{
			_objCharacter = objCharacter;
		}

		/// Create a Martial Art from an XmlNode and return the TreeNodes for it.
		/// <param name="objXmlArtNode">XmlNode to create the object from.</param>
		/// <param name="objNode">TreeNode to populate a TreeView.</param>
		/// <param name="objCharacter">Character the Martial Art is being added to.</param>
		public void Create(XmlNode objXmlArtNode, TreeNode objNode, Character objCharacter)
		{
			_objCharacter = objCharacter;
			_strName = objXmlArtNode["name"].InnerText;
			_strSource = objXmlArtNode["source"].InnerText;
			_strPage = objXmlArtNode["page"].InnerText;

			objNode.Text = DisplayName;
			objNode.Tag = _strName;
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("martialart");
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("source", _strSource);
			objWriter.WriteElementString("page", _strPage);
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteStartElement("martialartadvantages");
			foreach (MartialArtAdvantage objAdvantage in _lstAdvantages)
			{
				objAdvantage.Save(objWriter);
			}
			objWriter.WriteEndElement();
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Martial Art from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_strName = objNode["name"].InnerText;
			_strSource = objNode["source"].InnerText;
			_strPage = objNode["page"].InnerText;
			_intRating = Convert.ToInt32(objNode["rating"].InnerText);

			if (objNode.InnerXml.Contains("martialartadvantages"))
			{
				XmlNodeList nodAdvantages = objNode.SelectNodes("martialartadvantages/martialartadvantage");
				foreach (XmlNode nodAdvantage in nodAdvantages)
				{
					MartialArtAdvantage objAdvantage = new MartialArtAdvantage(_objCharacter);
					objAdvantage.Load(nodAdvantage, _strName);
					_lstAdvantages.Add(objAdvantage);
				}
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
			objWriter.WriteStartElement("martialart");
			objWriter.WriteElementString("sourceid", CatalogKey.Of("martialarts.xml", "martialarts/martialart", _strName));
			objWriter.WriteTranslated("name", DisplayNameShort, _strName);
			objWriter.WriteTranslated("source", _objCharacter.Options.LanguageBookShort(_strSource), _strSource);
			objWriter.WriteTranslated("page", Page, _strPage);
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteStartElement("martialartadvantages");
			foreach (MartialArtAdvantage objAdvantage in _lstAdvantages)
			{
				objAdvantage.Print(objWriter);
			}
			objWriter.WriteEndElement();
			if (_objCharacter.Options.PrintNotes)
				objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// Name.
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
					XmlDocument objXmlDocument = XmlManager.Instance.Load("martialarts.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/martialarts/martialart[name = \"" + _strName + "\"]");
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

				return strReturn;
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
					XmlDocument objXmlDocument = XmlManager.Instance.Load("martialarts.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/martialarts/martialart[name = \"" + _strName + "\"]");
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
		/// Rating.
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
		/// Selected Martial Arts Advantages.
		/// </summary>
		public List<MartialArtAdvantage> Advantages
		{
			get
			{
				return _lstAdvantages;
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
		#endregion
	}
}