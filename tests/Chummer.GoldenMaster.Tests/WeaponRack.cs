using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// Weapons and ammunition in every place frmCareer shows a weapon.
	internal sealed class WeaponRack
	{
		internal const string Carried = "carried";
		internal const string Under = "underbarrel";
		internal const string Mounted = "mounted";
		internal const string MountedUnder = "mounted underbarrel";
		internal const string BuiltIn = "built in";

		internal static readonly string[] Places = { Carried, Under, Mounted, MountedUnder, BuiltIn };

		internal readonly Character Character;
		internal readonly Vehicle Van;

		internal WeaponRack(Character character)
		{
			Character = character;
			character.Gear.Clear();
			character.Weapons.Clear();
			character.Vehicles.Clear();
			Van = new Vehicle(character) { Name = "van", Avail = "0", Cost = "0", Accel = "0/0" };
			Van.Mods.Add(new VehicleMod(character) { Name = "Weapon Mount", Avail = "0", Cost = "0" });
			character.Vehicles.Add(Van);
		}

		internal static bool InVehicle(string place)
		{
			return place != Carried && place != Under;
		}

		internal Weapon Add(string place, string name, string ammo, string mode = "SS", string type = "Ranged")
		{
			Weapon weapon = New(name, ammo, mode, type);
			weapon.VehicleMounted = InVehicle(place);
			List<Weapon> holder = place == BuiltIn ? Van.Weapons : InVehicle(place) ? Van.Mods[0].Weapons : Character.Weapons;
			if (place != Under && place != MountedUnder)
			{
				holder.Add(weapon);
				return weapon;
			}
			Weapon rifle = New(name + " rifle", "1", "SS", "Ranged");
			rifle.VehicleMounted = weapon.VehicleMounted;
			rifle.UnderbarrelWeapons.Add(weapon);
			// Otherwise it takes half the rounds.
			weapon.IncludedInWeapon = true;
			weapon.IsUnderbarrelWeapon = true;
			holder.Add(rifle);
			return weapon;
		}

		private Weapon New(string name, string ammo, string mode, string type)
		{
			return new Weapon(Character)
			{
				Name = name, Category = name, Avail = "0", RC = "0", AP = "0", Damage = "1P", Ammo = ammo, Mode = mode, WeaponType = type,
			};
		}

		internal List<Gear> GearFor(string place)
		{
			return InVehicle(place) ? Van.Gear : Character.Gear;
		}

		internal Gear NewGear(string name, int quantity, List<Gear> holder, Gear parent = null)
		{
			Gear gear = new Gear(Character) { Name = name, Category = "Tools", Avail = "0", Cost = "0", Capacity = "0", Quantity = quantity, Parent = parent };
			holder.Add(gear);
			return gear;
		}

		internal static void Select(Form form, string place, Weapon weapon)
		{
			KarmaUndoTests.Pick(form, InVehicle(place) ? "treVehicles" : "treWeapons", weapon.InternalId);
			FormHost.SetClean(form);
		}

		// The control or handler for the place, given the name of the one for carried weapons.
		internal static string For(string place, string name)
		{
			if (!InVehicle(place))
				return name;
			return name.StartsWith("cmsAmmo") ? name.Replace("cmsAmmo", "cmsVehicleAmmo") : name.Replace("Weapon", "VehicleWeapon");
		}

		internal static string Shown(Form form, string place)
		{
			return FormHost.ControlField<Label>(form, For(place, "lblWeaponAmmoRemaining")).Text;
		}

		// The messages of a run, without the buttons: those follow the Windows language.
		internal static string Messages(FormHost.Result result)
		{
			return string.Join(", ", result.DialogTexts.Where(text => !text.EndsWith("-> answered"))
				.Select(text => text.Substring(text.LastIndexOf('[')).Split(']')[0].Substring(1))
				.GroupBy(text => text).Select(same => same.Count() + "x " + same.Key));
		}

		// "place, place: outcome", one part for each outcome.
		internal static string PerPlace(IEnumerable<string> places, Func<string, string> outcome)
		{
			return string.Join(" / ", places.GroupBy(outcome).Select(same => string.Join(", ", same) + ": " + same.Key));
		}
	}
}
