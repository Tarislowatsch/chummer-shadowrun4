using System;
using System.Collections.Generic;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Adds equipment from the data to a character. After creation the character pays for it.
	/// </summary>
	public sealed class EquipmentAdder
	{
		private readonly Character _objCharacter;
		private readonly EquipmentRemover _objRemover;

		public EquipmentAdder(Character objCharacter, EquipmentRemover objRemover)
		{
			_objCharacter = objCharacter;
			_objRemover = objRemover;
		}

		/// <summary>
		/// Add a piece of Armor.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<Armor> AddArmor(string strName, int intMarkup, bool blnFree)
		{
			Armor objArmor = new Armor(_objCharacter);
			objArmor.Create(XmlManager.Instance.Load("armor.xml").SelectSingleNode("/chummer/armors/armor[name = " + XPathLiteral.Of(strName) + "]"));
			if (IsCancelled(objArmor))
				return new EquipmentAddition<Armor>(AdditionRefusal.ChoiceCancelled);

			_objCharacter.Armor.Add(objArmor);
			if (!Pay(objArmor.TotalCost, objArmor.TotalAvail, intMarkup, blnFree, LanguageManager.Instance.GetString("String_ExpensePurchaseArmor") + " " + objArmor.DisplayNameShort,
				NuyenExpenseType.AddArmor, objArmor))
			{
				_objRemover.RemoveArmor(objArmor.InternalId);
				return new EquipmentAddition<Armor>(AdditionRefusal.NotEnoughNuyen);
			}

			return Added(objArmor, new List<Weapon>());
		}

		/// <summary>
		/// Add a mod to a piece of Armor.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intRating">Wanted Rating, ignored by a mod without one.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<ArmorMod> AddArmorMod(Armor objArmor, string strName, int intRating, int intMarkup, bool blnFree)
		{
			XmlNode objXmlMod = XmlManager.Instance.Load("armor.xml").SelectSingleNode("/chummer/mods/mod[name = " + XPathLiteral.Of(strName) + "]");
			ArmorMod objMod = new ArmorMod(_objCharacter);
			List<Weapon> lstWeapons = new List<Weapon>();
			objMod.Create(objXmlMod, Convert.ToInt32(objXmlMod["maxrating"].InnerText) > 1 ? intRating : 0, lstWeapons);
			objMod.Parent = objArmor;
			if (IsCancelled(objMod))
				return new EquipmentAddition<ArmorMod>(AdditionRefusal.ChoiceCancelled);

			int intOriginalCost = objArmor.TotalCost;
			objArmor.ArmorMods.Add(objMod);
			AdditionRefusal enmRefusal = AdditionRefusal.None;
			// Creation checks the Capacity once, at its end.
			if (_objCharacter.Created && _objCharacter.Options.EnforceCapacity && objArmor.CapacityRemaining < 0)
				enmRefusal = AdditionRefusal.CapacityReached;
			else if (!Pay(objArmor.TotalCost - intOriginalCost, objMod.TotalAvail, intMarkup, blnFree, LanguageManager.Instance.GetString("String_ExpensePurchaseArmorMod") + " " + objMod.DisplayNameShort,
				NuyenExpenseType.AddArmorMod, objMod))
				enmRefusal = AdditionRefusal.NotEnoughNuyen;
			if (enmRefusal != AdditionRefusal.None)
			{
				_objRemover.RemoveArmor(objMod.InternalId);
				return new EquipmentAddition<ArmorMod>(enmRefusal);
			}

			return Added(objMod, lstWeapons);
		}

		private static bool IsCancelled(CatalogEntity objItem)
		{
			return objItem.InternalId == Guid.Empty.ToString();
		}

		private bool Pay(int intCost, string strAvail, int intMarkup, bool blnFree, string strReason, NuyenExpenseType enmType, CatalogEntity objItem)
		{
			return !_objCharacter.Created || blnFree
				|| NuyenPurchase.TryBook(_objCharacter, NuyenPurchase.Price(_objCharacter.Options, intCost, strAvail, intMarkup), strReason, enmType, objItem.InternalId);
		}

		private EquipmentAddition<T> Added<T>(T objItem, IReadOnlyList<Weapon> lstWeapons) where T : CatalogEntity
		{
			_objCharacter.Weapons.AddRange(lstWeapons);
			new DependentValues(_objCharacter).Update();
			return new EquipmentAddition<T>(objItem, lstWeapons);
		}
	}
}
