using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What the Delete buttons for equipment take along and what they leave.
	[Collection(AppHost.Collection)]
	public class EquipmentRemovalTests
	{
		private static readonly string[] Trees = { "Cyberware", "Armor", "Weapon", "Gear", "Vehicle" };

		// - an item takes along whatever is inside it, and nothing else
		// - one form per tree: opening it is slow, and so is every click with much equipment
		// - all trees at once ran into the time limit of the form host under Stryker
		[Theory]
		[MemberData(nameof(FormsAndTrees))]
		public void AnItemTakesAlongWhatIsInsideIt(string fixture, string kind)
		{
			string[] items = Outfit.Deletable.Where(item => KindOf(item) == kind).ToArray();
			Outfit[] outfits = null;
			Dictionary<string, string> faults = new Dictionary<string, string>();
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);
				for (int i = 0; i < items.Length; i++)
				{
					string fault = FaultOf(form, character, outfits[i], items[i]);
					if (fault != "")
						faults.Add(items[i], fault);
				}
			}, dialog => false, character => outfits = items.Select(item => new Outfit(character, kind)).ToArray(),
				new[] { FormHost.IDYES, FormHost.IDOK });
			Assert.Equal("", Lines(faults));
		}

		public static IEnumerable<object[]> FormsAndTrees()
		{
			return from fixture in new[] { DeleteButtonTests.MagicianInCreation, KarmaRaiseTests.Magician }
				from kind in Trees
				select new object[] { fixture, kind };
		}

		private static string FaultOf(Form form, Character character, Outfit outfit, string deleted)
		{
			TreeView tree = FormHost.ControlField<TreeView>(form, TreeOf(deleted));
			FormHost.SetClean(form);
			KarmaUndoTests.Pick(form, tree.Name, outfit.Ids[deleted]);

			FormHost.Click(form, "cmdDelete" + KindOf(deleted) + "_Click");

			string save = Saved(character);
			HashSet<string> tags = new HashSet<string>(Trees.SelectMany(kind => FormHost.Nodes(FormHost.ControlField<TreeView>(form, TreeName(kind)).Nodes))
				.Select(node => Convert.ToString(node.Tag)));
			List<string> faults = new List<string>();
			foreach (KeyValuePair<string, string> item in outfit.Ids.Where(item => KindOf(item.Key) == KindOf(deleted)))
			{
				bool gone = item.Key == deleted || item.Key.StartsWith(deleted + "/");
				if (save.Contains("<guid>" + item.Value) == gone)
					faults.Add((gone ? "keeps " : "loses ") + item.Key);
				if (tags.Contains(item.Value) == gone)
					faults.Add((gone ? "shows " : "hides ") + item.Key);
				if (outfit.WithBonus.Contains(item.Key) && save.Contains("<sourcename>" + item.Value) == gone)
					faults.Add((gone ? "keeps bonus of " : "loses bonus of ") + item.Key);
			}
			if (!FormHost.IsDirty(form))
				faults.Add("not a change");
			return string.Join(", ", faults);
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, false)]
		[InlineData(DeleteButtonTests.MagicianInCreation, true)]
		[InlineData(KarmaRaiseTests.Magician, false)]
		[InlineData(KarmaRaiseTests.Magician, true)]
		public void AnItemThatBelongsToAnotherStays(string fixture, bool ignoreRules)
		{
			Outfit outfit = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);
				string before = Saved(character);
				foreach (string item in new[] { "ware/gun", "pack/gun", "van/gear/gun", "skill" })
				{
					KarmaUndoTests.Pick(form, TreeOf(item.EndsWith("/gun") && !item.StartsWith("van") ? "rifle" : item), outfit.Ids[item]);
					FormHost.Click(form, item.StartsWith("van") ? "cmdDeleteVehicle_Click" : "cmdDeleteWeapon_Click");
				}
				Assert.Equal(before, Saved(character));

				KarmaUndoTests.Pick(form, "treCyberware", outfit.Ids["ware/builtin"]);
				FormHost.Click(form, "cmdDeleteCyberware_Click");
				// Only creation lets an ignored rule set take it.
				Assert.Equal(!ignoreRules || character.Created, Saved(character) == before);
			}, dialog => false, character =>
			{
				character.IgnoreRules = ignoreRules;
				outfit = new Outfit(character);
				outfit.AddRefused();
			}, new[] { FormHost.IDYES, FormHost.IDOK });
			Assert.Equal(new[] { "Cyberweapon", "Gear Weapon", "Gear Weapon", "Quality Weapon" },
				result.DialogTitles.Where(title => title.StartsWith("Cannot Remove")).Select(title => title.Substring(14)).Take(4));
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, "Armor", "armor")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "Weapon", "rifle")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "Gear", "pack")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "Vehicle", "van/stored")]
		[InlineData(KarmaRaiseTests.Magician, "Armor", "armor")]
		[InlineData(KarmaRaiseTests.Magician, "Weapon", "rifle")]
		[InlineData(KarmaRaiseTests.Magician, "Gear", "pack")]
		[InlineData(KarmaRaiseTests.Magician, "Vehicle", "van/stored")]
		public void ADeletedLocationLeavesItsItems(string fixture, string kind, string stored)
		{
			Outfit outfit = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);
				string tree = TreeName(kind);
				TreeNode node = KarmaUndoTests.Node(form, tree, outfit.Ids[stored]);
				TreeNode location = node.Parent;
				Assert.Equal(LocationOf(kind), location.Text);
				TreeNode home = kind == "Vehicle" ? location.Parent : node.TreeView.Nodes[0];
				string[] inside = FormHost.Nodes(node.Nodes).Select(child => Convert.ToString(child.Tag)).ToArray();
				Assert.NotEmpty(inside);
				home.Collapse();
				node.TreeView.SelectedNode = location;
				FormHost.SetClean(form);

				FormHost.Click(form, "cmdDelete" + kind + "_Click");

				node = KarmaUndoTests.Node(form, tree, outfit.Ids[stored]);
				Assert.Same(home, node.Parent);
				Assert.True(home.IsExpanded);
				Assert.Equal(inside, FormHost.Nodes(node.Nodes).Select(child => Convert.ToString(child.Tag)));
				Assert.DoesNotContain(LocationOf(kind), FormHost.Nodes(node.TreeView.Nodes).Select(left => left.Text));
				Assert.DoesNotContain(">" + LocationOf(kind) + "<", Saved(character));
				Assert.True(FormHost.IsDirty(form));
			}, dialog => false, character =>
			{
				outfit = new Outfit(character);
				outfit.Store(kind);
			}, new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, "van/mount/turret/scope/gear")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "van/mount/arm/gun/scope/gear")]
		[InlineData(KarmaRaiseTests.Magician, "van/mount/turret/scope/gear")]
		[InlineData(KarmaRaiseTests.Magician, "van/mount/arm/gun/scope/gear")]
		public void GearDraggedOutOfAnAccessoryIsThereOnce(string fixture, string dragged)
		{
			Outfit outfit = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ShowTrees(form);
				KarmaUndoTests.Pick(form, "treVehicles", outfit.Ids[dragged]);
				TreeNode location = KarmaUndoTests.Node(form, "treVehicles", outfit.Ids["van/stored"]).Parent;

				new MainController(character).MoveVehicleGearParent(0, location, location.TreeView, null);

				Assert.Same(location, KarmaUndoTests.Node(form, "treVehicles", outfit.Ids[dragged]).Parent);
				Assert.Equal(2, Saved(character).Split(new[] { "<guid>" + outfit.Ids[dragged] }, StringSplitOptions.None).Length);
			}, dialog => false, character => outfit = new Outfit(character), new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData("van/gear")]
		[InlineData("van/gear/box")]
		[InlineData("van/mount/turret/scope/gear")]
		[InlineData("van/mount/arm/gun/scope/gear")]
		public void TheLastPieceOfVehicleGearGoes(string reduced)
		{
			Outfit outfit = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				ShowTrees(form);
				KarmaUndoTests.Pick(form, "treVehicles", outfit.Ids[reduced]);

				FormHost.Click(form, "cmdVehicleGearReduceQty_Click");

				Assert.DoesNotContain("<guid>" + outfit.Ids[reduced], Saved(character));
			}, dialog => false, character => outfit = new Outfit(character), new[] { FormHost.IDYES });
		}

		private static string Lines(Dictionary<string, string> faults)
		{
			return string.Join("\n", faults.OrderBy(fault => fault.Key, StringComparer.Ordinal).Select(fault => fault.Key + ": " + fault.Value));
		}

		private static string KindOf(string item)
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

		private static string LocationOf(string kind)
		{
			return kind + " shelf";
		}

		private static string TreeOf(string item)
		{
			return TreeName(KindOf(item));
		}

		private static string TreeName(string kind)
		{
			return "tre" + kind + (kind == "Weapon" || kind == "Vehicle" ? "s" : "");
		}

		// As in the app: without a window, a tree selects nothing after a removal.
		private static void ShowTrees(Form form)
		{
			foreach (string kind in Trees)
				Assert.NotEqual(IntPtr.Zero, FormHost.ControlField<TreeView>(form, TreeName(kind)).Handle);
		}

		private static string Saved(Character character)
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

		// - one of everything, nested as deep as the forms show it
		// - named after its place: what an item contains starts with its own name
		private sealed class Outfit
		{
			internal static readonly string[] Deletable =
			{
				"ware", "ware/part", "ware/part/chip", "ware/chip", "ware/chip/sub",
				"armor", "armor/mod", "armor/gear", "armor/gear/sub",
				"rifle", "rifle/stock", "rifle/scope", "rifle/scope/gear", "rifle/scope/gear/sub",
				"rifle/under", "rifle/under/stock", "rifle/under/scope", "rifle/under/scope/gear",
				"pack", "pack/box", "pack/box/bag",
				"van", "van/gear", "van/gear/box", "van/gear/box/bag", "van/stored", "van/mount", "van/mount/arm",
				"van/mount/arm/gun/scope", "van/mount/arm/gun/scope/gear",
				"van/mount/turret", "van/mount/turret/stock", "van/mount/turret/scope", "van/mount/turret/scope/gear",
				"van/mount/turret/under", "van/mount/turret/under/stock", "van/mount/turret/under/scope",
				"van/mount/turret/under/scope/gear",
			};

			internal readonly Dictionary<string, string> Ids = new Dictionary<string, string>();
			internal readonly HashSet<string> WithBonus = new HashSet<string>();
			private readonly Character character;
			private readonly Cyberware ware;
			private readonly Armor armor;
			private readonly Weapon rifle;
			private readonly Gear pack;
			private readonly Vehicle van;

			// Without a kind, one of every tree.
			internal Outfit(Character character, string kind = null)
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
					van = Add("van", new Vehicle(character) { Avail = "0", Cost = "0", Accel = "0/0" }, character.Vehicles);
					FillVan();
				}
			}

			private Cyberware AddImplant()
			{
				Cyberware ware = AddWare("ware", character.Cyberware, character.Weapons);
				Cyberware part = AddWare("ware/part", ware.Children, character.Weapons);
				part.Parent = ware;
				AddGear("ware/part/chip", part.Gear, character.Weapons);
				AddScope("ware/part/gun", character.Weapons.Find(weapon => weapon.InternalId == part.WeaponID), character.Weapons);
				AddGear("ware/chip/sub", AddGear("ware/chip", ware.Gear, character.Weapons));
				return ware;
			}

			private Armor AddArmor()
			{
				Armor armor = Add("armor", new Armor(character) { Avail = "0" }, character.Armor, Improvement.ImprovementSource.Armor);
				ArmorMod mod = Add("armor/mod", new ArmorMod(character) { Avail = "0", Cost = "0", Parent = armor }, armor.ArmorMods,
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
				AddGear("van/stored/box", AddGear("van/stored", van.Gear, van.Weapons));
				Store("Vehicle");
				VehicleMod mount = Add("van/mount", new VehicleMod(character) { Avail = "0", Cost = "0" }, van.Mods);
				AddArmedWeapon("van/mount/turret", mount.Weapons, van.Weapons);
				Cyberware arm = AddWare("van/mount/arm", mount.Cyberware, van.Weapons);
				AddScope("van/mount/arm/gun", van.Weapons.Find(weapon => weapon.InternalId == arm.WeaponID), van.Weapons);
			}

			internal void AddRefused()
			{
				AddWeapon("skill", character.Weapons, "Quality");
				Cyberware builtIn = AddWare("ware/builtin", ware.Children, character.Weapons);
				builtIn.Parent = ware;
				builtIn.Capacity = "[*]";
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
				Gear gear = Add(name, new Gear(character) { Avail = "0", Cost = "0", Capacity = "0" }, holder,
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
				Cyberware cyberware = Add(name, new Cyberware(character) { Avail = "0", Cost = "0", Capacity = "0", ESS = "0" }, holder,
					InVehicle(name) ? (Improvement.ImprovementSource?)null : Improvement.ImprovementSource.Cyberware);
				cyberware.WeaponID = AddWeapon(name + "/gun", weapons, "Cyberware Blades").InternalId;
				return cyberware;
			}

			// With an accessory that holds gear, a mod, and an underbarrel weapon equipped the same way.
			private Weapon AddArmedWeapon(string name, List<Weapon> holder, List<Weapon> gearWeapons)
			{
				Weapon weapon = AddWeapon(name, holder, "Light Pistols");
				weapon.IsUnderbarrelWeapon = name.EndsWith("/under");
				AddScope(name, weapon, gearWeapons);
				Add(name + "/stock", new WeaponMod(character) { Avail = "0", Cost = "0", Parent = weapon }, weapon.WeaponMods);
				if (!weapon.IsUnderbarrelWeapon)
					AddArmedWeapon(name + "/under", weapon.UnderbarrelWeapons, gearWeapons);
				return weapon;
			}

			private void AddScope(string name, Weapon weapon, List<Weapon> gearWeapons)
			{
				WeaponAccessory scope = Add(name + "/scope", new WeaponAccessory(character) { Avail = "0", Cost = "0", RC = "0", Parent = weapon },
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
		}
	}
}
