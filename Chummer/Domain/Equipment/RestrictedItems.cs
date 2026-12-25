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
				.Where(objPlace => !objPlace.BuiltIn && !IsSkipped(objPlace) && !IsSurcharge(objPlace)
					&& AvailInt(objPlace.Avail) > objCharacter.MaximumAvailability)
				.ToList();
		}

		// - its holder already carries the surcharge
		// - loose gear has no holder and counts itself
		private static bool IsSurcharge(EquipmentPlace objPlace)
		{
			return objPlace.Holder != null && objPlace.Avail.StartsWith("+");
		}

		// Places the check has always missed.
		private static bool IsSkipped(EquipmentPlace objPlace)
		{
			if (objPlace.Root.Item is Gear && objPlace.Holder != null && IsSurcharge(objPlace.Holder))
				return true;
			for (EquipmentPlace objPart = objPlace; objPart.Holder != null; objPart = objPart.Holder)
			{
				CatalogEntity objHolder = objPart.Holder.Item;
				if (objPart.Item is Weapon && !(objHolder is VehicleMod))
					return true;
				if (objPart.Item is Cyberware && objHolder is VehicleMod)
					return true;
				if (objHolder is WeaponAccessory && objPlace.Root.Item is Vehicle)
					return true;
			}
			return false;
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
