using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What the reload button offers and where the rounds go.
	[Collection(AppHost.Collection)]
	public class WeaponReloadTests
	{
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"mounted | back from a clip",
				"4 of rounds, 3 Spare Clip [20 rounds], 20 other -> 10 of other, 10 other"
			},
			{ "mounted | back into a pack", "4 of rounds, 1 pack [20 rounds], 20 other -> 10 of other, 10 other" },
			{
				"mounted | back on the shelf",
				"4 of rounds, 20 rounds, 20 other -> offers rounds x20 (shelf), other x20 | 10; 10 of other, 24 "
				+ "rounds, 10 other"
			},
			{ "mounted | back to nowhere", "4 of unknown, 20 rounds -> 10 of rounds, 10 rounds" },
			{
				"mounted | back to the last used up",
				"4 of rounds, 0 rounds, 20 other -> 10 of other, 4 rounds, 10 other"
			},
			{ "mounted | back to the same", "4 of rounds, 20 rounds -> 10 of rounds, 14 rounds" },
			{ "mounted | cancelled", "4 of rounds, 20 rounds -> offers rounds x20 | 10, 15; 4 of rounds; clean" },
			{
				"mounted | emptied from a clip",
				"0 of rounds, 3 Spare Clip [20 rounds], 20 other -> 10 of other, 10 other"
			},
			{
				"mounted | external source as well",
				"0, 20 rounds -> offers rounds x20, External Source x1 | 10, 100; 100 of unknown"
			},
			{ "mounted | external source only", "0 -> 100 of unknown" },
			{ "mounted | for another weapon", "0, 9 rounds, 1 pack [9 rounds] -> 0; clean" },
			{ "mounted | in a box in a pack", "0, 1 pack [1 box [30 rounds]] -> 0; clean" },
			{ "mounted | in a clip on the shelf", "0, 3 Spare Clip [10 rounds] -> 0; clean" },
			{ "mounted | in a clip, as many as needed", "0, 3 Spare Clip [10 rounds] -> 0; clean" },
			{ "mounted | in a clip, fewer", "0, 3 Spare Clip [4 rounds] -> 0; clean" },
			{ "mounted | in a clip, more than needed", "0, 3 Spare Clip [30 rounds] -> 0; clean" },
			{ "mounted | in a clip, none of them left", "0, 0 Spare Clip [10 rounds] -> 0; clean" },
			{ "mounted | in a pack, as many as needed", "0, 1 pack [10 rounds] -> 0; clean" },
			{ "mounted | in a pack, fewer", "0, 1 pack [4 rounds] -> 0; clean" },
			{ "mounted | in a pack, more than needed", "0, 1 pack [30 rounds] -> 0; clean" },
			{ "mounted | loose, as many as needed", "0, 10 rounds -> 10 of rounds, 0 rounds" },
			{ "mounted | loose, fewer", "0, 4 rounds -> 4 of rounds, 0 rounds" },
			{ "mounted | loose, more than needed", "0, 30 rounds -> 10 of rounds, 20 rounds" },
			{ "mounted | loose, on the shelf", "0, 30 rounds -> 10 of rounds, 20 rounds" },
			{
				"mounted | messages",
				"1x You do not have any mounted in a pack, more than needed Ammunition remaining!, 1x You do not "
				+ "have any mounted in a pack, as many as needed Ammunition remaining!, 1x You do not have any mounted "
				+ "in a pack, fewer Ammunition remaining!, 1x You do not have any mounted in a clip, more than needed "
				+ "Ammunition remaining!, 1x You do not have any mounted in a clip, as many as needed Ammunition "
				+ "remaining!, 1x You do not have any mounted in a clip, fewer Ammunition remaining!, 1x You do not "
				+ "have any mounted in a clip, none of them left Ammunition remaining!, 1x You do not have any mounted "
				+ "in a clip on the shelf Ammunition remaining!, 1x You do not have any mounted in a box in a pack "
				+ "Ammunition remaining!, 1x You do not have any mounted in a drum, for a belt Ammunition remaining!, "
				+ "1x You do not have any mounted in a drum, for a clip or a belt Ammunition remaining!, 1x You do not "
				+ "have any mounted in a drum, for a clip Ammunition remaining!, 1x You do not have any mounted in a "
				+ "drum, more than needed Ammunition remaining!, 1x You do not have any mounted in a drum, fewer "
				+ "Ammunition remaining!, 1x You do not have any mounted in the last drum, more than needed Ammunition "
				+ "remaining!, 1x You do not have any mounted in a drum, none of them left Ammunition remaining!, 1x "
				+ "You do not have any mounted in a clip on the shelf, more than needed Ammunition remaining!, 1x You "
				+ "do not have any mounted used up Ammunition remaining!, 1x You do not have any mounted for another "
				+ "weapon Ammunition remaining!, 1x You do not have any mounted no ammunition Ammunition remaining!"
			},
			{ "mounted | needs no ammunition", "0, 20 rounds -> offers External Source x1 | 10, 15; 10 of unknown" },
			{ "mounted | no ammunition", "0, 9 rounds, 1 pack [9 rounds] -> 0; clean" },
			{ "mounted | nothing to give back", "0 of rounds, 20 rounds -> 10 of rounds, 10 rounds" },
			{ "mounted | second size", "0, 20 rounds -> offers rounds x20 | 10, 15; 15 of rounds, 5 rounds" },
			{ "mounted | second slot", "0, 20 rounds -> 10 of rounds, 10 rounds" },
			{ "mounted | used up", "0, 0 rounds, 1 pack [0 rounds] -> 0; clean" },
			{
				"mounted | with a plugin and a location",
				"0, 20 rounds [1 chip], 1 pack [20 rounds] -> offers rounds x20 (shelf) [chip] | 10, 15; 10 of "
				+ "rounds, 10 rounds [1 chip]"
			},
			{ "mounted | Grenade Launchers", "2 of Minigrenade: Gas, 6 Minigrenade: Gas" },
			{
				"mounted | Missile Launchers",
				"offers Missile: Gas x8, Rocket: Gas x8 | 2; 2 of Rocket: Gas, 6 Rocket: Gas"
			},
			{ "mounted | Mortar Launchers", "2 of Mortar Round: Gas, 6 Mortar Round: Gas" },
			{
				"carried | back from a clip",
				"4 of rounds, 3 Spare Clip [20 rounds], 20 other -> offers rounds x20 (Spare Clip), other x20 | 10; "
				+ "10 of other, 10 other, 4 rounds"
			},
			{
				"carried | back into a pack",
				"4 of rounds, 1 pack [20 rounds], 20 other -> offers rounds x20 (pack), other x20 | 10; 10 of other, "
				+ "1 pack [24 rounds], 10 other"
			},
			{
				"carried | back on the shelf",
				"4 of rounds, 20 rounds, 20 other -> offers rounds x20 (shelf), other x20 | 10; 10 of other, 24 "
				+ "rounds, 10 other"
			},
			{ "carried | back to nowhere", "4 of unknown, 20 rounds -> 10 of rounds, 10 rounds" },
			{
				"carried | back to the last used up",
				"4 of rounds, 0 rounds, 20 other -> 10 of other, 4 rounds, 10 other"
			},
			{ "carried | back to the same", "4 of rounds, 20 rounds -> 10 of rounds, 14 rounds" },
			{ "carried | cancelled", "4 of rounds, 20 rounds -> offers rounds x20 | 10, 15; 4 of rounds; clean" },
			{
				"carried | emptied from a clip",
				"0 of rounds, 3 Spare Clip [20 rounds], 20 other -> offers rounds x20 (Spare Clip), other x20 | 10; "
				+ "10 of other, 10 other"
			},
			{
				"carried | external source as well",
				"0, 20 rounds -> offers rounds x20, External Source x1 | 10, 100; 100 of unknown"
			},
			{ "carried | external source only", "0 -> 100 of unknown" },
			{ "carried | for another weapon", "0, 9 rounds, 1 pack [9 rounds] -> 0; clean" },
			{ "carried | in a box in a pack", "0, 1 pack [1 box [30 rounds]] -> 0; clean" },
			{
				"carried | in a clip on the shelf",
				"0, 3 Spare Clip [10 rounds] -> 10 of rounds, 2 Spare Clip [10 rounds]"
			},
			{
				"carried | in a clip, as many as needed",
				"0, 3 Spare Clip [10 rounds] -> 10 of rounds, 2 Spare Clip [10 rounds]"
			},
			{ "carried | in a clip, fewer", "0, 3 Spare Clip [4 rounds] -> 4 of rounds, 2 Spare Clip [4 rounds]" },
			{
				"carried | in a clip, more than needed",
				"0, 3 Spare Clip [30 rounds] -> 10 of rounds, 2 Spare Clip [30 rounds], 1 Spare Clip [20 rounds]"
			},
			{ "carried | in a clip, none of them left", "0, 0 Spare Clip [10 rounds] -> 0; clean" },
			{ "carried | in a pack, as many as needed", "0, 1 pack [10 rounds] -> 10 of rounds, 1 pack [0 rounds]" },
			{ "carried | in a pack, fewer", "0, 1 pack [4 rounds] -> 4 of rounds, 1 pack [0 rounds]" },
			{ "carried | in a pack, more than needed", "0, 1 pack [30 rounds] -> 10 of rounds, 1 pack [20 rounds]" },
			{ "carried | loose, as many as needed", "0, 10 rounds -> 10 of rounds, 0 rounds" },
			{ "carried | loose, fewer", "0, 4 rounds -> 4 of rounds, 0 rounds" },
			{ "carried | loose, more than needed", "0, 30 rounds -> 10 of rounds, 20 rounds" },
			{ "carried | loose, on the shelf", "0, 30 rounds -> 10 of rounds, 20 rounds" },
			{
				"carried | messages",
				"1x You do not have any carried in a clip, none of them left Ammunition remaining!, 1x You do not "
				+ "have any carried in a box in a pack Ammunition remaining!, 1x You do not have any carried in a "
				+ "drum, for a clip Ammunition remaining!, 1x You do not have any carried in a drum, none of them left "
				+ "Ammunition remaining!, 1x You do not have any carried used up Ammunition remaining!, 1x You do not "
				+ "have any carried for another weapon Ammunition remaining!, 1x You do not have any carried no "
				+ "ammunition Ammunition remaining!"
			},
			{ "carried | needs no ammunition", "0, 20 rounds -> offers External Source x1 | 10, 15; 10 of unknown" },
			{ "carried | no ammunition", "0, 9 rounds, 1 pack [9 rounds] -> 0; clean" },
			{ "carried | nothing to give back", "0 of rounds, 20 rounds -> 10 of rounds, 10 rounds" },
			{ "carried | second size", "0, 20 rounds -> offers rounds x20 | 10, 15; 15 of rounds, 5 rounds" },
			{ "carried | second slot", "0, 20 rounds -> 10 of rounds, 10 rounds" },
			{ "carried | used up", "0, 0 rounds, 1 pack [0 rounds] -> 0; clean" },
			{
				"carried | with a plugin and a location",
				"0, 20 rounds [1 chip], 1 pack [20 rounds] -> offers rounds x20 (shelf) [chip], rounds x20 (pack @ "
				+ "shelf) | 10, 15; 10 of rounds, 10 rounds [1 chip]"
			},
			{
				"carried | Grenade Launchers",
				"offers Minigrenade: Gas x5 (pack), Minigrenade: Gas x8 | 2; 2 of Minigrenade: Gas, 1 pack [3 "
				+ "Minigrenade: Gas, 5 Missile: Gas, 5 Rocket: Gas, 5 Mortar Round: Gas, 5 Ammo: Gas]"
			},
			{
				"carried | Missile Launchers",
				"offers Missile: Gas x5 (pack), Rocket: Gas x5 (pack), Missile: Gas x8, Rocket: Gas x8 | 2; 2 of "
				+ "Rocket: Gas, 1 pack [5 Minigrenade: Gas, 5 Missile: Gas, 3 Rocket: Gas, 5 Mortar Round: Gas, 5 "
				+ "Ammo: Gas]"
			},
			{
				"carried | Mortar Launchers",
				"offers Mortar Round: Gas x5 (pack), Mortar Round: Gas x8 | 2; 2 of Mortar Round: Gas, 1 pack [5 "
				+ "Minigrenade: Gas, 5 Missile: Gas, 5 Rocket: Gas, 3 Mortar Round: Gas, 5 Ammo: Gas]"
			},
			{ "mounted | a tank", "0, 2 Flamethrower Tank -> 10 of Flamethrower Tank, 1 Flamethrower Tank" },
			{
				"mounted | a tank for a full one",
				"10 of Flamethrower Tank, 2 Flamethrower Tank -> 10 of Flamethrower Tank"
			},
			{
				"mounted | a tank for a part of one",
				"4 of Flamethrower Tank, 2 Flamethrower Tank -> 10 of Flamethrower Tank, 1 Flamethrower Tank"
			},
			{ "mounted | in a drum, for a belt", "0, 3 Ammo Drum/Box [100 rounds] -> 0; clean" },
			{ "mounted | in a drum, for a clip", "0, 3 Ammo Drum/Box [100 rounds] -> 0; clean" },
			{ "mounted | in a drum, for a clip or a belt", "0, 3 Ammo Drum/Box [250 rounds] -> 0; clean" },
			{ "carried | a tank", "0, 2 Flamethrower Tank -> 10 of Flamethrower Tank, 1 Flamethrower Tank" },
			{
				"carried | a tank for a full one",
				"10 of Flamethrower Tank, 2 Flamethrower Tank -> 10 of Flamethrower Tank"
			},
			{
				"carried | a tank for a part of one",
				"4 of Flamethrower Tank, 2 Flamethrower Tank -> 10 of Flamethrower Tank, 1 Flamethrower Tank"
			},
			{
				"carried | in a drum, for a belt",
				"0, 3 Ammo Drum/Box [100 rounds] -> 100 of rounds, 2 Ammo Drum/Box [100 rounds]"
			},
			{ "carried | in a drum, for a clip", "0, 3 Ammo Drum/Box [100 rounds] -> 0; clean" },
			{
				"carried | in a drum, for a clip or a belt",
				"0, 3 Ammo Drum/Box [250 rounds] -> offers rounds x250 (Ammo Drum/Box) | 10, 250; 250 of rounds, 2 "
				+ "Ammo Drum/Box [250 rounds]"
			},
			{ "mounted | loose, as in the data", "0, 30 Ammo: Arrow -> 10 of Ammo: Arrow, 20 Ammo: Arrow" },
			{ "carried | loose, as in the data", "0, 30 Ammo: Arrow -> 10 of Ammo: Arrow, 20 Ammo: Arrow" },
			{ "mounted | in a clip on the shelf, more than needed", "0, 3 Spare Clip [30 rounds] -> 0; clean" },
			{ "mounted | in a drum, fewer", "0, 3 Ammo Drum/Box [100 rounds] -> 0; clean" },
			{ "mounted | in a drum, more than needed", "0, 3 Ammo Drum/Box [100 rounds] -> 0; clean" },
			{ "mounted | in a drum, none of them left", "0, 0 Ammo Drum/Box [100 rounds] -> 0; clean" },
			{ "mounted | in the last drum, more than needed", "0, 1 Ammo Drum/Box [100 rounds] -> 0; clean" },
			{
				"carried | in a clip on the shelf, more than needed",
				"0, 3 Spare Clip [30 rounds] -> 10 of rounds, 2 Spare Clip [30 rounds], 1 Spare Clip [20 rounds]"
			},
			{
				"carried | in a drum, fewer",
				"0, 3 Ammo Drum/Box [100 rounds] -> 100 of rounds, 2 Ammo Drum/Box [100 rounds]"
			},
			{
				"carried | in a drum, more than needed",
				"0, 3 Ammo Drum/Box [100 rounds] -> 50 of rounds, 2 Ammo Drum/Box [100 rounds], 1 Ammo Drum/Box [50 "
				+ "rounds]"
			},
			{ "carried | in a drum, none of them left", "0, 0 Ammo Drum/Box [100 rounds] -> 0; clean" },
			{
				"carried | in the last drum, more than needed",
				"0, 1 Ammo Drum/Box [100 rounds] -> 50 of rounds, 1 Ammo Drum/Box [50 rounds]"
			},
		};

		// Weapons and ammunition of one case are of a kind that no other case has.
		private sealed class Case
		{
			private readonly WeaponRack rack;
			private readonly string name;
			private readonly string place;
			private readonly List<Gear> own = new List<Gear>();
			private readonly int choice;
			private readonly bool cancelled;
			private readonly HashSet<string> before;
			internal readonly Weapon Weapon;
			private string offered = "";

			internal Case(WeaponRack rack, string place, string name, Tuple<string, int, Action<Case>> setup)
			{
				this.rack = rack;
				this.name = place + " " + name;
				this.place = place;
				choice = Math.Max(setup.Item2, 0);
				cancelled = setup.Item2 < 0;
				Weapon = rack.Add(place, name.EndsWith("Launchers") ? name : this.name, setup.Item1);
				setup.Item3(this);
				before = new HashSet<string>(Everything().Select(gear => gear.InternalId));
			}

			internal Gear Rounds(int quantity, Gear holder = null, string called = "rounds")
			{
				Gear rounds = Item(called, quantity, holder);
				rounds.Category = "Ammunition";
				rounds.Extra = Weapon.Category;
				return rounds;
			}

			internal Gear Drums(int quantity = 3)
			{
				Gear drums = Item("Ammo Drum/Box", quantity);
				drums.Category = "Ammunition";
				return drums;
			}

			internal Gear Tanks(int quantity)
			{
				Weapon.Category = "Flamethrowers";
				Gear tanks = Rounds(quantity, null, "Flamethrower Tank");
				tanks.Extra = "";
				return tanks;
			}

			internal Gear Item(string called, int quantity, Gear holder = null)
			{
				Gear item = rack.NewGear(called, quantity, holder == null ? rack.GearFor(place) : holder.Children, holder);
				own.Add(item);
				return item;
			}

			internal void Modify(string mod)
			{
				rack.AddMod(Weapon, mod);
			}

			internal Gear OnTheShelf(Gear gear)
			{
				gear.Location = "shelf";
				List<string> locations = WeaponRack.InVehicle(place) ? rack.Van.Locations : rack.Character.Locations;
				if (!locations.Contains(gear.Location))
					locations.Add(gear.Location);
				return gear;
			}

			internal void Load(int rounds, Gear ammo)
			{
				Weapon.AmmoRemaining = rounds;
				Weapon.AmmoLoaded = ammo == null ? Guid.NewGuid().ToString() : ammo.InternalId;
			}

			internal bool Answer(Form dialog)
			{
				return FormHost.Confirm<frmReload>(dialog, () =>
				{
					ComboBox ammo = FormHost.ControlField<ComboBox>(dialog, "cboAmmo");
					ComboBox count = FormHost.ControlField<ComboBox>(dialog, "cboType");
					offered = "offers " + string.Join(", ", FormHost.ListItems(ammo).Select(item => item.Name)) + " | "
						+ string.Join(", ", count.Items.Cast<object>()) + "; ";
					ammo.SelectedIndex = Math.Min(choice, ammo.Items.Count - 1);
					count.SelectedIndex = Math.Min(choice, count.Items.Count - 1);
				}, cancelled ? "cmdCancel_Click" : "cmdOK_Click");
			}

			internal string Reload(Form form)
			{
				string start = IsLauncher(Weapon.Name) ? "" : State(gear => true) + " -> ";
				Dictionary<Gear, string> described = own.ToDictionary(gear => gear, Describe);
				WeaponRack.Select(form, place, Weapon);
				string error = "";
				try
				{
					FormHost.Click(form, WeaponRack.For(place, "cmdReloadWeapon_Click"));
				}
				catch (TargetInvocationException thrown)
				{
					error = "; throws " + thrown.InnerException.GetType().Name;
				}
				string wrong = string.Join(", ", Wrong(form));
				return start + offered + State(gear => !described.ContainsKey(gear) || described[gear] != Describe(gear))
					+ (FormHost.IsDirty(form) ? "" : "; clean") + (wrong == "" ? "" : "; shown wrong: " + wrong) + error;
			}

			// Loaded, then the gear.
			private string State(Func<Gear, bool> isShown)
			{
				Gear loaded = Everything().FirstOrDefault(gear => gear.InternalId == Weapon.AmmoLoaded);
				return Weapon.AmmoRemaining + (loaded != null ? " of " + loaded.Name : Weapon.AmmoLoaded == Guid.Empty.ToString() ? "" : " of unknown")
					+ string.Concat(own.Where(gear => gear.Parent == null).Concat(Added()).Where(isShown).Select(gear => ", " + Describe(gear)));
			}

			private IEnumerable<Gear> Everything()
			{
				return CommonFunctions.WithPlugins(rack.GearFor(place));
			}

			private Gear[] Added()
			{
				return before == null ? new Gear[0] : rack.GearFor(place)
					.Where(gear => !before.Contains(gear.InternalId) && gear.Children.Prepend(gear).Any(part => part.Extra == Weapon.Category)).ToArray();
			}

			private static string Describe(Gear gear)
			{
				return gear.Quantity + " " + gear.Name + (gear.Children.Count == 0 ? "" : " [" + string.Join(", ", gear.Children.Select(Describe)) + "]");
			}

			private IEnumerable<string> Wrong(Form form)
			{
				foreach (Gear gear in own.Concat(Added()))
				{
					TreeNode node = KarmaUndoTests.Node(form, WeaponRack.InVehicle(place) ? "treVehicles" : "treGear", gear.InternalId);
					if (node.Text != gear.DisplayName)
						yield return node.Text + " instead of " + gear.DisplayName;
					if (gear.Location != "" && node.Parent.Text != gear.Location)
						yield return gear.DisplayName + " in " + node.Parent.Text;
				}
				string shown = WeaponRack.Shown(form, place);
				if (shown != Weapon.AmmoRemaining.ToString())
					yield return shown + " rounds";
			}
		}

		private static Tuple<string, int, Action<Case>> With(string ammo, int choice, Action<Case> prepare)
		{
			return Tuple.Create(ammo, choice, prepare);
		}

		// The number is the entry to choose in both lists, -1 cancels.
		private static readonly Dictionary<string, Tuple<string, int, Action<Case>>> Cases = new Dictionary<string, Tuple<string, int, Action<Case>>>
		{
			{ "loose, more than needed", With("10(c)", 0, own => own.Rounds(30)) },
			{ "loose, as many as needed", With("10(c)", 0, own => own.Rounds(10)) },
			{ "loose, fewer", With("10(c)", 0, own => own.Rounds(4)) },
			{ "loose, as in the data", With("10(c)", 0, own => own.Rounds(30, null, "Ammo: Arrow")) },
			{ "loose, on the shelf", With("10(c)", 0, own => own.OnTheShelf(own.Rounds(30))) },
			{ "in a pack, more than needed", With("10(c)", 0, own => own.Rounds(30, own.Item("pack", 1))) },
			{ "in a pack, as many as needed", With("10(c)", 0, own => own.Rounds(10, own.Item("pack", 1))) },
			{ "in a pack, fewer", With("10(c)", 0, own => own.Rounds(4, own.Item("pack", 1))) },
			{ "in a clip, more than needed", With("10(c)", 0, own => own.Rounds(30, own.Item("Spare Clip", 3))) },
			{ "in a clip, as many as needed", With("10(c)", 0, own => own.Rounds(10, own.Item("Spare Clip", 3))) },
			{ "in a clip, fewer", With("10(c)", 0, own => own.Rounds(4, own.Item("Spare Clip", 3))) },
			{ "in a clip, none of them left", With("10(c)", 0, own => own.Rounds(10, own.Item("Spare Clip", 0))) },
			{ "in a clip on the shelf", With("10(c)", 0, own => own.Rounds(10, own.OnTheShelf(own.Item("Spare Clip", 3)))) },
			{ "in a box in a pack", With("10(c)", 0, own => own.Rounds(30, own.Item("box", 1, own.Item("pack", 1)))) },
			{ "in a drum, for a belt", With("100(belt)", 0, own => own.Rounds(100, own.Drums())) },
			{ "in a drum, for a clip or a belt", With("10(c) or belt", 1, own => own.Rounds(250, own.Drums())) },
			{ "in a drum, for a clip", With("10(c)", 0, own => own.Rounds(100, own.Drums())) },
			{ "in a drum, more than needed", With("50(belt)", 0, own => own.Rounds(100, own.Drums())) },
			{ "in a drum, fewer", With("belt", 0, own => own.Rounds(100, own.Drums())) },
			{ "in the last drum, more than needed", With("50(belt)", 0, own => own.Rounds(100, own.Drums(1))) },
			{ "in a drum, none of them left", With("100(belt)", 0, own => own.Rounds(100, own.Drums(0))) },
			{ "in a clip on the shelf, more than needed", With("10(c)", 0, own => own.Rounds(30, own.OnTheShelf(own.Item("Spare Clip", 3)))) },
			{ "a tank", With("10", 0, own => own.Tanks(2)) },
			{ "a tank for a full one", With("10", 0, own => own.Load(10, own.Tanks(2))) },
			{ "a tank for a part of one", With("10", 0, own => own.Load(4, own.Tanks(2))) },
			{ "used up", With("10(c)", 0, own => { own.Rounds(0); own.Rounds(0, own.Item("pack", 1)); }) },
			{ "for another weapon", With("10(c)", 0, own => { own.Rounds(9).Extra = "other"; own.Rounds(9, own.Item("pack", 1)).Extra = "other"; }) },
			{ "no ammunition", With("10(c)", 0, own => { own.Rounds(9).Category = "Tools"; own.Rounds(9, own.Item("pack", 1)).Category = "Tools"; }) },
			{ "back to the same", With("10(c)", 0, own => own.Load(4, own.Rounds(20))) },
			{ "back to the last used up", With("10(c)", 0, own => { own.Load(4, own.Rounds(0)); own.Rounds(20, null, "other"); }) },
			{ "back on the shelf", With("10(c)", 1, own => { own.Load(4, own.OnTheShelf(own.Rounds(20))); own.Rounds(20, null, "other"); }) },
			{ "back into a pack", With("10(c)", 1, own => { own.Load(4, own.Rounds(20, own.Item("pack", 1))); own.Rounds(20, null, "other"); }) },
			{ "back from a clip", With("10(c)", 1, own => { own.Load(4, own.Rounds(20, own.Item("Spare Clip", 3))); own.Rounds(20, null, "other"); }) },
			{ "back to nowhere", With("10(c)", 0, own => { own.Load(4, null); own.Rounds(20); }) },
			{ "nothing to give back", With("10(c)", 0, own => own.Load(0, own.Rounds(20))) },
			{ "emptied from a clip", With("10(c)", 1, own => { own.Load(0, own.Rounds(20, own.Item("Spare Clip", 3))); own.Rounds(20, null, "other"); }) },
			{ "cancelled", With("10(c) or 15(c)", -1, own => own.Load(4, own.Rounds(20))) },
			{ "second size", With("10(c) or 15(c)", 1, own => own.Rounds(20)) },
			{ "second slot", With("2x10(c)", 0, own => { own.Load(4, own.Rounds(20)); own.Weapon.ActiveAmmoSlot = 2; }) },
			{ "with a plugin and a location", With("10(c) or 15(c)", 0, own =>
				{ own.Item("chip", 1, own.OnTheShelf(own.Rounds(20))); own.Rounds(20, own.OnTheShelf(own.Item("pack", 1))); }) },
			{ "external source as well", With("10(c) or external source", 1, own => own.Rounds(20)) },
			{ "external source only", With("external source", 0, own => { }) },
			{ "needs no ammunition", With("10(c) or 15(c)", 0, own => { own.Rounds(20); own.Weapon.RequireAmmo = false; }) },
			{ "Grenade Launchers", With("2(m)", 0, Kinds) },
			{ "Missile Launchers", With("2(m)", 1, Kinds) },
			{ "Mortar Launchers", With("2(m)", 0, Kinds) },
		};

		// Launchers go by the name of the ammunition.
		private static void Kinds(Case own)
		{
			Gear pack = own.Item("pack", 1);
			foreach (string name in new[] { "Minigrenade: Gas", "Missile: Gas", "Rocket: Gas", "Mortar Round: Gas", "Ammo: Gas" })
			{
				own.Rounds(8, null, name).Extra = "";
				own.Rounds(5, pack, name).Extra = "";
			}
			own.Rounds(8, null, "Minigrenade: No Ammunition").Category = "Tools";
		}

		private static bool IsLauncher(string name)
		{
			return name.EndsWith("Launchers");
		}

		// The ammunition of one of these would show in the case of another.
		private static bool IsAlone(string name)
		{
			return IsLauncher(name) || name.StartsWith("a tank");
		}

		[Theory]
		[InlineData(WeaponRack.Carried, false)]
		[InlineData(WeaponRack.Mounted, false)]
		[InlineData(WeaponRack.Carried, true)]
		[InlineData(WeaponRack.Mounted, true)]
		public void WhereTheRoundsGo(string place, bool alone)
		{
			Dictionary<string, string> actual = new Dictionary<string, string>();
			foreach (string[] names in alone ? Cases.Keys.Where(IsAlone).Select(name => new[] { name }).ToArray()
				: new[] { Cases.Keys.Where(name => !IsAlone(name)).ToArray() })
			{
				string messages = Run(new[] { place }, names, name => Cases[name], actual);
				if (messages != "")
					actual.Add(place + " | messages", messages);
			}

			PinnedLines.AssertEqual("reloading", Pinned.Where(pair => pair.Key.StartsWith(place + " | ")
				&& IsAlone(pair.Key.Substring(place.Length + 3)) == alone).ToDictionary(pair => pair.Key, pair => pair.Value), actual);
		}

		private static string Run(string[] places, string[] names, Func<string, Tuple<string, int, Action<Case>>> setup,
			Dictionary<string, string> actual)
		{
			Dictionary<string, Case> cases = null;
			Case current = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				foreach (KeyValuePair<string, Case> pair in cases)
				{
					current = pair.Value;
					actual.Add(pair.Key, current.Reload(form));
				}
			}, dialog => current.Answer(dialog), character =>
			{
				WeaponRack rack = new WeaponRack(character);
				cases = places.SelectMany(place => names.Select(name => new { place, name }))
					.ToDictionary(own => own.place + " | " + own.name, own => new Case(rack, own.place, own.name, setup(own.name)));
			});
			return WeaponRack.Messages(result);
		}

		private const string AnotherClip = ", another clip";

		private static readonly Dictionary<string, string> Sizes = new Dictionary<string, string>
		{
			{ "10", "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{
				"10(battery) or external",
				"carried, underbarrel, mounted, mounted underbarrel, built in: offers 10, 100; 100 of unknown"
			},
			{ "10(c)", "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{ "10(c) + Energy", "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{
				"10(c) or 100(belt)",
				"carried, underbarrel, mounted, mounted underbarrel, built in: offers 10, 100; 100 of unknown"
			},
			{
				"10(c) or 15(c)",
				"carried, underbarrel, mounted, mounted underbarrel, built in: offers 10, 15; 15 of unknown"
			},
			{
				"10(c) or belt",
				"carried, underbarrel: offers 10, 250; 250 of unknown / mounted, mounted underbarrel, built in: 10 "
				+ "of unknown"
			},
			{
				"10(c) or external source",
				"carried, underbarrel, mounted, mounted underbarrel, built in: offers 10, 100; 100 of unknown"
			},
			{ "10(c)/15(c)", "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{ "15(c)x2", "carried, underbarrel, mounted, mounted underbarrel, built in: 15 of unknown" },
			{ "15(c)x3", "carried, underbarrel, mounted, mounted underbarrel, built in: 15 of unknown" },
			{ "15(c)x4", "carried, underbarrel, mounted, mounted underbarrel, built in: 15 of unknown" },
			{ "2x10(c)", "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{
				"2x10(c) or external source",
				"carried, underbarrel, mounted, mounted underbarrel, built in: offers 10, 100; 100 of unknown"
			},
			{
				"2x10(d) or 2x15(d)",
				"carried, underbarrel, mounted, mounted underbarrel, built in: offers 10, 15; 15 of unknown"
			},
			{ "10(c)" + AnotherClip, "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{ "4x10(ml)" + AnotherClip, "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{ "belt" + AnotherClip, "carried, underbarrel, mounted, mounted underbarrel, built in: 250 of unknown" },
			{ "external source" + AnotherClip, "carried, underbarrel, mounted, mounted underbarrel, built in: 100 of unknown" },
			{ "3x10(c)", "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{ "4x10(c)", "carried, underbarrel, mounted, mounted underbarrel, built in: 10 of unknown" },
			{
				"50(box) or belt",
				"carried, underbarrel: offers 50, 250; 250 of unknown / mounted, mounted underbarrel, built in: 50 "
				+ "of unknown"
			},
			{ "Special", "carried, underbarrel, mounted, mounted underbarrel, built in: 100 of unknown" },
			{ "belt", "carried, underbarrel, mounted, mounted underbarrel, built in: 250 of unknown" },
			{ "external source", "carried, underbarrel, mounted, mounted underbarrel, built in: 100 of unknown" },
		};

		// Clips and drums count their rounds for each piece of the stack.
		[Theory]
		[InlineData("Ammo Drum/Box", 3, "100(belt)", "100, 100, 100")]
		[InlineData("Ammo Drum/Box", 3, "belt", "100, 100, 100")]
		[InlineData("Ammo Drum/Box", 2, "50(belt)", "50, 50, 50, 50")]
		[InlineData("Ammo Drum/Box", 1, "60(belt)", "60, 40")]
		[InlineData("Spare Clip", 2, "60(c)", "60, 40, 60, 40")]
		[InlineData("Spare Clip", 0, "100(c)", "")]
		public void AStackIsLoadedUntilItsRoundsAreGone(string holder, int quantity, string ammo, string expected)
		{
			Character character = new Character();
			WeaponLoader loader = new WeaponLoader(character);
			Gear stack = ProbeObjects.AddPlainGear(character, holder, quantity, character.Gear);
			stack.Category = "Ammunition";
			Gear rounds = ProbeObjects.AddPlainGear(character, "rounds", 100, stack.Children);
			rounds.Parent = stack;
			rounds.Category = "Ammunition";
			rounds.Extra = "belts";
			Weapon weapon = ProbeObjects.PlainWeapon(character, "gun", "belts", ammo);
			weapon.RequireAmmo = true;

			List<int> loaded = new List<int>();
			for (IReadOnlyList<Gear> offered = loader.AmmunitionFor(weapon, null); offered.Count > 0 && loaded.Count < 9; offered = loader.AmmunitionFor(weapon, null))
			{
				loader.Load(weapon, null, offered.Last(), WeaponLoader.SizesFor(weapon, null).First());
				loaded.Add(weapon.AmmoRemaining);
				weapon.AmmoRemaining = 0;
			}

			Assert.Equal(expected, string.Join(", ", loaded));
		}

		// The weapon shows its ammunition in the language of the program.
		[Fact]
		public void TheExternalSourceIsOfferedInEveryLanguage()
		{
			Assert.Equal(new[] { "External Source" }, TranslatedLoad.InLanguage<Worker>("de", worker => worker.Offered()));
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] Offered()
			{
				Character character = new Character();
				return new WeaponLoader(character).AmmunitionFor(new Weapon(character) { Ammo = "10(c) or external source" }, null)
					.Select(gear => gear.Name).ToArray();
			}
		}

		// Every form of the field in weapons.xml, and those that modifications make of it.
		[Fact]
		public void HowManyRoundsAWeaponTakes()
		{
			string[] texts =
			{
				"10", "10(c)", "10(c) or 15(c)", "10(c)/15(c)", "10(c) or 100(belt)", "10(c) or belt", "50(box) or belt", "belt", "Special",
				"10(c) + Energy", "external source", "10(c) or external source", "2x10(c) or external source", "10(battery) or external",
				"2x10(c)", "3x10(c)", "4x10(c)", "2x10(d) or 2x15(d)", "15(c)x2", "15(c)x3", "15(c)x4",
				"10(c)" + AnotherClip, "4x10(ml)" + AnotherClip, "belt" + AnotherClip, "external source" + AnotherClip,
			};
			Dictionary<string, string> actual = new Dictionary<string, string>();
			Run(WeaponRack.Places, texts, text => With(text.Replace(AnotherClip, ""), 1, own =>
			{
				own.Weapon.RequireAmmo = false;
				if (text.EndsWith(AnotherClip))
					own.Modify("Additional Clip");
			}), actual);

			PinnedLines.AssertEqual("sizes", Sizes, texts.ToDictionary(text => text,
				text => WeaponRack.PerPlace(WeaponRack.Places, place =>
					actual[place + " | " + text].Replace("0 -> ", "").Replace("External Source x1 | ", ""))));
		}
	}
}
