using System;

namespace Chummer
{
	/// <summary>
	/// A cost the user picks from a range: Variable(min-max) or Variable(min+) in the data files.
	/// </summary>
	public class VariableCost
	{
		private const int Unlimited = 1000000;

		private readonly bool _blnOpen;

		private VariableCost(int intMinimum, int intMaximum, bool blnOpen)
		{
			Minimum = intMinimum;
			Maximum = intMaximum;
			_blnOpen = blnOpen;
		}

		public int Minimum { get; }

		public int Maximum { get; }

		/// <summary>
		/// The range as the selection windows show it, e.g. 20-100¥ or 20¥+.
		/// </summary>
		public string DisplayRange
		{
			get
			{
				return _blnOpen ? String.Format("{0:###,###,##0¥+}", Minimum)
					: String.Format("{0:###,###,##0}", Minimum) + "-" + String.Format("{0:###,###,##0¥}", Maximum);
			}
		}

		/// <returns>Null for a cost that is not variable.</returns>
		public static VariableCost Of(string strCost)
		{
			if (!strCost.StartsWith("Variable"))
				return null;

			string[] strValues = strCost.Replace("Variable(", string.Empty).Replace(")", string.Empty).Split('-');
			int intMinimum = Convert.ToInt32(strValues.Length > 1 ? strValues[0] : strValues[0].Replace("+", string.Empty));
			int intMaximum = strValues.Length > 1 ? Convert.ToInt32(strValues[1]) : 0;
			bool blnOpen = intMaximum == 0;
			return new VariableCost(intMinimum, blnOpen ? Unlimited : intMaximum, blnOpen);
		}

		/// <returns>What the user picked for a variable cost, any other cost as it is.</returns>
		public static string Resolve(string strCost, string strName)
		{
			VariableCost objCost = Of(strCost);
			int intCost;
			return objCost != null && objCost.TryPick(strName, out intCost) ? intCost.ToString() : strCost;
		}

		/// <summary>
		/// Ask the user for the cost.
		/// </summary>
		/// <param name="strName">Name of the item, for the question.</param>
		/// <param name="intCost">0 if the user gives no answer.</param>
		/// <returns>False for an open range from 0: nothing is asked.</returns>
		public bool TryPick(string strName, out int intCost)
		{
			intCost = 0;
			if (_blnOpen && Minimum == 0)
				return false;

			SelectionPrompt.Default.TryPickNumber(
				LanguageManager.Instance.GetString("String_SelectVariableCost").Replace("{0}", strName), Minimum, Maximum, out intCost);
			return true;
		}
	}
}
