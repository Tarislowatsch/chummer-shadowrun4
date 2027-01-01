namespace Chummer
{
	/// <summary>
	/// What a character can buy with Karma in career mode, and its booking.
	/// </summary>
	public static class KarmaPurchase
	{
		public static bool CanAfford(Character objCharacter, int intPrice)
		{
			// Undoing an entry can leave less than no Karma: what is free stays free.
			return intPrice <= 0 || intPrice <= objCharacter.Karma;
		}

		/// <summary>
		/// Take the price from the character's Karma and log it. False if the character cannot afford it.
		/// </summary>
		/// <param name="strObjectId">What an undo looks for.</param>
		public static bool TryBook(Character objCharacter, int intPrice, string strReason, KarmaExpenseType objType, string strObjectId)
		{
			return TryBook(objCharacter, intPrice, strReason, objType, strObjectId, out _);
		}

		/// <param name="objUndo">For what else the undo has to know.</param>
		public static bool TryBook(Character objCharacter, int intPrice, string strReason, KarmaExpenseType objType, string strObjectId, out ExpenseUndo objUndo)
		{
			objUndo = new ExpenseUndo();
			objUndo.CreateKarma(objType, strObjectId);
			return TryBook(objCharacter, intPrice, strReason, objUndo);
		}

		/// <summary>
		/// Take the price from the character's Karma and log it. False if the character cannot afford it.
		/// </summary>
		/// <param name="objUndo">Null: it cannot be undone.</param>
		public static bool TryBook(Character objCharacter, int intPrice, string strReason, ExpenseUndo objUndo = null)
		{
			if (!CanAfford(objCharacter, intPrice))
				return false;

			ExpenseLogEntry.Log(objCharacter, intPrice, strReason, ExpenseType.Karma, objUndo);
			objCharacter.Karma -= intPrice;
			return true;
		}

		/// <summary>
		/// Pay for a new Quality. False if the character cannot afford it.
		/// </summary>
		public static bool TryAddQuality(Character objCharacter, Quality objQuality)
		{
			string strReason = objQuality.Type == QualityType.Positive ? LanguageManager.Instance.GetString("String_ExpenseAddPositiveQuality") : LanguageManager.Instance.GetString("String_ExpenseAddNegativeQuality");
			return TryBook(objCharacter, KarmaCost.NewQuality(objCharacter.Options, objQuality), strReason + " " + objQuality.DisplayNameShort, KarmaExpenseType.AddQuality, objQuality.InternalId);
		}

		/// <summary>
		/// Pay for getting rid of a Quality. False if the character cannot afford it.
		/// </summary>
		public static bool TryRemoveQuality(Character objCharacter, Quality objQuality)
		{
			if (objQuality.Type == QualityType.Positive)
				return true;
			if (!TryBook(objCharacter, KarmaCost.LostQuality(objCharacter.Options, objQuality), LanguageManager.Instance.GetString("String_ExpenseRemoveNegativeQuality") + " " + objQuality.DisplayNameShort, KarmaExpenseType.RemoveQuality, objQuality.Name, out ExpenseUndo objUndo))
				return false;
			objUndo.Extra = objQuality.Extra;
			objUndo.GrantedBy = objQuality.GrantedBy;
			return true;
		}

		/// <summary>
		/// Pay for replacing a Quality by another one. False if the character cannot afford it.
		/// </summary>
		public static bool TrySwapQuality(Character objCharacter, Quality objOld, Quality objNew)
		{
			int intPrice = KarmaCost.QualitySwap(objCharacter.Options, objOld, objNew);
			if (IsTradingDown(objNew, intPrice))
				return true;
			string strReason = objNew.Type == QualityType.Positive ? LanguageManager.Instance.GetString("String_ExpenseSwapPositiveQuality") : LanguageManager.Instance.GetString("String_ExpenseSwapNegativeQuality");
			return TryBook(objCharacter, intPrice, strReason.Replace("{0}", objOld.DisplayNameShort).Replace("{1}", objNew.DisplayNameShort));
		}

		/// <summary>
		/// Whether a swap is for a worse Negative Quality: it is neither asked nor booked.
		/// </summary>
		public static bool IsTradingDown(Quality objNew, int intPrice)
		{
			return objNew.Type == QualityType.Negative && intPrice == 0;
		}

		/// <summary>
		/// Buy the next Initiate or Submersion Grade. False if the character cannot afford it.
		/// </summary>
		public static bool TryRaiseGrade(Character objCharacter, bool blnGroup, bool blnOrdeal)
		{
			int intGrade = new InitiationLimit(objCharacter).Grade + 1;
			int intPrice = KarmaCost.Grade(objCharacter.Options, intGrade, blnGroup, blnOrdeal);
			// Checked first: the booking needs the id of the new grade.
			if (!CanAfford(objCharacter, intPrice))
				return false;

			InitiationGrade objGrade = InitiationGrade.AddNext(objCharacter, blnGroup, blnOrdeal);
			string strReason = objCharacter.MAGEnabled ? LanguageManager.Instance.GetString("String_ExpenseInitiateGrade") : LanguageManager.Instance.GetString("String_ExpenseSubmersionGrade");
			return TryBook(objCharacter, intPrice, strReason + " " + (intGrade - 1) + " -> " + intGrade,
				KarmaExpenseType.ImproveInitiateGrade, objGrade.InternalId);
		}
	}
}
