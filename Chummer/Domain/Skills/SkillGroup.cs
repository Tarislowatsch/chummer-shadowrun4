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
	/// Object that represents a single Skill Group.
	/// </summary>
	public class SkillGroup
	{
		private string _strName = "";
		private int _intRating = 0;
		private int _intRatingMaximum = 6;
		private bool _blnBroken = false;

		#region Save and Load Methods
		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("skillgroup");
			objWriter.WriteElementString("name", _strName);
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteElementString("ratingmax", _intRatingMaximum.ToString());
			objWriter.WriteElementString("broken", _blnBroken.ToString());
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Attribute from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_strName = objNode["name"].InnerText;
			_intRating = Convert.ToInt32(objNode["rating"].InnerText);
			_intRatingMaximum = Convert.ToInt32(objNode["ratingmax"].InnerText);
			try
			{
				_blnBroken = Convert.ToBoolean(objNode["broken"].InnerText);
			}
			catch
			{
			}
		}
		#endregion

		#region Properties
		/// <summary>
		/// Skill Group's name.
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
				string strReturn = _strName;
				// Get the translated name if applicable.
				if (GlobalOptions.Instance.Language != "en-us")
				{
					XmlDocument objXmlDocument = XmlManager.Instance.Load("skills.xml");
					XmlNode objNode = objXmlDocument.SelectSingleNode("/chummer/skillgroups/name[. = \"" + _strName + "\"]");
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
		/// Skill Group's current rating.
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
		/// Skill Group's maximum rating.
		/// </summary>
		public int RatingMaximum
		{
			get
			{
				return _intRatingMaximum;
			}
			set
			{
				_intRatingMaximum = value;
			}
		}

		/// <summary>
		/// Whether or not the Skill Group has been broken through improving an individual Active Skill.
		/// </summary>
		public bool Broken
		{
			get
			{
				return _blnBroken;
			}
			set
			{
				_blnBroken = value;
			}
		}

		/// <summary>
		/// Whether or not the Skill Group has any Technical Active Skills.
		/// </summary>
		public bool HasTechnicalSkills
		{
			get
			{
				return HasSkillType("Technical Active");
			}
		}

		/// <summary>
		/// Whether or not the Skill Group has any Social Active Skills.
		/// </summary>
		public bool HasSocialSkills
		{
			get
			{
				return HasSkillType("Social Active");
			}
		}

		/// <summary>
		/// Whether or not the Skill Group has any Physical Active Skills.
		/// </summary>
		public bool HasPhysicalSkills
		{
			get
			{
				return HasSkillType("Physical Active");
			}
		}

		/// <summary>
		/// Whether or not the Skill Group has any Magical Active Skills.
		/// </summary>
		public bool HasMagicalSkills
		{
			get
			{
				return HasSkillType("Magical Active");
			}
		}

		/// <summary>
		/// Whether or not the Skill Group has any Resonance Active Skills.
		/// </summary>
		public bool HasResonanceSkills
		{
			get
			{
				return HasSkillType("Resonance Active");
			}
		}

		/// <summary>
		/// Whether or not the Skill Group has any Combat Active Skills.
		/// </summary>
		public bool HasCombatSkills
		{
			get
			{
				return HasSkillType("Combat Active");
			}
		}

		/// <summary>
		/// Whether or not the Skill Group has any Vehicle Active Skills.
		/// </summary>
		public bool HasVehicleSkills
		{
			get
			{
				return HasSkillType("Vehicle Active");
			}
		}

		/// <summary>
		/// Whether or not the Skill Group contains a particular Skill Type.
		/// </summary>
		/// <param name="strType">Skill Type to check for.</param>
		private bool HasSkillType(string strType)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load("skills.xml");

			if (objXmlDocument.SelectNodes("/chummer/skills/skill[skillgroup = \"" + _strName + "\" and category = \"" + strType + "\"]").Count > 0)
				return true;
			else
				return false;
		}
		#endregion
	}
}