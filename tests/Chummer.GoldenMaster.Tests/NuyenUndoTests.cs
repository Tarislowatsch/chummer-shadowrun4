using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - undoing a purchase from the nuyen list, for items in a location of their own and items with parts
	// - NuyenPurchaseTests covers the plain purchase of each kind
	[Collection(AppHost.Collection)]
	public class NuyenUndoTests
	{
		private const string Career = @"10 Mercs\New Assets\Quicksilver.chum";
		private const string Locker = "Locker";
		private const int Price = 100;

		private static readonly Dictionary<string, Func<Character, CatalogEntity>> InALocation =
			new Dictionary<string, Func<Character, CatalogEntity>>
			{
				{ "AddWeapon", character => NewWeapon(character, Locker) },
				{ "AddWeaponAccessory", character =>
				{
					WeaponAccessory accessory = new WeaponAccessory(character);
					NewWeapon(character, Locker).WeaponAccessories.Add(accessory);
					return accessory;
				} },
				{ "AddWeaponMod", character =>
				{
					WeaponMod mod = new WeaponMod(character);
					NewWeapon(character, Locker).WeaponMods.Add(mod);
					return mod;
				} },
				{ "AddArmor", character => NewArmor(character) },
				{ "AddArmorMod", character => NewArmorMod(character, NewArmor(character)) },
				{ "AddArmorGear", character => Nested(character, NewArmor(character).Gear, 0) },
				{ "AddArmorGear, plugin", character => Nested(character, NewArmor(character).Gear, 1) },
				{ "AddArmorGear, plugin of a plugin", character => Nested(character, NewArmor(character).Gear, 2) },
				{ "AddVehicleGear", character => Nested(character, NewVehicle(character).Gear, 0) },
				{ "AddVehicleGear, plugin", character => Nested(character, NewVehicle(character).Gear, 1) },
				{ "AddVehicleGear, plugin of a plugin", character => Nested(character, NewVehicle(character).Gear, 2) },
			};

		public static IEnumerable<object[]> InALocationCases()
		{
			return InALocation.Keys.Select(name => new object[] { name });
		}

		[Theory]
		[MemberData(nameof(InALocationCases))]
		public void AnItemInALocationLeavesItsTree(string name)
		{
			CatalogEntity bought = null;
			Undo(name.Split(',')[0], character => bought = InALocation[name](character), form =>
				Assert.True(IsShown(form, bought.InternalId)), (form, character) =>
				Assert.False(IsShown(form, bought.InternalId)));
		}

		[Fact]
		public void AModOfAVehicleWeaponIsRemoved()
		{
			WeaponMod bought = null;
			Weapon weapon = null;
			Undo("AddVehicleWeaponMod", character =>
			{
				VehicleMod mount = new VehicleMod(character);
				NewVehicle(character).Mods.Add(mount);
				weapon = new Weapon(character);
				mount.Weapons.Add(weapon);
				weapon.WeaponMods.Add(new WeaponMod(character));
				bought = new WeaponMod(character);
				weapon.WeaponMods.Add(bought);
				return bought;
			}, form => { }, (form, character) =>
			{
				Assert.DoesNotContain(bought, weapon.WeaponMods);
				Assert.Single(weapon.WeaponMods);
				Assert.False(IsShown(form, bought.InternalId));
			});
		}

		[Fact]
		public void AModThatImprovedTheSensorTakesThatAlong()
		{
			Gear sensor = null;
			Undo("AddVehicleMod", character =>
			{
				Vehicle vehicle = NewVehicle(character);
				sensor = new Gear(character);
				vehicle.Gear.Add(sensor);
				VehicleMod mod = new VehicleMod(character);
				vehicle.Mods.Add(mod);
				EquipmentOutfit.ImproveSensor(mod, sensor);
				return mod;
			}, form => { }, (form, character) =>
			{
				Assert.Equal("Large Drone Sensor", sensor.Name);
				Assert.Equal("Large Drone Sensor", Shown(form, sensor.InternalId).Single().Text);
			});
		}

		// The entry goes and the nuyen come back, as for armor.
		[Theory]
		[InlineData("AddGear", false)]
		[InlineData("AddArmor", false)]
		[InlineData("AddArmorGear", false)]
		[InlineData("AddArmorGear", true)]
		[InlineData("AddVehicleGear", true)]
		[InlineData("AddCyberwareGear", false)]
		[InlineData("AddWeaponGear", false)]
		public void AnItemThatIsGoneIsStillRefunded(string type, bool holdersGone)
		{
			Undo(type, character =>
			{
				if (holdersGone)
				{
					character.Armor.Clear();
					character.Vehicles.Clear();
				}
				return new Gear(character);
			}, form => { }, (form, character) => { });
		}

		// The Delete button refuses both, an undo does not.
		[Theory]
		[InlineData("AddCyberware")]
		[InlineData("AddWeapon")]
		public void AnItemThatCannotBeDeletedIsUndone(string type)
		{
			Undo(type, character =>
			{
				if (type == "AddWeapon")
				{
					Weapon weapon = NewWeapon(character, Locker);
					weapon.Category = "Quality";
					return weapon;
				}
				Cyberware plugin = NewPlugin(character, NewCyberware(character));
				plugin.Capacity = "[*]";
				return plugin;
			}, form => { }, (form, character) => { });
		}

		// - booked by name, so the first one of that name loses the month
		// - selected: the form shows the months left
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AMonthOfALifestyleIsTakenBack(bool selected)
		{
			Lifestyle[] lifestyles = null;
			ExpenseLogEntry entry = null;
			int nuyen = 0;
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				if (selected)
					KarmaUndoTests.Pick(form, "treLifestyles", lifestyles[1].InternalId);

				KarmaUndoTests.UndoExpense(form, entry);

				Assert.Equal(new[] { 5, 4, 5 }, lifestyles.Select(lifestyle => lifestyle.Months));
				Assert.Equal(selected ? "4" : "", FormHost.ControlField<Label>(form, "lblLifestyleMonths").Text);
				Assert.Equal(nuyen + Price, character.Nuyen);
				Assert.DoesNotContain(entry, character.ExpenseEntries);
			}, dialog => false, character =>
			{
				lifestyles = new[] { "Other", "Bought", "Bought" }
					.Select(name => new Lifestyle(character) { Name = name, Months = 5 }).ToArray();
				character.Lifestyles.AddRange(lifestyles);
				entry = Book(character, "IncreaseLifestyle", "Bought");
				nuyen = character.Nuyen;
			}, new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData("ManualAdd", Price)]
		[InlineData("ManualSubtract", -Price)]
		public void AManualEntryOnlyChangesTheNuyen(string type, int amount)
		{
			ExpenseLogEntry entry = null;
			int nuyen = 0;
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				string[] items = Owned(character).Select(item => item.InternalId).ToArray();

				KarmaUndoTests.UndoExpense(form, entry);

				Assert.Equal(nuyen - amount, character.Nuyen);
				Assert.DoesNotContain(entry, character.ExpenseEntries);
				Assert.Equal(items, Owned(character).Select(item => item.InternalId));
			}, dialog => false, character =>
			{
				entry = Book(character, type, "", amount);
				nuyen = character.Nuyen;
			}, new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData(true, "Message_UndoExpense")]
		[InlineData(false, "Message_UndoNoHistory")]
		public void AnUndoThatDoesNotHappenChangesNothing(bool declined, string message)
		{
			Weapon weapon = null;
			ExpenseLogEntry entry = null;
			int nuyen = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				FormHost.SetClean(form);

				KarmaUndoTests.UndoExpense(form, entry);

				Assert.Equal(nuyen, character.Nuyen);
				Assert.Contains(entry, character.ExpenseEntries);
				Assert.Contains(weapon, character.Weapons);
				Assert.False(FormHost.IsDirty(form));
			}, dialog => false, character =>
			{
				weapon = NewWeapon(character, "");
				entry = Book(character, "AddWeapon", weapon.InternalId);
				if (!declined)
					entry.Undo = null;
				nuyen = character.Nuyen;
			}, new[] { FormHost.IDNO, FormHost.IDOK, FormHost.IDCANCEL });
			Assert.Contains(KarmaRaiseTests.Title(message), Assert.Single(result.DialogTexts));
		}

		// Three in the stack, one of them bought last.
		[Theory]
		[InlineData("AddGear")]
		[InlineData("AddArmorGear")]
		[InlineData("AddVehicleGear")]
		public void AStackKeepsTheRest(string type)
		{
			Gear stack = null;
			Weapon weapon = null;
			Undo(type, character =>
			{
				stack = Nested(character, type == "AddGear" ? character.Gear
					: type == "AddArmorGear" ? NewArmor(character).Gear : NewVehicle(character).Gear, 0);
				stack.Quantity = 3;
				weapon = Created(character, id => stack.WeaponID = id);
				return stack;
			}, form => { }, (form, character) =>
			{
				Assert.Equal(2, stack.Quantity);
				Assert.Equal(stack.DisplayName, Shown(form, stack.InternalId).Single().Text);
				Assert.Contains(weapon, character.Weapons);
			}, remains: true);
		}

		[Fact]
		public void AFocusLeavesTheListOfFoci()
		{
			Gear focus = null;
			Undo("AddGear", character =>
			{
				focus = Nested(character, character.Gear, 0);
				focus.Category = "Foci";
				return focus;
			}, form => Assert.Equal(2, Shown(form, focus.InternalId).Count()), (form, character) =>
				Assert.False(IsShown(form, focus.InternalId)));
		}

		// Weapons with an owner: the bought item's own go, those of the other items stay.
		[Fact]
		public void APluginOfCyberwareTakesOnlyItsOwnWeaponAlong()
		{
			Weapon[] others = null;
			Weapon own = null;
			Undo("AddCyberware", character =>
			{
				Cyberware first = NewCyberware(character);
				Cyberware second = NewCyberware(character);
				Cyberware bought = NewPlugin(character, second);
				others = new[] { NewPlugin(character, first), NewPlugin(character, second) }
					.Select(plugin => Created(character, id => plugin.WeaponID = id)).ToArray();
				second.Children.Reverse();
				own = Created(character, id => bought.WeaponID = id);
				return bought;
			}, form => { }, (form, character) =>
			{
				AssertGone(form, character, own);
				Assert.All(others, weapon => Assert.Contains(weapon, character.Weapons));
				Assert.All(others, weapon => Assert.True(IsShown(form, weapon.InternalId)));
			});
		}

		[Fact]
		public void APluginOfBiowareLeavesItsParentInTheTree()
		{
			Cyberware parent = null;
			Cyberware bought = null;
			Undo("AddCyberware", character =>
			{
				parent = NewCyberware(character, Improvement.ImprovementSource.Bioware);
				return bought = NewPlugin(character, parent);
			}, form => { }, (form, character) =>
			{
				Assert.True(IsShown(form, parent.InternalId));
				Assert.False(IsShown(form, bought.InternalId));
			});
		}

		[Theory]
		[InlineData(Improvement.ImprovementSource.Cyberware)]
		[InlineData(Improvement.ImprovementSource.Bioware)]
		public void CyberwareTakesTheWeaponsAndBonusesOfItsPartsAlong(Improvement.ImprovementSource source)
		{
			Weapon[] weapons = null;
			CatalogEntity[] parts = null;
			Undo("AddCyberware", character =>
			{
				Cyberware bought = WithBonus(character, NewCyberware(character, source), source);
				Cyberware plugin = WithBonus(character, NewPlugin(character, bought), source);
				Gear gear = WithBonus(character, new Gear(character), Improvement.ImprovementSource.Gear);
				bought.Gear.Add(gear);
				parts = new CatalogEntity[] { bought, plugin, gear };
				weapons = new[]
				{
					Created(character, id => bought.WeaponID = id), Created(character, id => plugin.WeaponID = id),
					Created(character, id => gear.WeaponID = id),
				};
				return bought;
			}, form => { }, (form, character) =>
			{
				Assert.All(weapons, weapon => AssertGone(form, character, weapon));
				Assert.All(parts, part => AssertNoBonus(character, part));
			});
		}

		[Fact]
		public void ArmorTakesTheWeaponsAndBonusesOfItsPartsAlong()
		{
			Weapon[] weapons = null;
			Gear gear = null;
			Undo("AddArmor", character =>
			{
				Armor bought = NewArmor(character);
				ArmorMod mod = NewArmorMod(character, bought);
				gear = WithBonus(character, new Gear(character), Improvement.ImprovementSource.Gear);
				bought.Gear.Add(gear);
				weapons = new[] { Created(character, id => mod.WeaponID = id), Created(character, id => gear.WeaponID = id) };
				return bought;
			}, form => { }, (form, character) =>
			{
				Assert.All(weapons, weapon => AssertGone(form, character, weapon));
				AssertNoBonus(character, gear);
			});
		}

		[Theory]
		[InlineData("AddArmorMod")]
		[InlineData("AddArmorGear")]
		[InlineData("AddGear")]
		public void AWeaponInALocationGoesWithTheItemThatCreatedIt(string type)
		{
			Weapon weapon = null;
			Undo(type, character =>
			{
				if (type == "AddArmorMod")
				{
					ArmorMod mod = NewArmorMod(character, NewArmor(character));
					weapon = Created(character, id => mod.WeaponID = id);
					return mod;
				}
				Gear gear = Nested(character, type == "AddGear" ? character.Gear : NewArmor(character).Gear, 0);
				weapon = Created(character, id => gear.WeaponID = id);
				return gear;
			}, form => Assert.True(IsShown(form, weapon.InternalId)), (form, character) =>
				AssertGone(form, character, weapon));
		}

		// An unknown type loads as a manual entry, which only refunds.
		[Fact]
		public void EveryTypeIsFoundAgainInASave()
		{
			foreach (NuyenExpenseType type in Enum.GetValues(typeof(NuyenExpenseType)))
				Assert.Equal(type, new ExpenseUndo().ConvertToNuyenExpenseType(type.ToString()));
		}

		// Books the item the way the form does, then undoes that expense.
		private static void Undo(string type, Func<Character, CatalogEntity> buy, Action<Form> before,
			Action<Form, Character> after, bool remains = false)
		{
			ExpenseLogEntry entry = null;
			CatalogEntity bought = null;
			int nuyen = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				before(form);

				KarmaUndoTests.UndoExpense(form, entry);

				Assert.DoesNotContain(entry, character.ExpenseEntries);
				Assert.Equal(nuyen + Price, character.Nuyen);
				Assert.Equal(remains, Owned(character).Contains(bought));
				after(form, character);
			}, dialog => false, character =>
			{
				character.ArmorBundles.Add(Locker);
				character.WeaponLocations.Add(Locker);
				bought = buy(character);
				entry = Book(character, type, bought.InternalId);
				nuyen = character.Nuyen;
			}, new[] { FormHost.IDYES });
			Assert.Contains(KarmaRaiseTests.Title("Message_UndoExpense"), Assert.Single(result.DialogTexts));
		}

		internal static ExpenseLogEntry Book(Character character, string type, string id, int amount = -Price)
		{
			ExpenseLogEntry entry = new ExpenseLogEntry();
			entry.Create(amount, "bought", ExpenseType.Nuyen, DateTime.Now);
			entry.Undo = new ExpenseUndo();
			entry.Undo.CreateNuyen((NuyenExpenseType)Enum.Parse(typeof(NuyenExpenseType), type), id, 1);
			character.ExpenseEntries.Add(entry);
			return entry;
		}

		private static Weapon NewWeapon(Character character, string location)
		{
			Weapon weapon = new Weapon(character) { Location = location };
			character.Weapons.Add(weapon);
			return weapon;
		}

		// A weapon that another item brings along, moved to a location by the user.
		private static Weapon Created(Character character, Action<string> setWeaponId)
		{
			Weapon weapon = NewWeapon(character, Locker);
			setWeaponId(weapon.InternalId);
			return weapon;
		}

		private static Armor NewArmor(Character character)
		{
			Armor armor = new Armor(character) { Location = Locker };
			character.Armor.Add(armor);
			return armor;
		}

		private static ArmorMod NewArmorMod(Character character, Armor armor)
		{
			ArmorMod mod = new ArmorMod(character) { Parent = armor };
			armor.ArmorMods.Add(mod);
			return mod;
		}

		private static Vehicle NewVehicle(Character character)
		{
			Vehicle vehicle = new Vehicle(character);
			vehicle.Locations.Add(Locker);
			character.Vehicles.Add(vehicle);
			return vehicle;
		}

		private static Cyberware NewCyberware(Character character,
			Improvement.ImprovementSource source = Improvement.ImprovementSource.Cyberware)
		{
			Cyberware cyberware = new Cyberware(character) { ESS = "0", SourceType = source };
			character.Cyberware.Add(cyberware);
			return cyberware;
		}

		private static Cyberware NewPlugin(Character character, Cyberware parent)
		{
			Cyberware plugin = new Cyberware(character) { ESS = "0", SourceType = parent.SourceType, Parent = parent };
			parent.Children.Add(plugin);
			return plugin;
		}

		// Gear with plugins down to the given depth, returns the innermost one.
		private static Gear Nested(Character character, List<Gear> gears, int depth)
		{
			Gear gear = new Gear(character) { Name = "Gear", Location = gears == character.Gear ? "" : Locker };
			gears.Add(gear);
			for (int level = 0; level < depth; level++)
			{
				Gear plugin = new Gear(character) { Name = "Plugin", Parent = gear };
				gear.Children.Add(plugin);
				gear = plugin;
			}
			return gear;
		}

		private static T WithBonus<T>(Character character, T item, Improvement.ImprovementSource source)
			where T : CatalogEntity
		{
			character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.Initiative, "", "", 1,
				source, item.InternalId, false));
			return item;
		}

		private static void AssertNoBonus(Character character, CatalogEntity item)
		{
			Assert.DoesNotContain(character.Improvements, improvement => improvement.SourceName == item.InternalId);
		}

		private static void AssertGone(Form form, Character character, Weapon weapon)
		{
			Assert.DoesNotContain(weapon, character.Weapons);
			Assert.False(IsShown(form, weapon.InternalId));
		}

		// Every item the undo can take back, at any depth.
		private static IEnumerable<CatalogEntity> Owned(Character character)
		{
			Weapon[] weapons = character.Weapons
				.Concat(character.Vehicles.SelectMany(vehicle => vehicle.Mods).SelectMany(mod => mod.Weapons)).ToArray();
			return character.Armor.Cast<CatalogEntity>()
				.Concat(character.Armor.SelectMany(armor => armor.ArmorMods))
				.Concat(weapons)
				.Concat(weapons.SelectMany(weapon => weapon.WeaponAccessories))
				.Concat(weapons.SelectMany(weapon => weapon.WeaponMods))
				.Concat(character.Cyberware)
				.Concat(character.Cyberware.SelectMany(cyberware => cyberware.Children))
				.Concat(WithPlugins(character.Gear.Concat(character.Armor.SelectMany(armor => armor.Gear))
					.Concat(character.Vehicles.SelectMany(vehicle => vehicle.Gear))));
		}

		private static IEnumerable<Gear> WithPlugins(IEnumerable<Gear> gears)
		{
			return gears.SelectMany(gear => new[] { gear }.Concat(WithPlugins(gear.Children)));
		}

		private static bool IsShown(Form form, string id)
		{
			return Shown(form, id).Any();
		}

		private static IEnumerable<TreeNode> Shown(Form form, string id)
		{
			return new[] { "treWeapons", "treArmor", "treVehicles", "treCyberware", "treGear", "treFoci" }
				.SelectMany(name => FormHost.Nodes(FormHost.ControlField<TreeView>(form, name).Nodes))
				.Where(node => id.Equals(node.Tag));
		}
	}
}
