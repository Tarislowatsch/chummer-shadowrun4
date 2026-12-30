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
	/// What new Gear goes into.
	/// </summary>
	public sealed class GearHolder
	{
		private XmlNode _objAllowGear;
		private readonly string _strReason;

		private GearHolder(GearPlace enmPlace, List<Gear> lstGear, NuyenExpenseType enmExpenseType, string strReason)
		{
			Place = enmPlace;
			Gear = lstGear;
			ExpenseType = enmExpenseType;
			_strReason = strReason;
		}

		public static GearHolder For(Character objCharacter)
		{
			return new GearHolder(GearPlace.Carried, objCharacter.Gear, NuyenExpenseType.AddGear, LanguageManager.Instance.GetString("String_ExpensePurchaseGear"));
		}

		public static GearHolder For(Armor objArmor)
		{
			return new GearHolder(GearPlace.Armor, objArmor.Gear, NuyenExpenseType.AddArmorGear, LanguageManager.Instance.GetString("String_ExpensePurchaseArmorGear"))
			{
				Armor = objArmor,
			};
		}

		public static GearHolder For(Cyberware objImplant)
		{
			return new GearHolder(GearPlace.Implant, objImplant.Gear, NuyenExpenseType.AddCyberwareGear, LanguageManager.Instance.GetString("String_ExpensePurchaseCyberwearGear"))
			{
				_objAllowGear = objImplant.AllowGear,
				Refusal = objImplant.AllowGear == null ? AdditionRefusal.ImplantTakesNoGear : AdditionRefusal.None,
			};
		}

		/// <param name="blnOnVehicle">Whether a Vehicle carries the Weapon.</param>
		public static GearHolder For(WeaponAccessory objAccessory, bool blnOnVehicle)
		{
			return new GearHolder(blnOnVehicle ? GearPlace.VehicleAccessory : GearPlace.Accessory, objAccessory.Gear, NuyenExpenseType.AddWeaponGear, LanguageManager.Instance.GetString("String_ExpensePurchaseWeaponGear"))
			{
				_objAllowGear = objAccessory.AllowGear,
				Refusal = objAccessory.AllowGear == null ? AdditionRefusal.AccessoryTakesNoGear : AdditionRefusal.None,
			};
		}

		public static GearHolder For(Vehicle objVehicle)
		{
			return new GearHolder(GearPlace.Vehicle, objVehicle.Gear, NuyenExpenseType.AddVehicleGear, LanguageManager.Instance.GetString("String_ExpensePurchaseVehicleGear"));
		}

		/// <summary>
		/// The same place, for plugins of the Gear that is in it.
		/// </summary>
		public GearHolder Inside(Gear objParent)
		{
			return new GearHolder(Place, objParent.Children, ExpenseType, _strReason)
			{
				Armor = Armor,
				Parent = objParent,
			};
		}

		public GearPlace Place { get; }

		/// <summary>
		/// Gear that gets a plugin, null if the new Gear is not a plugin.
		/// </summary>
		public Gear Parent { get; private set; }

		/// <summary>
		/// Armor that holds the Gear, null if it is somewhere else.
		/// </summary>
		public Armor Armor { get; private set; }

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
		internal AdditionRefusal Refusal { get; private set; }

		internal NuyenExpenseType ExpenseType { get; }

		internal string ReasonFor(Gear objGear)
		{
			return _strReason + " " + objGear.DisplayNameShort;
		}
	}
}
