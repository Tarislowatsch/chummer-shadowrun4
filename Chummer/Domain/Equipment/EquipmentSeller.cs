using System;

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
			return _objRemover.RefusalFor(strId);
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
				string strText = objCyberware.SourceType == Improvement.ImprovementSource.Bioware ? "String_ExpenseSoldBioware" : "String_ExpenseSoldCyberware";
				return Sell(_objRemover.RemoveCyberware, strId, dblShare, strText, objCyberware.DisplayNameShort, objCyberware.TotalCost);
			}

			Gear objGear = _objFunctions.FindCyberwareGear(strId, _objCharacter.Cyberware, out objCyberware);
			return Sell(_objRemover.RemoveCyberware, strId, dblShare, "String_ExpenseSoldCyberwareGear", objGear.DisplayNameShort, objGear.TotalCost);
		}

		/// <summary>
		/// Sell a piece of Armor, one of its mods, or Gear inside it.
		/// </summary>
		/// <param name="dblShare">Share of the worth that is paid, 1 for all of it.</param>
		public EquipmentRemoval SellArmor(string strId, double dblShare)
		{
			Armor objArmor = _objFunctions.FindArmor(strId, _objCharacter.Armor);
			if (objArmor != null)
				return Sell(_objRemover.RemoveArmor, strId, dblShare, "String_ExpenseSoldArmor", objArmor.DisplayNameShort, objArmor.TotalCost);

			ArmorMod objMod = _objFunctions.FindArmorMod(strId, _objCharacter.Armor);
			if (objMod != null)
				return Sell(_objRemover.RemoveArmor, strId, dblShare, "String_ExpenseSoldArmorMod", objMod.DisplayNameShort,
					objMod.Parent.TotalCost, () => objMod.Parent.TotalCost);

			Gear objGear = _objFunctions.FindArmorGear(strId, _objCharacter.Armor, out objArmor);
			return Sell(_objRemover.RemoveArmor, strId, dblShare, "String_ExpenseSoldArmorGear", objGear.DisplayNameShort,
				objArmor.TotalCost, () => objArmor.TotalCost);
		}

		/// <summary>
		/// Sell Gear the character carries, or Gear inside it.
		/// </summary>
		/// <param name="dblShare">Share of the worth that is paid, 1 for all of it.</param>
		public EquipmentRemoval SellGear(string strId, double dblShare)
		{
			Gear objGear = _objFunctions.FindGear(strId, _objCharacter.Gear);
			return Sell(_objRemover.RemoveGear, strId, dblShare, "String_ExpenseSoldGear", objGear.DisplayNameShort, objGear.TotalCost);
		}

		/// <param name="intWorth">Worth of the item, or of what holds it.</param>
		/// <param name="funcLeft">Worth of the holder without the item, null if the item was measured itself.</param>
		private EquipmentRemoval Sell(Func<string, EquipmentRemoval> funcRemove, string strId, double dblShare, string strText, string strName, int intWorth,
			Func<int> funcLeft = null)
		{
			EquipmentRemoval objRemoval = funcRemove(strId);
			if (objRemoval.Refusal != RemovalRefusal.None)
				return objRemoval;

			int intAmount = Convert.ToInt32((intWorth - (funcLeft == null ? 0 : funcLeft())) * dblShare);
			ExpenseLogEntry objExpense = new ExpenseLogEntry();
			objExpense.Create(intAmount, LanguageManager.Instance.GetString(strText) + " " + strName, ExpenseType.Nuyen, DateTime.Now);
			_objCharacter.ExpenseEntries.Add(objExpense);
			_objCharacter.Nuyen += intAmount;
			return objRemoval;
		}
	}
}
