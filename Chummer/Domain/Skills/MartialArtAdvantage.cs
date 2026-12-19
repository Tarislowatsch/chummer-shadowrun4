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
	/// A Martial Arts Advantage.
	/// </summary>
	public class MartialArtAdvantage
	{
		private Guid _guiID = new Guid();
		private string _strName = "";
		// Not saved: Create reads it from the data, MartialArt.Load passes its own name.
		private string _strMartialArt = "";
		private string _strNotes = "";
		private Character _objCharacter;

		#region Constructor, Create, Save, Load, and Print Methods
		public MartialArtAdvantage(Character objCharacter)
		{
			// Create the GUID for the new Martial Art Advantage.
			_guiID = Guid.NewGuid();
			_objCharacter = objCharacter;
		}

		/// Create a Martial Art Advantage from an XmlNode and return the TreeNodes for it.
		/// <param name="objXmlAdvantageNode">XmlNode to create the object from.</param>
		/// <param name="objCharacter">Character the Gear is being added to.</param>
		/// <param name="objNode">TreeNode to populate a TreeView.</param>
		public void Create(XmlNode objXmlAdvantageNode, Character objCharacter, TreeNode objNode)
		{
			_strName = objXmlAdvantageNode["name"].InnerText;
			_strMartialArt = objXmlAdvantageNode.ParentNode.ParentNode["name"].InnerText;

			if (objXmlAdvantageNode["bonus"] != null)
			{
				ImprovementManager objImprovementManager = new ImprovementManager(objCharacter);
				if (!objImprovementManager.CreateImprovements(Improvement.ImprovementSource.MartialArtAdvantage, _guiID.ToString(), objXmlAdvantageNode["bonus"], false, 1, DisplayNameShort))
				{
					_guiID = Guid.Empty;
					return;
				}
			}

			objNode.Text = DisplayName;
			objNode.Tag = _guiID.ToString();
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("martialartadvantage");
			objWriter.WriteElementString("guid", _guiID.ToString());
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Martial Art Advantage from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		/// <param name="strMartialArt">Name of the Martial Art the Advantage belongs to.</param>
		public void Load(XmlNode objNode, string strMartialArt)
		{
			_guiID = Guid.Parse(objNode["guid"].InnerText);
			_strName = objNode["name"].InnerText;
			_strMartialArt = strMartialArt;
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
			objWriter.WriteStartElement("martialartadvantage");
			objWriter.WriteElementString("guid", InternalId);
			objWriter.WriteElementString("sourceid", CatalogKey.Of("martialarts.xml",
				"martialarts/martialart[name = " + XPathLiteral.Of(_strMartialArt) + "]/advantages/advantage", _strName));
			objWriter.WriteTranslated("name", DisplayNameShort, _strName);
			if (_objCharacter.Options.PrintNotes)
				objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// Internal identifier which will be used to identify this Martial Art Advantage in the Improvement system.
		/// </summary>
		public string InternalId
		{
			get
			{
				return _guiID.ToString();
			}
		}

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
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/martialarts/martialart[name = " + XPathLiteral.Of(_strMartialArt) + "]/advantages/advantage[name = " + XPathLiteral.Of(_strName) + "]");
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
		#endregion
	}
}