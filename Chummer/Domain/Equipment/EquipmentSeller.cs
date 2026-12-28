using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// Sells equipment of a character by its InternalId, for a share of what it is worth.
	/// </summary>
	public sealed class EquipmentSeller
	{
		private readonly Character _objCharacter;
		private readonly EquipmentRemover _objRemover;
		private readonly CommonFunctions _objFunctions;

		public EquipmentSeller(Character objCharacter, EquipmentRemover objRemover)
		{
			_objCharacter = objCharacter;
			_objRemover = objRemover;
			_objFunctions = new CommonFunctions(objCharacter);
		}

		/// <summary>
		/// Why the item cannot be sold on its own, None if it can.
		/// </summary>
		public RemovalRefusal RefusalFor(string strId)
		{
			Vehicle objVehicle;
			VehicleMod objMod = _objFunctions.FindVehicleMod(strId, _objCharacter.Vehicles, out objVehicle);
			return objMod != null && objMod.IncludedInVehicle ? RemovalRefusal.IncludedVehicleMod : _objRemover.RefusalFor(strId);
		}

		/// <summary>
		/// Sell a piece of Cyberware or Bioware, or Gear inside one.
		/// </summary>
		/// <param name="dblShare">Share of the worth that is paid, 1 for all of it.</param>
		public EquipmentRemoval SellCyberware(string strId, double dblShare)
		{
			Cyberware objCyberware = _objFunctions.FindCyberware(strId, _objCharacter.Cyberware);
			if (objCyberware != null)
			{
				string strText = objCyberware.SourceType == Improvement.ImprovementSource.Bioware
					? LanguageManager.Instance.GetString("String_ExpenseSoldBioware")
					: LanguageManager.Instance.GetString("String_ExpenseSoldCyberware");
				return Sell(_objRemover.RemoveCyberware, strId, dblShare, strText + " " + objCyberware.DisplayNameShort, objCyberware.TotalCost);
			}

			return SellFound(_objRemover.RemoveCyberware, strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldCyberwareGear"),
				_objFunctions.FindCyberwareGear(strId, _objCharacter.Cyberware, out objCyberware));
		}

		/// <summary>
		/// Sell a piece of Armor, one of its mods, or Gear inside it.
		/// </summary>
		/// <param name="dblShare">Share of the worth that is paid, 1 for all of it.</param>
		public EquipmentRemoval SellArmor(string strId, double dblShare)
		{
			Armor objArmor = _objFunctions.FindArmor(strId, _objCharacter.Armor);
			if (objArmor != null)
				return Sell(_objRemover.RemoveArmor, strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldArmor") + " " + objArmor.DisplayNameShort, objArmor.TotalCost);

			ArmorMod objMod = _objFunctions.FindArmorMod(strId, _objCharacter.Armor);
			if (objMod != null)
				return Sell(_objRemover.RemoveArmor, strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldArmorMod") + " " + objMod.DisplayNameShort,
					objMod.Parent.TotalCost, () => objMod.Parent.TotalCost);

			Gear objGear = _objFunctions.FindArmorGear(strId, _objCharacter.Armor, out objArmor);
			if (objGear == null)
				return NothingSold();
			return Sell(_objRemover.RemoveArmor, strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldArmorGear") + " " + objGear.DisplayNameShort,
				objArmor.TotalCost, () => objArmor.TotalCost);
		}

		/// <summary>
		/// Sell a Weapon the character carries, one of its parts, or Gear inside an accessory.
		/// </summary>
		/// <param name="dblShare">Share of the worth that is paid, 1 for all of it.</param>
		public EquipmentRemoval SellWeapon(string strId, double dblShare)
		{
			Weapon objCarried = _objCharacter.Weapons.Find(objWeapon => objWeapon.InternalId == strId);
			if (objCarried != null)
				return Sell(_objRemover.RemoveWeapon, strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldWeapon") + " " + objCarried.DisplayNameShort, objCarried.TotalCost);

			WeaponAccessory objAccessory = _objFunctions.FindWeaponAccessory(strId, _objCharacter.Weapons);
			if (objAccessory != null)
				return SellWeaponPart(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldWeaponAccessory") + " " + objAccessory.DisplayNameShort);
			WeaponMod objMod = _objFunctions.FindWeaponMod(strId, _objCharacter.Weapons);
			if (objMod != null)
				return SellWeaponPart(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldWeaponMod") + " " + objMod.DisplayNameShort);
			Weapon objUnderbarrel = _objFunctions.FindWeapon(strId, _objCharacter.Weapons);
			if (objUnderbarrel != null)
				return SellWeaponPart(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldWeapon") + " " + objUnderbarrel.DisplayNameShort);

			return SellFound(_objRemover.RemoveWeapon, strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldWeaponGear"),
				_objFunctions.FindWeaponGear(strId, _objCharacter.Weapons, out objAccessory));
		}

		/// <summary>
		/// Sell Gear the character carries, or Gear inside it.
		/// </summary>
		/// <param name="dblShare">Share of the worth that is paid, 1 for all of it.</param>
		public EquipmentRemoval SellGear(string strId, double dblShare)
		{
			return SellFound(_objRemover.RemoveGear, strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldGear"),
				_objFunctions.FindGear(strId, _objCharacter.Gear));
		}

		/// <summary>
		/// Sell a Vehicle or anything inside it.
		/// </summary>
		/// <param name="dblShare">Share of the worth that is paid, 1 for all of it.</param>
		public EquipmentRemoval SellVehicle(string strId, double dblShare)
		{
			Vehicle objVehicle = _objFunctions.FindVehicle(strId, _objCharacter.Vehicles);
			if (objVehicle != null)
				return SellFromVehicles(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldVehicle") + " " + objVehicle.DisplayNameShort);
			VehicleMod objMod = _objFunctions.FindVehicleMod(strId, _objCharacter.Vehicles, out objVehicle);
			if (objMod != null)
				return SellFromVehicles(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldVehicleMod") + " " + objMod.DisplayNameShort);
			Gear objGear = _objFunctions.FindVehicleGear(strId, _objCharacter.Vehicles, out objVehicle);
			if (objGear != null)
				return SellFromVehicles(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldVehicleGear") + " " + objGear.DisplayNameShort);
			WeaponAccessory objAccessory = _objFunctions.FindVehicleWeaponAccessory(strId, _objCharacter.Vehicles);
			if (objAccessory != null)
				return SellFromVehicles(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldVehicleWeaponAccessory") + " " + objAccessory.DisplayNameShort);
			WeaponMod objWeaponMod = _objFunctions.FindVehicleWeaponMod(strId, _objCharacter.Vehicles);
			if (objWeaponMod != null)
				return SellFromVehicles(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldVehicleWeaponMod") + " " + objWeaponMod.DisplayNameShort);
			Weapon objWeapon = _objFunctions.FindVehicleWeapon(strId, _objCharacter.Vehicles, out objVehicle);
			if (objWeapon != null)
				return SellFromVehicles(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldVehicleWeapon") + " " + objWeapon.DisplayNameShort);

			Cyberware objCyberware = _objFunctions.FindVehicleCyberware(strId, _objCharacter.Vehicles);
			if (objCyberware == null)
				return NothingSold();
			return SellFromVehicles(strId, dblShare, LanguageManager.Instance.GetString("String_ExpenseSoldVehicleCyberware") + " " + objCyberware.DisplayNameShort);
		}

		private EquipmentRemoval SellFromVehicles(string strId, double dblShare, string strReason)
		{
			return Sell(_objRemover.RemoveVehicle, strId, dblShare, strReason, WorthOfVehicles(), WorthOfVehicles);
		}

		private int WorthOfVehicles()
		{
			return _objCharacter.Vehicles.Sum(objVehicle => objVehicle.TotalCost + WorthOfParts(objVehicle.Weapons));
		}

		/// <summary>
		/// Worth of what was added to Weapons that another item brought. The Weapons themselves are paid with that item.
		/// </summary>
		private static int WorthOfParts(IEnumerable<Weapon> lstBrought)
		{
			return lstBrought.Sum(objWeapon => objWeapon.TotalCost - objWeapon.OwnCost);
		}

		private EquipmentRemoval SellWeaponPart(string strId, double dblShare, string strReason)
		{
			Weapon objHolder = CommonFunctions.WithUnderbarrels(_objCharacter.Weapons).First(objWeapon =>
				objWeapon.WeaponAccessories.Any(objPart => objPart.InternalId == strId)
				|| objWeapon.WeaponMods.Any(objPart => objPart.InternalId == strId)
				|| objWeapon.UnderbarrelWeapons.Any(objPart => objPart.InternalId == strId));
			return Sell(_objRemover.RemoveWeapon, strId, dblShare, strReason, objHolder.TotalCost, () => objHolder.TotalCost);
		}

		/// <param name="objGear">Null if there is no such Gear.</param>
		private EquipmentRemoval SellFound(Func<string, EquipmentRemoval> funcRemove, string strId, double dblShare, string strText, Gear objGear)
		{
			return objGear == null ? NothingSold() : Sell(funcRemove, strId, dblShare, strText + " " + objGear.DisplayNameShort, objGear.TotalCost);
		}

		private static EquipmentRemoval NothingSold(RemovalRefusal enmRefusal = RemovalRefusal.NotFound)
		{
			return new EquipmentRemoval(enmRefusal, new string[0]);
		}

		/// <param name="intWorth">Worth of the item, or of what holds it.</param>
		/// <param name="funcLeft">Worth of the holder without the item, null if the item was measured itself.</param>
		private EquipmentRemoval Sell(Func<string, EquipmentRemoval> funcRemove, string strId, double dblShare, string strReason, int intWorth,
			Func<int> funcLeft = null)
		{
			RemovalRefusal enmRefusal = RefusalFor(strId);
			if (enmRefusal != RemovalRefusal.None)
				return NothingSold(enmRefusal);

			List<Weapon> lstCarried = _objCharacter.Weapons.ToList();
			EquipmentRemoval objRemoval = funcRemove(strId);
			intWorth += WorthOfParts(lstCarried.Except(_objCharacter.Weapons).Where(objWeapon => objWeapon.InternalId != strId));
			int intAmount = Convert.ToInt32((intWorth - (funcLeft == null ? 0 : funcLeft())) * dblShare);
			ExpenseLogEntry objExpense = new ExpenseLogEntry();
			objExpense.Create(intAmount, strReason, ExpenseType.Nuyen, DateTime.Now);
			_objCharacter.ExpenseEntries.Add(objExpense);
			_objCharacter.Nuyen += intAmount;
			return objRemoval;
		}
	}
}
