using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What a deleted piece of gear takes along, on the character and in the tree that shows its weapon.
	[Collection(AppHost.Collection)]
	public class GearDeletionTests
	{
		private Character _character = new Character();
		private readonly FormFunctions _functions;
		private readonly ImprovementManager _improvements;
		private readonly Dictionary<string, string> _names = new Dictionary<string, string>();

		public GearDeletionTests()
		{
			_functions = new FormFunctions(_character);
			_improvements = new ImprovementManager(_character);
		}

		[Fact]
		public void GearTakesItsWeaponsAlong()
		{
			Gear gear = NewGear("gear", _character.Weapons);
			gear.Children.Add(NewGear("child", _character.Weapons));
			gear.Children[0].Children.Add(NewGear("grandchild", _character.Weapons));
			NewGear("other", _character.Weapons);
			TreeView tree = Tree(Node("root", "other weapon", "gear weapon"),
				Node("Locker", "child weapon", "grandchild weapon"));

			_functions.DeleteGear(gear, tree, _improvements);

			Assert.Equal(new[] { "other weapon" }, WeaponNames(_character.Weapons));
			Assert.Equal(new[] { "root", "other weapon", "Locker" }, NodeNames(tree));
		}

		[Fact]
		public void GearTakesItsBonusesAlong()
		{
			Gear gear = NewGear("gear");
			gear.Children.Add(NewGear("child"));
			foreach (Gear source in new[] { gear, gear.Children[0], NewGear("other") })
				AddBonus(Improvement.ImprovementSource.Gear, source.InternalId);
			AddBonus(Improvement.ImprovementSource.Cyberware, gear.InternalId);

			_functions.DeleteGear(gear, Tree(), _improvements);

			Assert.Equal(new[] { "Gear other", "Cyberware gear" }, Bonuses());
		}

		[Theory]
		[InlineData("Foci", "other")]
		[InlineData("Metamagic Foci", "other")]
		[InlineData("Commlink", "gear, other")]
		public void AFocusIsNoLongerBound(string category, string expected)
		{
			Gear gear = NewGear("gear");
			gear.Category = category;
			foreach (Gear bound in new[] { gear, NewGear("other") })
				_character.Foci.Add(new Focus { GearId = bound.InternalId });

			_functions.DeleteGear(gear, Tree(), _improvements);

			Assert.Equal(expected, string.Join(", ", _character.Foci.Select(focus => _names[focus.GearId])));
		}

		[Theory]
		[InlineData("Stacked Focus", "other", "StackedFocus other")]
		[InlineData("Foci", "gear, other", "StackedFocus gear, StackedFocus other")]
		public void AStackedFocusGoesWithItsBonuses(string category, string stacks, string bonuses)
		{
			Gear gear = NewGear("gear");
			gear.Category = category;
			foreach (Gear stacked in new[] { gear, NewGear("other") })
			{
				StackedFocus stack = new StackedFocus(_character) { GearId = stacked.InternalId };
				_character.StackedFoci.Add(stack);
				_names.Add(stack.InternalId, _names[stacked.InternalId]);
				AddBonus(Improvement.ImprovementSource.StackedFocus, stack.InternalId);
			}

			_functions.DeleteGear(gear, Tree(), _improvements);

			Assert.Equal(stacks, string.Join(", ", _character.StackedFoci.Select(stack => _names[stack.GearId])));
			Assert.Equal(bonuses, string.Join(", ", Bonuses()));
		}

		[Fact]
		public void VehicleGearTakesItsWeaponsAlong()
		{
			Vehicle vehicle = new Vehicle(_character);
			Gear gear = NewGear("gear", vehicle.Weapons);
			gear.Children.Add(NewGear("child", vehicle.Weapons));
			NewGear("other", vehicle.Weapons);
			NewGear("carried", _character.Weapons);
			TreeNode root = Node("root", "bike", "van");
			root.Nodes[0].Nodes.Add(Node("other weapon"));
			root.Nodes[1].Nodes.AddRange(new[] { Node("child weapon"), Node("mod"), Node("gear weapon") });
			TreeView tree = Tree(root);

			_functions.DeleteVehicleGear(gear, tree, vehicle);

			Assert.Equal(new[] { "other weapon" }, WeaponNames(vehicle.Weapons));
			Assert.Equal(new[] { "carried weapon" }, WeaponNames(_character.Weapons));
			Assert.Equal(new[] { "root", "bike", "other weapon", "van", "mod" }, NodeNames(tree));
		}

		// A caller without a tree learns from the ids what to take off its screen.
		[Fact]
		public void DeletingReturnsTheWeaponsThatWent()
		{
			Vehicle vehicle = new Vehicle(_character);
			Gear carried = NewGear("carried", _character.Weapons);
			carried.Children.Add(NewGear("child", _character.Weapons));
			carried.Children.Add(NewGear("plain"));
			Gear stowed = NewGear("stowed", vehicle.Weapons);
			stowed.Children.Add(NewGear("part", vehicle.Weapons));

			Assert.Equal(new[] { "child weapon", "carried weapon" },
				_functions.DeleteGear(carried, _improvements).Select(id => _names[id]));
			Assert.Equal(new[] { "part weapon", "stowed weapon" },
				_functions.DeleteVehicleGear(stowed, vehicle).Select(id => _names[id]));
		}

		// - the Delete button of the vehicle tab: the first name is deleted, the others are inside it
		// - stored, mounted and slung gear has no parent: it lies in a location or in a weapon accessory
		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, "outer, inner, innermost")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "inner, innermost")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "innermost")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "stored")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "mounted")]
		[InlineData(DeleteButtonTests.MagicianInCreation, "slung")]
		[InlineData(KarmaRaiseTests.Magician, "outer, inner, innermost")]
		[InlineData(KarmaRaiseTests.Magician, "inner, innermost")]
		[InlineData(KarmaRaiseTests.Magician, "innermost")]
		[InlineData(KarmaRaiseTests.Magician, "stored")]
		[InlineData(KarmaRaiseTests.Magician, "mounted")]
		[InlineData(KarmaRaiseTests.Magician, "slung")]
		public void TheDeleteButtonTakesTheWeaponsOfVehicleGearAlong(string fixture, string deleted)
		{
			string[] gone = deleted.Split(new[] { ", " }, StringSplitOptions.None);
			Vehicle vehicle = null;
			List<Gear>[] places = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string id = _names.Single(name => name.Value == gone[0]).Key;
				KarmaUndoTests.Pick(form, "treVehicles", id);

				FormHost.Click(form, "cmdDeleteVehicle_Click");

				string[] left = new[] { "other", "outer", "inner", "innermost", "stored", "mounted", "slung" }.Except(gone).ToArray();
				Assert.Equal(left, GearNames(places.SelectMany(place => place)));
				Assert.Equal(left.Select(name => name + " weapon"), WeaponNames(vehicle.Weapons));
				IEnumerable<string> tags = FormHost.Nodes(FormHost.ControlField<TreeView>(form, "treVehicles").Nodes)
					.Select(node => Convert.ToString(node.Tag));
				Assert.Equal(left.Concat(left.Select(name => name + " weapon")).OrderBy(name => name),
					tags.Where(_names.ContainsKey).Select(tag => _names[tag]).OrderBy(name => name));
			}, dialog => false, character =>
			{
				_character = character;
				vehicle = new Vehicle(character) { Name = "van", Cost = "0", Accel = "10/20" };
				character.Vehicles.Add(vehicle);
				vehicle.Gear.Add(NewGear("other", vehicle.Weapons));
				vehicle.Gear.Add(NewGear("outer", vehicle.Weapons));
				vehicle.Gear[1].Children.Add(NewGear("inner", vehicle.Weapons));
				vehicle.Gear[1].Children[0].Children.Add(NewGear("innermost", vehicle.Weapons));
				vehicle.Locations.Add("Trunk");
				vehicle.Gear.Add(NewGear("stored", vehicle.Weapons));
				vehicle.Gear[2].Location = "Trunk";
				VehicleMod mount = new VehicleMod(character) { Name = "mount", Cost = "0" };
				vehicle.Mods.Add(mount);
				mount.Weapons.Add(new Weapon(character) { Name = "gun" });
				mount.Weapons[0].UnderbarrelWeapons.Add(new Weapon(character) { Name = "launcher" });
				places = new[] { vehicle.Gear, AccessoryGear(mount.Weapons[0]), AccessoryGear(mount.Weapons[0].UnderbarrelWeapons[0]) };
				places[1].Add(NewGear("mounted", vehicle.Weapons));
				places[2].Add(NewGear("slung", vehicle.Weapons));
			}, new[] { FormHost.IDYES });
		}

		private List<Gear> AccessoryGear(Weapon weapon)
		{
			WeaponAccessory accessory = new WeaponAccessory(_character) { Name = "accessory", Cost = "0", Parent = weapon };
			weapon.WeaponAccessories.Add(accessory);
			return accessory.Gear;
		}

		// With weapons given, the gear brings one named after it.
		private Gear NewGear(string name, ICollection<Weapon> weapons = null)
		{
			Gear gear = new Gear(_character) { Name = name };
			_names.Add(gear.InternalId, name);
			if (weapons != null)
			{
				Weapon weapon = new Weapon(_character) { Name = name + " weapon" };
				_names.Add(weapon.InternalId, weapon.Name);
				weapons.Add(weapon);
				gear.WeaponID = weapon.InternalId;
			}
			return gear;
		}

		private void AddBonus(Improvement.ImprovementSource source, string id)
		{
			_improvements.CreateImprovement("", source, id, Improvement.ImprovementType.Text, "");
		}

		private IEnumerable<string> Bonuses()
		{
			return _character.Improvements.Select(bonus => bonus.ImproveSource + " " + _names[bonus.SourceName]);
		}

		private static IEnumerable<string> GearNames(IEnumerable<Gear> gears)
		{
			return gears.SelectMany(gear => new[] { gear.Name }.Concat(GearNames(gear.Children)));
		}

		private static IEnumerable<string> WeaponNames(IEnumerable<Weapon> weapons)
		{
			return weapons.Select(weapon => weapon.Name);
		}

		private static IEnumerable<string> NodeNames(TreeView tree)
		{
			return FormHost.Nodes(tree.Nodes).Select(node => node.Text);
		}

		private static TreeView Tree(params TreeNode[] nodes)
		{
			TreeView tree = new TreeView();
			tree.Nodes.AddRange(nodes);
			return tree;
		}

		// A node for a weapon carries its id, any other its own text.
		private TreeNode Node(string text, params string[] children)
		{
			string id = _names.SingleOrDefault(name => name.Value == text).Key;
			return new TreeNode(text, children.Select(child => Node(child)).ToArray()) { Tag = id ?? text };
		}
	}
}
