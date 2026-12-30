using System;

namespace Chummer
{
	/// <summary>
	/// What an item costs in career mode, and its booking.
	/// </summary>
	public static class NuyenPurchase
	{
		/// <summary>
		/// The price of an item after the markup and the factor for restricted or forbidden items.
		/// </summary>
		/// <param name="strAvail">Availability in the program language: it ends with that language's R or F.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		public static int Price(CharacterOptions objOptions, int intCost, string strAvail, int intMarkup = 0)
		{
			// Rounded before the factor.
			if (intMarkup != 0)
				intCost = Convert.ToInt32(intCost * (1 + intMarkup / 100.0));

			if (strAvail.EndsWith(LanguageManager.Instance.GetString("String_AvailRestricted")) && objOptions.MultiplyRestrictedCost)
				intCost *= objOptions.RestrictedCostMultiplier;
			if (strAvail.EndsWith(LanguageManager.Instance.GetString("String_AvailForbidden")) && objOptions.MultiplyForbiddenCost)
				intCost *= objOptions.ForbiddenCostMultiplier;
			return intCost;
		}

		/// <summary>
		/// Take the price from the character's Nuyen and log it. False if the character cannot afford it.
		/// </summary>
		/// <param name="strObjectId">What an undo looks for.</param>
		/// <param name="intQty">How many of it an undo takes back.</param>
		public static bool TryBook(Character objCharacter, int intPrice, string strReason, NuyenExpenseType objType, string strObjectId, int intQty = 0)
		{
			ExpenseUndo objUndo = new ExpenseUndo();
			objUndo.CreateNuyen(objType, strObjectId, intQty);
			return TryBook(objCharacter, intPrice, strReason, objUndo);
		}

		/// <summary>
		/// Take the price from the character's Nuyen and log it. False if the character cannot afford it.
		/// </summary>
		/// <param name="objUndo">Null: it cannot be undone.</param>
		public static bool TryBook(Character objCharacter, int intPrice, string strReason, ExpenseUndo objUndo)
		{
			if (intPrice > objCharacter.Nuyen)
				return false;

			ExpenseLogEntry.Log(objCharacter, intPrice, strReason, ExpenseType.Nuyen, objUndo);
			objCharacter.Nuyen -= intPrice;
			return true;
		}
	}
}
