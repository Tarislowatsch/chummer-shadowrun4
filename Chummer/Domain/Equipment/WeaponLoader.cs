using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Loads Weapons with the ammunition of the character or of the Vehicle that has the Weapon.
	/// </summary>
	public sealed class WeaponLoader
	{
		private const int BeltRounds = 250;
		private const int OtherSourceRounds = 100;
		private readonly Character _objCharacter;
		private readonly CommonFunctions _objFunctions;
		private readonly Gear _objExternalSource;

		public WeaponLoader(Character objCharacter)
		{
			_objCharacter = objCharacter;
			_objFunctions = new CommonFunctions(objCharacter);
			_objExternalSource = new Gear(objCharacter) { Name = "External Source" };
		}

		/// <summary>
		/// The slots of the Weapon by number, named after what is loaded in them.
		/// </summary>
		/// <param name="objVehicle">Vehicle that has the Weapon, null if the character carries it.</param>
		public List<ListItem> SlotsOf(Weapon objWeapon, Vehicle objVehicle)
		{
			List<ListItem> lstSlots = new List<ListItem>();
			int intActive = objWeapon.ActiveAmmoSlot;
			for (int i = 1; i <= objWeapon.AmmoSlots; i++)
			{
				objWeapon.ActiveAmmoSlot = i;
				lstSlots.Add(new ListItem
				{
					Value = i.ToString(),
					Name = LanguageManager.Instance.GetString("String_SlotNumber").Replace("{0}", i.ToString()) + " " + LoadedIn(objWeapon, objVehicle),
				});
			}
			objWeapon.ActiveAmmoSlot = intActive;
			return lstSlots;
		}

		// Of the active slot.
		private string LoadedIn(Weapon objWeapon, Vehicle objVehicle)
		{
			Gear objAmmo = _objFunctions.FindGear(objWeapon.AmmoLoaded, objVehicle == null ? _objCharacter.Gear : objVehicle.Gear);
			if (objAmmo == null)
				return objWeapon.AmmoRemaining == 0 ? LanguageManager.Instance.GetString("String_Empty") : LanguageManager.Instance.GetString("String_ExternalSource");
			return objAmmo.DisplayNameShort
				+ (objAmmo.Children.Count == 0 ? "" : " [" + string.Join(", ", objAmmo.Children.Select(objPlugin => objPlugin.DisplayNameShort)) + "]");
		}

		/// <summary>
		/// How many rounds go into the Weapon, one number for each way to load it.
		/// </summary>
		public static IReadOnlyList<int> SizesFor(Weapon objWeapon, Vehicle objVehicle)
		{
			string strAmmo = objWeapon.CalculatedAmmo(true).ToLower();
			// A Vehicle does not offer the belt next to a clip.
			if (objVehicle != null)
				strAmmo = strAmmo.Replace(" or belt", "");
			return Regex.Split(strAmmo, " or ").Select(RoundsIn).ToList();
		}

		// Of 10(m)/15(c) only the first feed counts.
		private static int RoundsIn(string strSize)
		{
			AmmoOption objFeed = AmmoOption.AllIn(strSize).First();
			return objFeed.Rounds ?? (objFeed.Feed == "belt" ? BeltRounds : OtherSourceRounds);
		}

		/// <summary>
		/// What the Weapon can be loaded with, empty if there is nothing for it.
		/// </summary>
		/// <param name="objVehicle">Vehicle that has the Weapon, null if the character carries it.</param>
		public IReadOnlyList<Gear> AmmunitionFor(Weapon objWeapon, Vehicle objVehicle)
		{
			if (!objWeapon.RequireAmmo)
				return new[] { _objExternalSource };

			List<Gear> lstAmmo = Within(objVehicle).Where(objGear => IsThere(objGear) && Fits(objGear, objWeapon)).ToList();
			if (objWeapon.CalculatedAmmo(true).ToLower().Contains("external"))
				lstAmmo.Add(_objExternalSource);
			return lstAmmo;
		}

		// The rounds in a used up clip stay, as they count for each clip.
		private static bool IsThere(Gear objAmmo)
		{
			return objAmmo.Quantity > 0 && (objAmmo.Parent == null || objAmmo.Parent.Quantity > 0);
		}

		private static bool Fits(Gear objGear, Weapon objWeapon)
		{
			if (objGear.Category != "Ammunition" || !TakesFrom(objGear.Parent, objWeapon))
				return false;
			XmlNode objWeapons = EntryOf(objGear)?["ammofor"];
			return objWeapons != null && objWeapons.HasChildNodes
				? Names(objWeapons, "category", objWeapon.AmmoCategory) || Names(objWeapons, "weapon", objWeapon.Name)
				: IsMadeFor(objGear, objWeapon.AmmoCategory);
		}

		private static XmlNode EntryOf(Gear objGear)
		{
			return CatalogLookup.Find("gear.xml", "gears/gear", objGear.Name, objGear.Category);
		}

		private static bool Names(XmlNode objWeapons, string strTag, string strName)
		{
			return objWeapons.SelectNodes(strTag).Cast<XmlNode>().Any(objEntry => objEntry.InnerText == strName);
		}

		// A drum holds a belt, a clip fits every Weapon.
		private static bool TakesFrom(Gear objHolder, Weapon objWeapon)
		{
			string strFeed = objHolder == null ? "" : EntryOf(objHolder)?["ammocontainer"]?.GetAttribute("feed") ?? "";
			return strFeed == "" || AmmoOption.AllIn(objWeapon.CalculatedAmmo(true)).Any(objOption => objOption.Feed == strFeed);
		}

		// By name: custom content can lack the field.
		private static bool IsMadeFor(Gear objAmmo, string strCategory)
		{
			switch (strCategory)
			{
				case "Grenade Launchers":
					return objAmmo.Name.StartsWith("Minigrenade:");
				case "Missile Launchers":
					return objAmmo.Name.StartsWith("Missile:") || objAmmo.Name.StartsWith("Rocket:");
				case "Mortar Launchers":
					return objAmmo.Name.StartsWith("Mortar Round:");
				default:
					return objAmmo.Extra == strCategory;
			}
		}

		// The character has ammunition in other Gear at hand as well.
		private IEnumerable<Gear> Within(Vehicle objVehicle)
		{
			return objVehicle != null ? objVehicle.Gear : _objCharacter.Gear.SelectMany(objGear => objGear.Children.Prepend(objGear));
		}

		/// <summary>
		/// Load the Weapon and put the rounds back that were in it.
		/// </summary>
		/// <param name="objVehicle">Vehicle that has the Weapon, null if the character carries it.</param>
		/// <param name="objAmmo">One of the entries of AmmunitionFor.</param>
		/// <param name="intRounds">One of the entries of SizesFor, or fewer if there are not enough.</param>
		public WeaponReload Load(Weapon objWeapon, Vehicle objVehicle, Gear objAmmo, int intRounds)
		{
			List<Gear> lstChanged = new List<Gear>();
			Gear objLeftOver = null;
			Gear objLoaded = Within(objVehicle).FirstOrDefault(objGear => objGear.InternalId == objWeapon.AmmoLoaded);
			int intLeft = objLoaded == null ? 0 : LeftOf(objLoaded, objWeapon, objVehicle);
			if (intLeft > 0)
			{
				// The quantity in a clip counts for each clip, so the rounds cannot go back into it.
				if (IsInClip(objLoaded))
				{
					objLeftOver = objLoaded.Copy();
					objLeftOver.Quantity = intLeft;
					_objCharacter.Gear.Add(objLeftOver);
				}
				else
				{
					objLoaded.Quantity += intLeft;
					lstChanged.Add(objLoaded);
				}
			}

			Gear objStack = null;
			if (IsInClip(objAmmo) && objAmmo.Quantity > intRounds && objAmmo.Parent.Quantity > 1)
			{
				// Only one clip of the stack loses rounds.
				objStack = objAmmo.Parent;
				Gear objOpened = EquipmentMover.SplitWithin(_objCharacter.Gear, objStack, 1);
				objAmmo = objOpened.Children[objStack.Children.IndexOf(objAmmo)];
				lstChanged.Add(objStack);
			}

			objWeapon.AmmoRemaining = objAmmo == _objExternalSource ? intRounds : Take(objAmmo, intRounds, lstChanged);
			objWeapon.AmmoLoaded = objAmmo.InternalId;
			return new WeaponReload(lstChanged, objLeftOver, objStack, objStack == null ? null : objAmmo.Parent);
		}

		// A tank that has been used cannot be put back.
		private static int LeftOf(Gear objLoaded, Weapon objWeapon, Vehicle objVehicle)
		{
			if (!IsTank(objLoaded))
				return objWeapon.AmmoRemaining;
			return SizesFor(objWeapon, objVehicle).Contains(objWeapon.AmmoRemaining) ? 1 : 0;
		}

		// One tank fills the Weapon.
		private static bool IsTank(Gear objAmmo)
		{
			return EntryOf(objAmmo)?["ammotank"] != null;
		}

		private static int Take(Gear objAmmo, int intRounds, ICollection<Gear> lstChanged)
		{
			if (IsTank(objAmmo))
			{
				objAmmo.Quantity--;
				lstChanged.Add(objAmmo);
				return intRounds;
			}

			// A clip without more rounds than that is used up as a whole.
			if (objAmmo.Quantity <= intRounds && IsInClip(objAmmo))
			{
				objAmmo.Parent.Quantity--;
				lstChanged.Add(objAmmo.Parent);
				return objAmmo.Quantity;
			}

			int intTaken = Math.Min(objAmmo.Quantity, intRounds);
			objAmmo.Quantity -= intTaken;
			lstChanged.Add(objAmmo);
			return intTaken;
		}

		private static bool IsInClip(Gear objAmmo)
		{
			return objAmmo.Parent != null
				&& (objAmmo.Parent.Name.StartsWith("Spare Clip") || EntryOf(objAmmo.Parent)?["ammocontainer"] != null);
		}
	}
}
