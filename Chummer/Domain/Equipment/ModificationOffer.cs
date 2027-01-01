using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The modifications and accessories a character can choose from for an armor, a weapon or a vehicle.
	/// </summary>
	public static class ModificationOffer
	{
		// - Response and Signal exceed the vehicle's own by this much at most
		// - Modular Electronics lifts the limit to the highest rating there is
		private const int DeviceSteps = 2;
		private const int HighestDevice = 10;

		/// <summary>
		/// Entries of the mods in armor.xml.
		/// </summary>
		/// <param name="strCategories">Comma-separated categories the armor takes besides the general ones.</param>
		public static IEnumerable<XmlNode> ArmorMods(Character objCharacter, string strCategories)
		{
			string[] astrCategories = strCategories.Split(',');
			return Entries("armor.xml", "/chummer/mods/mod", objCharacter, objXmlMod => objXmlMod["category"].InnerText == "General"
				|| astrCategories.Contains(objXmlMod["category"].InnerText));
		}

		/// <summary>
		/// Entries of the accessories in weapons.xml.
		/// </summary>
		/// <param name="strMounts">Free mounts of the weapon, separated by a slash.</param>
		public static IEnumerable<XmlNode> Accessories(Character objCharacter, string strMounts)
		{
			string[] astrMounts = strMounts.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
			return Entries("weapons.xml", "/chummer/accessories/accessory", objCharacter, objXmlAccessory => objXmlAccessory["mount"] != null
				&& (objXmlAccessory["mount"].InnerText == "" || astrMounts.Any(objXmlAccessory["mount"].InnerText.Contains)));
		}

		/// <summary>
		/// Entries of the mods in weapons.xml.
		/// </summary>
		public static IEnumerable<XmlNode> WeaponMods(Character objCharacter)
		{
			return Entries("weapons.xml", "/chummer/mods/mod", objCharacter, IsOnSale);
		}

		/// <summary>
		/// Entries of the mods in vehicles.xml. Of those for the device only the ones that improve it.
		/// </summary>
		public static IEnumerable<XmlNode> VehicleMods(Character objCharacter, int intDeviceRating, bool blnModularElectronics)
		{
			int intHighest = blnModularElectronics ? HighestDevice : intDeviceRating + DeviceSteps;
			return Entries("vehicles.xml", "/chummer/mods/mod", objCharacter, objXmlMod => IsOnSale(objXmlMod)
				&& IsBetween(objXmlMod["response"], intDeviceRating, intHighest)
				&& IsBetween(objXmlMod["signal"], intDeviceRating, intHighest)
				&& IsBetween(objXmlMod["system"], intDeviceRating, int.MaxValue)
				&& IsBetween(objXmlMod["firewall"], intDeviceRating, int.MaxValue));
		}

		private static IEnumerable<XmlNode> Entries(string strFileName, string strXPath, Character objCharacter, Func<XmlNode, bool> funcFits)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load(strFileName);
			return objXmlDocument.SelectNodes(strXPath + "[" + objCharacter.Options.BookXPath() + "]").Cast<XmlNode>().Where(funcFits);
		}

		// The special ones come with a vehicle or a weapon.
		private static bool IsOnSale(XmlNode objXmlMod)
		{
			return objXmlMod["category"] != null && objXmlMod["category"].InnerText != "Special";
		}

		// A mod without the value has nothing to do with the device.
		private static bool IsBetween(XmlNode objXmlValue, int intAbove, int intHighest)
		{
			if (objXmlValue == null)
				return true;
			int intValue = Convert.ToInt32(objXmlValue.InnerText);
			return intValue > intAbove && intValue <= intHighest;
		}
	}
}
