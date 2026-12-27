namespace Chummer
{
	/// <summary>
	/// The booking of what a character buys with Karma in career mode.
	/// </summary>
	public static class KarmaPurchase
	{
		/// <summary>
		/// Take the price from the character's Karma and log it.
		/// </summary>
		/// <param name="strObjectId">What an undo looks for.</param>
		/// <returns>For what else the undo has to know.</returns>
		public static ExpenseUndo Book(Character objCharacter, int intPrice, string strReason, KarmaExpenseType objType, string strObjectId)
		{
			ExpenseUndo objUndo = new ExpenseUndo();
			objUndo.CreateKarma(objType, strObjectId);
			Book(objCharacter, intPrice, strReason, objUndo);
			return objUndo;
		}

		/// <summary>
		/// The same for a purchase that cannot be undone.
		/// </summary>
		public static void Book(Character objCharacter, int intPrice, string strReason)
		{
			Book(objCharacter, intPrice, strReason, null);
		}

		/// <summary>
		/// Buy the next Initiate or Submersion Grade.
		/// </summary>
		public static void RaiseGrade(Character objCharacter, bool blnGroup, bool blnOrdeal)
		{
			InitiationGrade objGrade = InitiationGrade.AddNext(objCharacter, blnGroup, blnOrdeal);
			string strReason = objCharacter.MAGEnabled ? LanguageManager.Instance.GetString("String_ExpenseInitiateGrade") : LanguageManager.Instance.GetString("String_ExpenseSubmersionGrade");
			Book(objCharacter, objGrade.KarmaCost, strReason + " " + (objGrade.Grade - 1) + " -> " + objGrade.Grade,
				KarmaExpenseType.ImproveInitiateGrade, objGrade.InternalId);
		}

		private static void Book(Character objCharacter, int intPrice, string strReason, ExpenseUndo objUndo)
		{
			ExpenseLogEntry.Log(objCharacter, intPrice, strReason, ExpenseType.Karma, objUndo);
			objCharacter.Karma -= intPrice;
		}
	}
}
