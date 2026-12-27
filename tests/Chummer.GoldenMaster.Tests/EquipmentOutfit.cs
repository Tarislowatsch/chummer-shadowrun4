using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - one of everything, nested as deep as the forms show it
	// - named after its place: what an item contains starts with its own name
	internal sealed class EquipmentOutfit
	{
		internal static readonly string[] Trees = { "Cyberware", "Armor", "Weapon", "Gear", "Vehicle" };

		internal static readonly string[] Deletable =
		{
			"ware", "ware/part", "ware/part/chip", "ware/part/gun/scope", "ware/part/gun/scope/gear",
			"ware/chip", "ware/chip/sub",
			"armor", "armor/mod", "armor/gear", "armor/gear/sub",
			"rifle", "rifle/stock", "rifle/scope", "rifle/scope/gear", "rifle/scope/gear/sub",
			"rifle/under", "rifle/under/stock", "rifle/under/scope", "rifle/under/scope/gear",
			"pack", "pack/box", "pack/box/bag",
			"van", "van/gear", "van/gear/box", "van/gear/box/bag", "van/stored", "van/stored/box", "van/stored/box/bag",
			"van/mount", "van/mount/arm",
			"van/mount/arm/gun/scope", "van/mount/arm/gun/scope/gear",
			"van/mount/turret", "van/mount/turret/stock", "van/mount/turret/scope", "van/mount/turret/scope/gear",
			"van/mount/turret/scope/gear/sub",
			"van/mount/turret/under", "van/mount/turret/under/stock", "van/mount/turret/under/scope",
			"van/mount/turret/under/scope/gear",
		};

		// What AddRefused adds is refused as well.
		internal static readonly string[] BroughtByAnother = { "ware/gun", "pack/gun", "van/gear/gun" };

		internal readonly Dictionary<string, string> Ids = new Dictionary<string, string>();
		// Powers of two: a sum of prices tells which items it contains.
		internal readonly Dictionary<string, int> Prices = new Dictionary<string, int>();
		internal readonly HashSet<string> WithBonus = new HashSet<string>();
		private readonly Character character;
		private readonly Cyberware ware;
		private readonly Armor armor;
		private readonly Weapon rifle;
		private readonly Gear pack;
		private readonly Vehicle van;

		// Without a kind, one of every tree.
		internal EquipmentOutfit(Character character, string kind = null)
		{
			this.character = character;
			if (kind == null || kind == "Cyberware")
				ware = AddImplant();
			if (kind == null || kind == "Armor")
				armor = AddArmor();
			if (kind == null || kind == "Weapon")
				rifle = AddRifle();
			if (kind == null || kind == "Gear")
				pack = AddPack();
			if (kind == null || kind == "Vehicle")
			{
				van = Add("van", new Vehicle(character) { Avail = "0", Accel = "0/0" }, character.Vehicles);
				FillVan();
			}
		}

		private Cyberware AddImplant()
		{
			Cyberware ware = AddWare("ware", character.Cyberware, character.Weapons);
			Cyberware part = AddWare("ware/part", ware.Children, character.Weapons);
			part.Parent = ware;
			AddGear("ware/part/chip", part.Gear, character.Weapons);
			AddScope("ware/part/gun", character.Weapons.Find(weapon => part.WeaponIDs.Contains(weapon.InternalId)), character.Weapons);
			AddGear("ware/chip/sub", AddGear("ware/chip", ware.Gear, character.Weapons));
			return ware;
		}

		private Armor AddArmor()
		{
			Armor armor = Add("armor", new Armor(character) { Avail = "0" }, character.Armor, Improvement.ImprovementSource.Armor);
			ArmorMod mod = Add("armor/mod", new ArmorMod(character) { Avail = "0", Parent = armor }, armor.ArmorMods,
				Improvement.ImprovementSource.ArmorMod);
			mod.WeaponID = AddWeapon("armor/mod/gun", character.Weapons, "Gear").InternalId;
			AddGear("armor/gear/sub", AddGear("armor/gear", armor.Gear, character.Weapons));
			return armor;
		}

		private Weapon AddRifle()
		{
			Weapon rifle = AddArmedWeapon("rifle", character.Weapons, character.Weapons);
			AddGear("rifle/scope/gear/sub", rifle.WeaponAccessories[0].Gear[0]);
			return rifle;
		}

		private Gear AddPack()
		{
			Gear pack = AddGear("pack", character.Gear, character.Weapons);
			AddGear("pack/box/bag", AddGear("pack/box", pack));
			return pack;
		}

		private void FillVan()
		{
			AddGear("van/gear/box/bag", AddGear("van/gear/box", AddGear("van/gear", van.Gear, van.Weapons)));
			AddGear("van/stored/box/bag", AddGear("van/stored/box", AddGear("van/stored", van.Gear, van.Weapons)));
			Store("Vehicle");
			VehicleMod mount = Add("van/mount", new VehicleMod(character) { Avail = "0", Cost = "0" }, van.Mods);
			Weapon turret = AddArmedWeapon("van/mount/turret", mount.Weapons, van.Weapons);
			AddGear("van/mount/turret/scope/gear/sub", turret.WeaponAccessories[0].Gear[0]);
			Cyberware arm = AddWare("van/mount/arm", mount.Cyberware, van.Weapons);
			AddScope("van/mount/arm/gun", van.Weapons.Find(weapon => arm.WeaponIDs.Contains(weapon.InternalId)), van.Weapons);
		}

		internal void AddRefused()
		{
			AddWeapon("skill", character.Weapons, "Quality");
			Cyberware builtIn = AddWare("ware/builtin", ware.Children, character.Weapons);
			builtIn.Parent = ware;
			builtIn.Capacity = "[*]";
			Add("van/builtin", new VehicleMod(character) { Avail = "0", IncludedInVehicle = true }, van.Mods);
		}

		// As if the mod had raised the sensor to a Vehicle Sensor.
		internal static void ImproveSensor(VehicleMod mod, Gear sensor)
		{
			sensor.Name = "Vehicle Sensor";
			XmlDocument bonus = new XmlDocument();
			bonus.LoadXml("<bonus><improvesensor /></bonus>");
			mod.Bonus = bonus.DocumentElement;
		}

		internal void Store(string kind)
		{
			string location = LocationOf(kind);
			switch (kind)
			{
				case "Armor":
					character.ArmorBundles.Add(location);
					armor.Location = location;
					break;
				case "Weapon":
					character.WeaponLocations.Add(location);
					rifle.Location = location;
					break;
				case "Gear":
					character.Locations.Add(location);
					pack.Location = location;
					break;
				default:
					if (!van.Locations.Contains(location))
						van.Locations.Add(location);
					van.Gear.Last().Location = location;
					break;
			}
		}

		private Gear AddGear(string name, List<Gear> holder, List<Weapon> weapons)
		{
			Gear gear = Add(name, new Gear(character) { Avail = "0", Capacity = "0" }, holder,
				Improvement.ImprovementSource.Gear);
			gear.WeaponID = AddWeapon(name + "/gun", weapons, "Gear").InternalId;
			return gear;
		}

		private Gear AddGear(string name, Gear parent)
		{
			Gear gear = AddGear(name, parent.Children, InVehicle(name) ? van.Weapons : character.Weapons);
			gear.Parent = parent;
			return gear;
		}

		private Cyberware AddWare(string name, List<Cyberware> holder, List<Weapon> weapons)
		{
			Cyberware cyberware = Add(name, new Cyberware(character) { Avail = "0", Capacity = "0", ESS = "0" }, holder,
				InVehicle(name) ? (Improvement.ImprovementSource?)null : Improvement.ImprovementSource.Cyberware);
			cyberware.WeaponIDs.Add(AddWeapon(name + "/gun", weapons, "Cyberware Blades").InternalId);
			return cyberware;
		}

		// With an accessory that holds gear, a mod, and an underbarrel weapon equipped the same way.
		private Weapon AddArmedWeapon(string name, List<Weapon> holder, List<Weapon> gearWeapons)
		{
			Weapon weapon = AddWeapon(name, holder, "Light Pistols");
			weapon.IsUnderbarrelWeapon = name.EndsWith("/under");
			AddScope(name, weapon, gearWeapons);
			Add(name + "/stock", new WeaponMod(character) { Avail = "0", Parent = weapon }, weapon.WeaponMods);
			if (!weapon.IsUnderbarrelWeapon)
				AddArmedWeapon(name + "/under", weapon.UnderbarrelWeapons, gearWeapons);
			return weapon;
		}

		private void AddScope(string name, Weapon weapon, List<Weapon> gearWeapons)
		{
			WeaponAccessory scope = Add(name + "/scope", new WeaponAccessory(character) { Avail = "0", RC = "0", Parent = weapon },
				weapon.WeaponAccessories);
			AddGear(name + "/scope/gear", scope.Gear, gearWeapons);
		}

		private Weapon AddWeapon(string name, List<Weapon> holder, string category)
		{
			return Add(name, new Weapon(character)
				{ Category = category, Avail = "0", RC = "0", AP = "0", Damage = "1P", Ammo = "1", Mode = "SS" }, holder);
		}

		private T Add<T>(string name, T item, List<T> holder, Improvement.ImprovementSource? bonus = null) where T : CatalogEntity
		{
			item.Name = name;
			int price = name.EndsWith("/gun") ? 0 : 16 << Prices.Count(other => other.Value > 0 && KindOf(other.Key) == KindOf(name));
			Prices.Add(name, price);
			PropertyInfo cost = typeof(T).GetProperty("Cost");
			cost.SetValue(item, Convert.ChangeType(price, cost.PropertyType));
			holder.Add(item);
			string id = (string)typeof(T).GetProperty("InternalId").GetValue(item);
			Ids.Add(name, id);
			if (bonus != null)
			{
				ImprovementManager improvements = new ImprovementManager(character);
				improvements.CreateImprovement("", bonus.Value, id, Improvement.ImprovementType.Text, "");
				improvements.Commit();
				WithBonus.Add(name);
			}
			return item;
		}

		private static bool InVehicle(string name)
		{
			return name.StartsWith("van");
		}

		// - one form for all cases, because opening it is slow
		// - a case has equipment of its own, so no case sees what another one did
		internal static Dictionary<string, string> OutcomePerCase(string fixture, string[] cases,
			Func<Character, string, EquipmentOutfit> equip, Func<Form, Character, EquipmentOutfit, string, string> outcome,
			Func<Form, bool> answer, int[] buttons = null)
		{
			EquipmentOutfit[] outfits = null;
			Dictionary<string, string> outcomes = new Dictionary<string, string>();
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);
				for (int i = 0; i < cases.Length; i++)
					outcomes.Add(cases[i], outcome(form, character, outfits[i], cases[i]));
			}, answer, character => outfits = cases.Select(name => equip(character, name)).ToArray(), buttons);
			return outcomes;
		}

		internal static string[] DeletableIn(string kind)
		{
			return Deletable.Where(item => KindOf(item) == kind).ToArray();
		}

		internal void PickAndClick(Form form, string item, string handler)
		{
			KarmaUndoTests.Pick(form, TreeOf(item), Ids[item]);
			// Picking some items already counts as a change.
			FormHost.SetClean(form);
			FormHost.Click(form, handler);
		}

		// What is wrong once an item should be gone, with everything inside it and nothing else.
		internal IEnumerable<string> FaultsWithout(string deleted, Form form)
		{
			string save = Saved(character);
			HashSet<string> tags = new HashSet<string>(Trees.SelectMany(kind => FormHost.Nodes(FormHost.ControlField<TreeView>(form, TreeName(kind)).Nodes))
				.Select(node => Convert.ToString(node.Tag)));
			foreach (KeyValuePair<string, string> item in Ids.Where(item => KindOf(item.Key) == KindOf(deleted)))
			{
				bool gone = IsIn(deleted, item.Key);
				bool saveIsWrong = save.Contains("<guid>" + item.Value) == gone;
				bool treeIsWrong = tags.Contains(item.Value) == gone;
				if (saveIsWrong && treeIsWrong)
					yield return (gone ? "leaves " : "takes ") + item.Key;
				else if (saveIsWrong)
					yield return (gone ? "leaves in the save " : "takes from the save ") + item.Key;
				else if (treeIsWrong)
					yield return (gone ? "leaves in the tree " : "takes from the tree ") + item.Key;
				if (WithBonus.Contains(item.Key) && save.Contains("<sourcename>" + item.Value) == gone)
					yield return (gone ? "leaves the bonus of " : "takes the bonus of ") + item.Key;
			}
			if (!FormHost.IsDirty(form))
				yield return "not a change";
		}

		// By what is wrong: the last word of a fault is the item, "./" stands for the one the case is about.
		internal static IEnumerable<string> Grouped(IEnumerable<string> faults, string about)
		{
			return faults.GroupBy(fault => fault.Substring(0, fault.LastIndexOf(' ')), fault => fault.Substring(fault.LastIndexOf(' ') + 1))
				.Select(items => items.Key + " " + string.Join(", ", items.Select(item => item.Replace(about + "/", "./"))));
		}

		internal static bool IsIn(string holder, string item)
		{
			return item == holder || item.StartsWith(holder + "/");
		}

		internal static string KindOf(string item)
		{
			switch (item.Split('/')[0])
			{
				case "ware": return "Cyberware";
				case "armor": return "Armor";
				case "rifle": return "Weapon";
				case "skill": return "Weapon";
				case "pack": return "Gear";
				default: return "Vehicle";
			}
		}

		internal static string LocationOf(string kind)
		{
			return kind + " shelf";
		}

		// The weapon an item brings is among the weapons, in a vehicle beside the item.
		internal static string ShownAs(string item)
		{
			return item.Contains("/gun") && !InVehicle(item) ? "Weapon" : KindOf(item);
		}

		internal static string TreeOf(string item)
		{
			return TreeName(ShownAs(item));
		}

		internal static string TreeName(string kind)
		{
			return "tre" + kind + (kind == "Weapon" || kind == "Vehicle" ? "s" : "");
		}

		// As in the app: without a window, a tree selects nothing after a removal.
		internal static void ShowTrees(Form form)
		{
			foreach (string kind in Trees)
				Assert.NotEqual(IntPtr.Zero, FormHost.ControlField<TreeView>(form, TreeName(kind)).Handle);
		}

		internal static string Saved(Character character)
		{
			string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".chum");
			string name = character.FileName;
			try
			{
				character.FileName = path;
				character.Save();
				return File.ReadAllText(path);
			}
			finally
			{
				character.FileName = name;
				File.Delete(path);
			}
		}
	}
}
