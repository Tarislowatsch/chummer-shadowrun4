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
	/// A Magician's Spirit or Technomancer's Sprite.
	/// </summary>
	public class Spirit
	{
		private string _strName = "";
		private string _strCritterName = "";
		private int _intServicesOwed = 0;
		private SpiritType _objEntityType = SpiritType.Spirit;
		private bool _blnBound = true;
		private int _intForce = 1;
		private string _strFileName = "";
		private string _strRelativeName = "";
		private string _strNotes = "";
		private readonly Character _objCharacter;

		#region Helper Methods
		/// <summary>
		/// Convert a string to a SpiritType.
		/// </summary>
		/// <param name="strValue">String value to convert.</param>
		public SpiritType ConvertToSpiritType(string strValue)
		{
			switch (strValue)
			{
				case "Spirit":
					return SpiritType.Spirit;
				default:
					return SpiritType.Sprite;
			}
		}
		#endregion

		#region Constructor, Save, Load, and Print Methods
		public Spirit(Character objCharacter)
		{
			// Create the GUID for the new Spirit.
			_objCharacter = objCharacter;
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("spirit");
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("crittername", _strCritterName);
			objWriter.WriteElementString("services", _intServicesOwed.ToString());
			objWriter.WriteElementString("force", _intForce.ToString());
			objWriter.WriteElementString("bound", _blnBound.ToString());
			objWriter.WriteElementString("type", _objEntityType.ToString());
			objWriter.WriteElementString("file", _strFileName);
			objWriter.WriteElementString("relative", _strRelativeName);
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Spirit from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_strName = objNode["name"].InnerText;
			try
			{
				_strCritterName = objNode["crittername"].InnerText;
			}
			catch
			{
			}
			_intServicesOwed = Convert.ToInt32(objNode["services"].InnerText);
			try
			{
				_intForce = Convert.ToInt32(objNode["force"].InnerText);
			}
			catch
			{
			}
			try
			{
				_blnBound = Convert.ToBoolean(objNode["bound"].InnerText);
			}
			catch
			{
			}
			_objEntityType = ConvertToSpiritType(objNode["type"].InnerText);
			try
			{
				_strFileName = objNode["file"].InnerText;
			}
			catch
			{
			}
			try
			{
				_strRelativeName = objNode["relative"].InnerText;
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
			// Translate the Critter name if applicable.
			string strName = _strName;
			if (GlobalOptions.Instance.Language != "en-us")
			{
				XmlDocument objXmlDocument = XmlManager.Instance.Load("critters.xml");
				XmlNode objXmlCritterNode = objXmlDocument.SelectSingleNode("/chummer/metatypes/metatype[name = \"" + strName + "\"]");
				if (objXmlCritterNode != null)
				{
					if (objXmlCritterNode["translate"] != null)
						strName = objXmlCritterNode["translate"].InnerText;
				}
			}

			objWriter.WriteStartElement("spirit");
			objWriter.WriteTranslated("name", strName, _strName);
			objWriter.WriteElementString("crittername", _strCritterName);
			objWriter.WriteElementString("services", _intServicesOwed.ToString());
			objWriter.WriteElementString("force", _intForce.ToString());
			objWriter.WriteElementString("bound", _blnBound.ToString());
			objWriter.WriteElementString("type", _objEntityType.ToString());
			if (_objCharacter.Options.PrintNotes)
				objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// The Character object being used by the Spirit.
		/// </summary>
		public Character CharacterObject
		{
			get
			{
				return _objCharacter;
			}
		}

		/// <summary>
		/// Name of the Spirit's Metatype.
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
		/// Name of the Spirit.
		/// </summary>
		public string CritterName
		{
			get
			{
				return _strCritterName;
			}
			set
			{
				_strCritterName = value;
			}
		}

		/// <summary>
		/// Number of Services the Spirit owes.
		/// </summary>
		public int ServicesOwed
		{
			get
			{
				return _intServicesOwed;
			}
			set
			{
				_intServicesOwed = value;
			}
		}

		/// <summary>
		/// The Spirit's Force.
		/// </summary>
		public int Force
		{
			get
			{
				return _intForce;
			}
			set
			{
				_intForce = value;
			}
		}

		/// <summary>
		/// Whether or not the Spirit is Bound.
		/// </summary>
		public bool Bound
		{
			get
			{
				return _blnBound;
			}
			set
			{
				_blnBound = value;
			}
		}

		/// <summary>
		/// The Spirit's type, either Spirit or Sprite.
		/// </summary>
		public SpiritType EntityType
		{
			get
			{
				return _objEntityType;
			}
			set
			{
				_objEntityType = value;
			}
		}

		/// <summary>
		/// Name of the save file for this Spirit/Sprite.
		/// </summary>
		public string FileName
		{
			get
			{
				return _strFileName;
			}
			set
			{
				_strFileName = value;
			}
		}

		/// <summary>
		/// Relative path to the save file.
		/// </summary>
		public string RelativeFileName
		{
			get
			{
				return _strRelativeName;
			}
			set
			{
				_strRelativeName = value;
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