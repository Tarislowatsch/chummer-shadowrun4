using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What frmCareer offers for the ammunition of the selected weapon.
	[Collection(AppHost.Collection)]
	public class WeaponButtonTests
	{
		private static readonly string[] Modes = { "SingleShot", "ShortBurst", "LongBurst", "FullBurst", "SuppressiveFire" };

		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{
				"BF",
				"carried, underbarrel, mounted, mounted underbarrel, built in: Fire+Reload (Short Burst (3 bullets)) "
				+ "0; Slot 1 Empty -> 1"
			},
			{
				"FA",
				"carried, underbarrel, mounted, mounted underbarrel, built in: Fire+Reload (Short Burst (3 bullets), "
				+ "Long Burst (6 bullets), Full Burst (10 bullets), Suppressive Fire (20 bullets)) 0; Slot 1 Empty -> 1"
			},
			{
				"SA",
				"carried, underbarrel, mounted, mounted underbarrel, built in: Fire+Reload (Single Shot (1 bullet)) "
				+ "0; Slot 1 Empty -> 1"
			},
			{
				"SA/BF/FA",
				"carried, underbarrel, mounted, mounted underbarrel, built in: Fire+Reload (Single Shot (1 bullet), "
				+ "Short Burst (3 bullets), Long Burst (6 bullets), Full Burst (10 bullets), Suppressive Fire (20 "
				+ "bullets)) 0; Slot 1 Empty -> 1"
			},
			{
				"SS",
				"carried, underbarrel, mounted, mounted underbarrel, built in: Fire+Reload (Single Shot (1 bullet)) "
				+ "0; Slot 1 Empty -> 1"
			},
			{
				"four slots",
				"carried, underbarrel, mounted, mounted underbarrel, built in: Fire+Reload (Single Shot (1 bullet)) "
				+ "2; Slot 1 rounds [chip, tracer], Slot 2 inside, Slot 3 External Source, Slot 4 Empty -> 2"
			},
			{ "melee", "carried, underbarrel, mounted, mounted underbarrel, built in: nothing" },
			{
				"melee with rounds",
				"carried, underbarrel, mounted, mounted underbarrel, built in: Fire+Reload (Single Shot (1 bullet)) "
				+ "0; Slot 1 Empty -> 1"
			},
			{ "no rounds", "carried, underbarrel, mounted, mounted underbarrel, built in: nothing" },
			{
				"no rounds, but a clip for them",
				"carried, underbarrel, mounted, mounted underbarrel, built in: Fire+Reload (Single Shot (1 bullet)) "
				+ "0; Slot 1 Empty -> 1"
			},
		};

		// Type, modes, ammo, and what is loaded.
		private static readonly Dictionary<string, Func<WeaponRack, string, string, Weapon>> Weapons
			= new Dictionary<string, Func<WeaponRack, string, string, Weapon>>
		{
			{ "SS", (rack, place, name) => rack.Add(place, name, "10(c)", "SS") },
			{ "SA", (rack, place, name) => rack.Add(place, name, "10(c)", "SA") },
			{ "BF", (rack, place, name) => rack.Add(place, name, "10(c)", "BF") },
			{ "FA", (rack, place, name) => rack.Add(place, name, "10(c)", "FA") },
			{ "SA/BF/FA", (rack, place, name) => rack.Add(place, name, "10(c)", "SA/BF/FA") },
			{ "no rounds", (rack, place, name) => rack.Add(place, name, "0", "SS") },
			{ "no rounds, but a clip for them", (rack, place, name) =>
			{
				Weapon weapon = rack.Add(place, name, "0", "SS");
				rack.AddMod(weapon, "clip", "8(cy)");
				return weapon;
			} },
			{ "melee", (rack, place, name) => rack.Add(place, name, "0", "", "Melee") },
			{ "melee with rounds", (rack, place, name) => rack.Add(place, name, "10", "", "Melee") },
			{ "four slots", (rack, place, name) =>
			{
				Weapon weapon = rack.Add(place, name, "4x10(c)");
				Gear loaded = rack.NewGear("rounds", 5, rack.GearFor(place));
				Gear holder = rack.NewGear("holder", 1, rack.GearFor(place));
				Gear inside = rack.NewGear("inside", 5, holder.Children, holder);
				rack.NewGear("chip", 1, loaded.Children, loaded);
				rack.NewGear("tracer", 1, loaded.Children, loaded);
				string[] ids = { loaded.InternalId, inside.InternalId, Guid.NewGuid().ToString() };
				for (int i = 0; i < ids.Length; i++)
				{
					weapon.ActiveAmmoSlot = i + 1;
					weapon.AmmoLoaded = ids[i];
					weapon.AmmoRemaining = i + 1;
				}
				weapon.ActiveAmmoSlot = 2;
				return weapon;
			} },
		};

		[Fact]
		public void WhatASelectedWeaponOffers()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>();
			Dictionary<string, Weapon> weapons = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				foreach (string kind in Weapons.Keys)
					actual.Add(kind, WeaponRack.PerPlace(WeaponRack.Places, place =>
					{
						// What this one leaves behind must not count.
						WeaponRack.Select(form, place, weapons[place + "SS"]);
						WeaponRack.Select(form, place, weapons[place + kind]);
						return Offered(form, place);
					}));
			}, null, character =>
			{
				WeaponRack rack = new WeaponRack(character);
				weapons = Weapons.Keys.SelectMany(kind => WeaponRack.Places.Select(place => new { kind, place }))
					.ToDictionary(own => own.place + own.kind, own => Weapons[own.kind](rack, own.place, own.kind + " at " + own.place));
			});

			PinnedLines.AssertEqual("buttons", Pinned, actual);
		}

		private static string Offered(Form form, string place)
		{
			string[] buttons = new[] { "Fire", "Reload" }.Where(button =>
				FormHost.ControlField<Button>(form, WeaponRack.For(place, "cmd" + button + "Weapon")).Enabled).ToArray();
			if (!WeaponRack.InVehicle(place))
				Assert.Equal(buttons.Length > 0, FormHost.ControlField<Button>(form, "cmdWeaponBuyAmmo").Enabled);
			ComboBox slots = FormHost.ControlField<ComboBox>(form, WeaponRack.For(place, "cboWeaponAmmo"));
			string[] modes = !buttons.Contains("Fire") ? new string[0] : Modes
				.Select(mode => FormHost.ControlField<ToolStripMenuItem>(form, WeaponRack.For(place, "cmsAmmo" + mode)))
				.Where(item => item.Enabled).Select(item => item.Text).ToArray();
			string shown = WeaponRack.Shown(form, place);
			return (buttons.Length == 0 ? "nothing" : string.Join("+", buttons))
				+ (modes.Length == 0 ? "" : " (" + string.Join(", ", modes) + ")") + (shown == "" ? "" : " " + shown)
				+ (slots.Enabled ? "; " + string.Join(", ", slots.Items.Cast<object>().Select(slots.GetItemText)) + " -> " + slots.SelectedValue : "");
		}

		// Without a weapon there is nothing to fire or to reload.
		[Fact]
		public void WhatIsNoWeaponOffersNothing()
		{
			Dictionary<string, string> actual = new Dictionary<string, string>();
			WeaponRack rack = null;
			Weapon carried = null;
			Weapon mounted = null;
			Gear stowed = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				Dictionary<string, string> nodes = new Dictionary<string, string>
				{
					{ "mod", carried.WeaponMods[0].InternalId },
					{ "van", rack.Van.InternalId },
					{ "mount", rack.Van.Mods[0].InternalId },
					{ "gear", stowed.InternalId },
					{ "mounted mod", mounted.WeaponMods[0].InternalId },
				};
				foreach (KeyValuePair<string, string> node in nodes)
				{
					string place = node.Key == "mod" ? WeaponRack.Carried : WeaponRack.Mounted;
					WeaponRack.Select(form, place, node.Key == "mod" ? carried : mounted);
					KarmaUndoTests.Pick(form, WeaponRack.InVehicle(place) ? "treVehicles" : "treWeapons", node.Value);
					actual.Add(node.Key, Offered(form, place));
				}
			}, null, character =>
			{
				rack = new WeaponRack(character);
				carried = rack.Add(WeaponRack.Carried, "rifle", "10(c)");
				mounted = rack.Add(WeaponRack.Mounted, "turret", "10(c)");
				foreach (Weapon weapon in new[] { carried, mounted })
					rack.AddMod(weapon, "stock of " + weapon.Name);
				stowed = rack.NewGear("box", 1, rack.Van.Gear);
			});

			PinnedLines.AssertEqual("buttons", actual.Keys.ToDictionary(name => name, name => "nothing"), actual);
		}

		// A launcher with a single shot keeps it where half the rounds are left.
		[Theory]
		[InlineData("1(m)", "1(m)")]
		[InlineData("5(m)", "2(m)")]
		public void AnAddedUnderbarrelWeaponCanBeFired(string ammo, string halved)
		{
			Weapon weapon = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				WeaponRack.Select(form, WeaponRack.Under, weapon);

				Assert.Equal(halved, weapon.CalculatedAmmo(true));
				Assert.Equal("Fire+Reload (Single Shot (1 bullet)) 0; Slot 1 Empty -> 1", Offered(form, WeaponRack.Under));
			}, null, character =>
			{
				weapon = new WeaponRack(character).Add(WeaponRack.Under, "launcher", ammo);
				weapon.IncludedInWeapon = false;
			});
		}

		// A control that goes off, even for a moment, loses the focus.
		[Fact]
		public void FiringAndChoosingASlotLeaveTheControlsOn()
		{
			Dictionary<string, Weapon> weapons = null;
			List<string> switched = new List<string>();
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				foreach (string place in WeaponRack.Places)
				{
					WeaponRack.Select(form, place, weapons[place]);
					ComboBox slots = FormHost.ControlField<ComboBox>(form, WeaponRack.For(place, "cboWeaponAmmo"));
					Control[] controls = new[] { "cmdFireWeapon", "cmdReloadWeapon" }
						.Select(name => (Control)FormHost.ControlField<Button>(form, WeaponRack.For(place, name))).Append(slots).ToArray();
					EventHandler note = (sender, e) => switched.Add(place + " " + ((Control)sender).Name);
					foreach (Control control in controls)
						control.EnabledChanged += note;

					FormHost.Click(form, WeaponRack.For(place, "cmdFireWeapon_Click"));
					FormHost.Click(form, WeaponRack.For(place, "cmdReloadWeapon_Click"));
					slots.SelectedValue = "2";

					foreach (Control control in controls)
						control.EnabledChanged -= note;
					Assert.Equal(2, weapons[place].ActiveAmmoSlot);
				}
			}, dialog => FormHost.Confirm<frmReload>(dialog, () => { }), character =>
			{
				WeaponRack rack = new WeaponRack(character);
				weapons = WeaponRack.Places.ToDictionary(place => place, place => rack.Add(place, "gun at " + place, "2x10(c)"));
				foreach (Weapon weapon in weapons.Values)
				{
					weapon.AmmoRemaining = 5;
					weapon.RequireAmmo = false;
				}
			});

			Assert.Empty(switched);
		}

		// The list of the slots changes the weapon it is shown for.
		[Fact]
		public void AChosenSlotIsTheActiveOne()
		{
			Dictionary<string, Weapon> weapons = null;
			string outcome = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				outcome = WeaponRack.PerPlace(WeaponRack.Places, place =>
				{
					WeaponRack.Select(form, place, weapons[place]);
					FormHost.ControlField<ComboBox>(form, WeaponRack.For(place, "cboWeaponAmmo")).SelectedValue = "2";
					return "slot " + weapons[place].ActiveAmmoSlot + ", " + WeaponRack.Shown(form, place) + " rounds"
						+ (FormHost.IsDirty(form) ? "" : ", clean");
				});
			}, null, character =>
			{
				WeaponRack rack = new WeaponRack(character);
				weapons = WeaponRack.Places.ToDictionary(place => place, place => rack.Add(place, "gun at " + place, "2x10(c)"));
				foreach (Weapon weapon in weapons.Values)
				{
					weapon.ActiveAmmoSlot = 2;
					weapon.AmmoRemaining = 7;
					weapon.ActiveAmmoSlot = 1;
				}
			});

			PinnedLines.AssertEqual("slot", new[] { "carried, underbarrel, mounted, mounted underbarrel, built in: slot 2, 7 rounds" }, new[] { outcome });
		}

		// The fire button takes the first mode of the menu.
		[Fact]
		public void TheFireButtonTakesTheFirstMode()
		{
			Dictionary<string, Weapon> weapons = null;
			string[] modes = { "SA/BF/FA", "BF", "FA" };
			string[] outcomes = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				outcomes = modes.Select(mode => mode + " | " + WeaponRack.PerPlace(WeaponRack.Places, place =>
				{
					WeaponRack.Select(form, place, weapons[place + mode]);
					FormHost.Click(form, WeaponRack.For(place, "cmdFireWeapon_Click"));
					return "uses " + (30 - weapons[place + mode].AmmoRemaining);
				})).ToArray();
			}, dialog => false, character =>
			{
				WeaponRack rack = new WeaponRack(character);
				weapons = modes.SelectMany(mode => WeaponRack.Places.Select(place => new { mode, place }))
					.ToDictionary(own => own.place + own.mode, own => rack.Add(own.place, own.mode + " at " + own.place, "30(c)", own.mode));
				foreach (Weapon weapon in weapons.Values)
					weapon.AmmoRemaining = 30;
			});

			PinnedLines.AssertEqual("fire button", new[]
			{
				"SA/BF/FA | carried, underbarrel, mounted, mounted underbarrel, built in: uses 1",
				"BF | carried, underbarrel, mounted, mounted underbarrel, built in: uses 3",
				"FA | carried, underbarrel, mounted, mounted underbarrel, built in: uses 3",
			}, outcomes);
		}

		// The window asks for the category if the given one is not a category of weapons.
		[Theory]
		[InlineData(WeaponRack.Carried)]
		[InlineData(WeaponRack.Under)]
		public void AmmunitionIsBoughtForTheSelectedWeapon(string place)
		{
			Weapon weapon = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				EquipmentOutfit.ShowTrees(form);
				WeaponRack.Select(form, place, weapon);
				FormHost.Click(form, "cmdWeaponBuyAmmo_Click");

				Assert.Equal("Shotguns", character.Gear.Single().Extra);
			}, dialog => EquipmentForm.PickGear(dialog, "Ammunition", "Ammo: Regular Ammo", true)
				|| FormHost.Confirm<frmSelectWeaponCategory>(dialog, () => { }), character =>
			{
				weapon = new WeaponRack(character).Add(place, "gun", "10(c)");
				weapon.Category = "Shotguns";
			});
		}
	}
}
