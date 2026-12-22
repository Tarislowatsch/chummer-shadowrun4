using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// A Stacked Focus.
	/// </summary>
	public class StackedFocus
	{
		private Guid _guiID = new Guid();
		private bool _blnBonded = false;
		private Guid _guiGearId = new Guid();
		private List<Gear> _lstGear = new List<Gear>();
		private readonly Character _objCharacter;

		#region Constructor, Create, Save, and Load Methods
		public StackedFocus(Character objCharacter)
		{
			// Create the GUID for the new Focus.
			_guiID = Guid.NewGuid();
			_objCharacter = objCharacter;
		}

		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("stackedfocus");
			objWriter.WriteElementString("guid", _guiID.ToString());
			objWriter.WriteElementString("gearid", _guiGearId.ToString());
			objWriter.WriteElementString("bonded", _blnBonded.ToString());
			objWriter.WriteStartElement("gears");
			foreach (Gear objGear in _lstGear)
				objGear.Save(objWriter);
			objWriter.WriteEndElement();
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Stacked Focus from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			_guiID = Guid.Parse(objNode["guid"].InnerText);
			_guiGearId = Guid.Parse(objNode["gearid"].InnerText);
			_blnBonded = Convert.ToBoolean(objNode["bonded"].InnerText);
			XmlNodeList nodGears = objNode.SelectNodes("gears/gear");
			foreach (XmlNode nodGear in nodGears)
			{
				Gear objGear = new Gear(_objCharacter);
				objGear.Load(nodGear);
				_lstGear.Add(objGear);
			}
		}

		/// <summary>
		/// Print the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Print(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("stackedfocus");
			objWriter.WriteElementString("guid", InternalId);
			objWriter.WriteElementString("gearguid", GearId);
			objWriter.WriteElementString("bonded", _blnBonded.ToString());
			objWriter.WriteElementString("rating", TotalForce.ToString());
			objWriter.WriteStartElement("gears");
			foreach (Gear objGear in _lstGear)
				objGear.Print(objWriter, InternalId);
			objWriter.WriteEndElement();
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// Internal identifier which will be used to identify this Stacked Focus in the Improvement system.
		/// </summary>
		public string InternalId
		{
			get
			{
				return _guiID.ToString();
			}
		}

		/// <summary>
		/// GUID of the linked Gear.
		/// </summary>
		public string GearId
		{
			get
			{
				return _guiGearId.ToString();
			}
			set
			{
				_guiGearId = Guid.Parse(value);
			}
		}

		/// <summary>
		/// Whether or not the Stacked Focus in Bonded.
		/// </summary>
		public bool Bonded
		{
			get
			{
				return _blnBonded;
			}
			set
			{
				_blnBonded = value;
			}
		}

		/// <summary>
		/// The Stacked Focus' total Force.
		/// </summary>
		public int TotalForce
		{
			get
			{
				int intReturn = 0;
				foreach (Gear objGear in _lstGear)
					intReturn += objGear.Rating;

				return intReturn;
			}
		}

		/// <summary>
		/// The cost in Karma to bind this Stacked Focus.
		/// </summary>
		public int BindingCost
		{
			get
			{
				int intCost = 0;
				foreach (Gear objFocus in _lstGear)
					intCost += objFocus.Rating * _objCharacter.Options.KarmaFocus(objFocus.Name);
				return intCost;
			}
		}

		/// <summary>
		/// Stacked Focus Name.
		/// </summary>
		public string Name
		{
			get
			{
				string strReturn = "";
				foreach (Gear objGear in _lstGear)
					strReturn += objGear.DisplayName + ", ";

				// Remove the trailing comma.
				if (strReturn != string.Empty)
					strReturn = strReturn.Substring(0, strReturn.Length - 2);

				return strReturn;
			}
		}

		/// <summary>
		/// List of Gear that make up the Stacked Focus.
		/// </summary>
		public List<Gear> Gear
		{
			get
			{
				return _lstGear;
			}
			set
			{
				_lstGear = value;
			}
		}
		#endregion
	}
}