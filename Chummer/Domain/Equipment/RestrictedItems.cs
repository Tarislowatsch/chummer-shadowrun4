using System;
using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// The items of a character in creation above its Maximum Availability.
	/// </summary>
	public static class RestrictedItems
	{
		public static IReadOnlyList<EquipmentPlace> Of(Character objCharacter)
		{
			return EquipmentWalk.All(objCharacter)
				.Where(objPlace => !objPlace.BuiltIn && !IsSurcharge(objPlace)
					&& AvailInt(objPlace.Avail) > objCharacter.MaximumAvailability)
				.ToList();
		}

		// - its holder already carries the surcharge
		// - loose gear has no holder and counts itself
		private static bool IsSurcharge(EquipmentPlace objPlace)
		{
			return objPlace.Holder != null && objPlace.Avail.StartsWith("+");
		}

		/// <summary>
		/// Determine the integer portion of an item's Availability.
		/// </summary>
		/// <param name="strAvail">Availability string to parse.</param>
		private static int AvailInt(string strAvail)
		{
			string strReturn = strAvail;
			if (strAvail.StartsWith("+"))
				strReturn = strReturn.Replace("+", string.Empty);
			if (strAvail.EndsWith(LanguageManager.Instance.GetString("String_AvailRestricted")))
				strReturn = strReturn.Replace(LanguageManager.Instance.GetString("String_AvailRestricted"), string.Empty);
			if (strAvail.EndsWith(LanguageManager.Instance.GetString("String_AvailForbidden")))
				strReturn = strReturn.Replace(LanguageManager.Instance.GetString("String_AvailForbidden"), string.Empty);

			return Convert.ToInt32(strReturn);
		}
	}
}
