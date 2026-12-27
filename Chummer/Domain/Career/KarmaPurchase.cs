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
			ExpenseLogEntry.Log(objCharacter, intPrice, strReason, ExpenseType.Karma, objUndo);
			objCharacter.Karma -= intPrice;
			return objUndo;
		}

		/// <summary>
		/// Buy the next Initiate or Submersion Grade.
		/// </summary>
		public static void RaiseGrade(Character objCharacter, bool blnGroup, bool blnOrdeal)
		{
			bool blnMagic = objCharacter.MAGEnabled;
			int intGrade = new InitiationLimit(objCharacter).Grade;
			InitiationGrade objGrade = new InitiationGrade(objCharacter);
			objGrade.Create(intGrade + 1, objCharacter.RESEnabled, blnGroup, blnOrdeal);
			objCharacter.InitiationGrades.Add(objGrade);

			string strReason = blnMagic ? LanguageManager.Instance.GetString("String_ExpenseInitiateGrade") : LanguageManager.Instance.GetString("String_ExpenseSubmersionGrade");
			Book(objCharacter, KarmaCost.Grade(objCharacter.Options, intGrade + 1, blnGroup, blnOrdeal),
				strReason + " " + intGrade + " -> " + (intGrade + 1), KarmaExpenseType.ImproveInitiateGrade, objGrade.InternalId);

			if (blnMagic)
				objCharacter.InitiateGrade++;
			else
				objCharacter.SubmersionGrade++;
			new ImprovementManager(objCharacter).FollowGrade(blnMagic);
		}
	}
}
