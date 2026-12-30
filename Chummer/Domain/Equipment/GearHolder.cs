using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Where Gear can go.
	/// </summary>
	public enum GearPlace
	{
		Carried,
		Armor,
		Implant,
		Accessory,
		VehicleAccessory,
		Vehicle,
	}

	/// <summary>
	/// What new Gear goes into: the character, an item that holds Gear, or other Gear inside one of them.
	/// </summary>
	public sealed class GearHolder
	{
		private readonly XmlNode _objAllowGear;

		private GearHolder(GearPlace enmPlace, List<Gear> lstGear, XmlNode objAllowGear = null, Armor objArmor = null, Gear objParent = null)
		{
			Place = enmPlace;
			Gear = lstGear;
			_objAllowGear = objAllowGear;
			Armor = objArmor;
			Parent = objParent;
		}

		public static GearHolder For(Character objCharacter)
		{
			return new GearHolder(GearPlace.Carried, objCharacter.Gear);
		}

		public static GearHolder For(Armor objArmor)
		{
			return new GearHolder(GearPlace.Armor, objArmor.Gear, objArmor: objArmor);
		}

		public static GearHolder For(Cyberware objImplant)
		{
			return new GearHolder(GearPlace.Implant, objImplant.Gear, objImplant.AllowGear);
		}

		/// <param name="blnOnVehicle">Whether a Vehicle carries the Weapon.</param>
		public static GearHolder For(WeaponAccessory objAccessory, bool blnOnVehicle)
		{
			return new GearHolder(blnOnVehicle ? GearPlace.VehicleAccessory : GearPlace.Accessory, objAccessory.Gear, objAccessory.AllowGear);
		}

		public static GearHolder For(Vehicle objVehicle)
		{
			return new GearHolder(GearPlace.Vehicle, objVehicle.Gear);
		}

		/// <summary>
		/// The same place, for plugins of the Gear that is in it.
		/// </summary>
		public GearHolder Inside(Gear objParent)
		{
			return new GearHolder(Place, objParent.Children, objArmor: Armor, objParent: objParent);
		}

		public GearPlace Place { get; }

		/// <summary>
		/// Gear that gets a plugin, null if the new Gear is not a plugin.
		/// </summary>
		public Gear Parent { get; }

		/// <summary>
		/// Armor that holds the Gear, null if it is somewhere else.
		/// </summary>
		public Armor Armor { get; }

		internal List<Gear> Gear { get; }

		public bool IsOnPerson => Place == GearPlace.Carried || Place == GearPlace.Armor;

		internal bool IsOnVehicle => Place == GearPlace.VehicleAccessory || Place == GearPlace.Vehicle;

		/// <summary>
		/// The only categories it takes, empty if it takes all.
		/// </summary>
		public IEnumerable<string> AllowedCategories => Texts(_objAllowGear, "gearcategory");

		/// <summary>
		/// Categories it takes that are not offered otherwise.
		/// </summary>
		public IEnumerable<string> AddonCategories
		{
			get
			{
				XmlNode objXmlHolder = null;
				if (Parent != null)
					objXmlHolder = CatalogLookup.Find("gear.xml", "gears/gear", Parent.Name, Parent.Category);
				else if (Armor != null)
					objXmlHolder = CatalogLookup.Find("armor.xml", "armors/armor", Armor.Name);
				return Texts(objXmlHolder, "addoncategory");
			}
		}

		private static IEnumerable<string> Texts(XmlNode objNode, string strTag)
		{
			return objNode == null ? Enumerable.Empty<string>() : objNode.SelectNodes(strTag).Cast<XmlNode>().Select(objText => objText.InnerText);
		}

		/// <summary>
		/// Why it takes no Gear at all, None if it does.
		/// </summary>
		internal AdditionRefusal Refusal
		{
			get
			{
				if (Parent != null || _objAllowGear != null)
					return AdditionRefusal.None;
				switch (Place)
				{
					case GearPlace.Implant:
						return AdditionRefusal.ImplantTakesNoGear;
					case GearPlace.Accessory:
					case GearPlace.VehicleAccessory:
						return AdditionRefusal.AccessoryTakesNoGear;
					default:
						return AdditionRefusal.None;
				}
			}
		}

		internal NuyenExpenseType ExpenseType
		{
			get
			{
				switch (Place)
				{
					case GearPlace.Armor:
						return NuyenExpenseType.AddArmorGear;
					case GearPlace.Implant:
						return NuyenExpenseType.AddCyberwareGear;
					case GearPlace.Accessory:
					case GearPlace.VehicleAccessory:
						return NuyenExpenseType.AddWeaponGear;
					case GearPlace.Vehicle:
						return NuyenExpenseType.AddVehicleGear;
					default:
						return NuyenExpenseType.AddGear;
				}
			}
		}

		internal string ExpenseReason
		{
			get
			{
				switch (Place)
				{
					case GearPlace.Armor:
						return LanguageManager.Instance.GetString("String_ExpensePurchaseArmorGear");
					case GearPlace.Implant:
						return LanguageManager.Instance.GetString("String_ExpensePurchaseCyberwearGear");
					case GearPlace.Accessory:
					case GearPlace.VehicleAccessory:
						return LanguageManager.Instance.GetString("String_ExpensePurchaseWeaponGear");
					case GearPlace.Vehicle:
						return LanguageManager.Instance.GetString("String_ExpensePurchaseVehicleGear");
					default:
						return LanguageManager.Instance.GetString("String_ExpensePurchaseGear");
				}
			}
		}
	}
}
