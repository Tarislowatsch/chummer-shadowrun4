using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Gear a character can choose from.
	/// </summary>
	public sealed class GearOffer
	{
		private const int UpgradeSteps = 2;

		private readonly Character _objCharacter;
		private readonly XmlDocument _objXmlDocument = XmlManager.Instance.Load("gear.xml");
		private int _intResponse = 0;
		private int _intSignal = 0;
		private int _intFirewall = 0;
		private int _intSystem = 0;

		public GearOffer(Character objCharacter)
		{
			_objCharacter = objCharacter;
		}

		/// <summary>
		/// Categories to choose from, empty for all of them.
		/// </summary>
		public IReadOnlyCollection<string> AllowedCategories { get; set; } = new string[0];

		/// <summary>
		/// Further categories, hidden ones included.
		/// </summary>
		public IReadOnlyCollection<string> AddonCategories { get; set; } = new string[0];

		/// <summary>
		/// Only Gear that takes up the capacity of an armor.
		/// </summary>
		public bool OnlyForArmor { get; set; }

		/// <summary>
		/// Only Gear that does not have to be built into something.
		/// </summary>
		public bool OnlyStandalone { get; set; }

		/// <summary>
		/// Offer only the upgrades that improve a commlink or an operating system.
		/// </summary>
		public void LimitToUpgradesOf(Gear objParent)
		{
			if (objParent is Commlink objCommlink && objParent.Category == "Commlink")
			{
				_intResponse = objCommlink.Response;
				_intSignal = objCommlink.Signal;
				_intFirewall = objCommlink.Firewall;
				_intSystem = objCommlink.System;
			}
			else if (objParent is OperatingSystem objSystem && objParent.Category == "Commlink Operating System")
			{
				_intFirewall = objSystem.Firewall;
				_intSystem = objSystem.System;
			}
		}

		/// <summary>
		/// Entries of the categories. A hidden one has to be named, the others need something to offer.
		/// </summary>
		public IEnumerable<XmlNode> Categories
		{
			get
			{
				HashSet<string> lstFilled = new HashSet<string>(_objXmlDocument.SelectNodes("/chummer/gears/gear[" + Filter + "]/category").Cast<XmlNode>()
					.Select(objXmlCategory => objXmlCategory.InnerText));
				return _objXmlDocument.SelectNodes("/chummer/categories/category").Cast<XmlNode>()
					.Where(objXmlCategory => AllowedCategories.Count == 0 || IsNamed(objXmlCategory.InnerText))
					.Where(objXmlCategory => objXmlCategory.Attributes["show"] == null ? lstFilled.Contains(objXmlCategory.InnerText) : IsNamed(objXmlCategory.InnerText));
			}
		}

		/// <summary>
		/// Entries of the Gear in a category.
		/// </summary>
		public IEnumerable<XmlNode> Gears(string strCategory)
		{
			return _objXmlDocument.SelectNodes("/chummer/gears/gear[category = " + XPathLiteral.Of(strCategory) + " and " + Filter + "]").Cast<XmlNode>()
				.Where(IsImprovement);
		}

		private bool IsNamed(string strCategory)
		{
			return AllowedCategories.Contains(strCategory) || AddonCategories.Contains(strCategory);
		}

		private string Filter
		{
			get
			{
				string strFilter = "(" + _objCharacter.Options.BookXPath() + ")";
				if (OnlyForArmor)
					return strFilter + " and contains(armorcapacity, \"[\")";
				return OnlyStandalone ? strFilter + " and not(contains(capacity, \"[\"))" : strFilter;
			}
		}

		private bool IsImprovement(XmlNode objXmlGear)
		{
			switch (objXmlGear["category"].InnerText)
			{
				case "Commlink Upgrade":
					// A custom commlink starts at 0: nothing limits its first upgrade.
					return (_intResponse == 0 && _intSignal == 0)
						|| IsNextStep(objXmlGear["response"], _intResponse) || IsNextStep(objXmlGear["signal"], _intSignal);
				case "Commlink Operating System Upgrade":
					return ValueOf(objXmlGear["firewall"]) > _intFirewall || ValueOf(objXmlGear["system"]) > _intSystem;
				default:
					return true;
			}
		}

		private static bool IsNextStep(XmlNode objXmlValue, int intCurrent)
		{
			int intValue = ValueOf(objXmlValue);
			return intValue > intCurrent && intValue <= intCurrent + UpgradeSteps;
		}

		private static int ValueOf(XmlNode objXmlValue)
		{
			return objXmlValue == null ? 0 : Convert.ToInt32(objXmlValue.InnerText);
		}
	}
}
