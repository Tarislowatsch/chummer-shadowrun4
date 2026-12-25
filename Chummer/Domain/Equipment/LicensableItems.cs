using System.Collections.Generic;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// The Restricted items of a character, which a license can be bought for.
	/// </summary>
	public static class LicensableItems
	{
		public static IReadOnlyList<EquipmentPlace> Of(Character objCharacter)
		{
			string strRestricted = LanguageManager.Instance.GetString("String_AvailRestricted");
			return EquipmentWalk.All(objCharacter)
				.Where(objPlace => IsBoughtByItself(objPlace) && objPlace.Avail.EndsWith(strRestricted))
				.OrderBy(KindRank)
				.ToList();
		}

		// A built-in underbarrel weapon is a weapon of its own.
		private static bool IsBoughtByItself(EquipmentPlace objPlace)
		{
			return !objPlace.BuiltIn || objPlace.Item is Weapon;
		}

		// - the dialog preselects the first item: gear comes after the weapons
		// - the walk starts with gear, as the message on finishing a character does
		private static int KindRank(EquipmentPlace objPlace)
		{
			CatalogEntity objRoot = objPlace.Root.Item;
			return objRoot is Vehicle ? 2 : objRoot is Gear ? 1 : 0;
		}
	}
}
