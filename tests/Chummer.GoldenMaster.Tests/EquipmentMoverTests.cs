using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What stacks and moved equipment keep of their weapons and bonuses.
	[Collection(AppHost.Collection)]
	public class EquipmentMoverTests
	{
		private readonly Character character = new Character();
		private readonly ImprovementManager improvements;
		private readonly EquipmentRemover remover;
		private readonly EquipmentMover mover;

		public EquipmentMoverTests()
		{
			improvements = new ImprovementManager(character);
			remover = new EquipmentRemover(character, improvements);
			mover = new EquipmentMover(character, improvements, remover);
		}

		// Saves from before the fix hold split stacks that share a weapon.
		[Theory]
		[InlineData("merge", false)]
		[InlineData("merge", true)]
		[InlineData("use up the original", false)]
		[InlineData("use up the original", true)]
		[InlineData("use up the copy", false)]
		[InlineData("use up the copy", true)]
		[InlineData("stow the original", false)]
		[InlineData("stow the original", true)]
		public void TheRestOfASplitStackKeepsWeaponsAndBonuses(string way, bool shared)
		{
			Gear kit = Bought(2, character.Gear, character.Weapons);
			Gear copy = mover.Split(kit, 1);
			if (shared)
			{
				copy.WeaponID = kit.WeaponID;
				copy.Children[0].WeaponID = kit.Children[0].WeaponID;
			}

			EquipmentRemoval removal = way == "merge" ? mover.Merge(kit, copy, 1)
				: way == "stow the original" ? mover.MoveToVehicle(kit, NewVan(), 1).Removal
				: mover.Reduce(way == "use up the copy" ? copy : kit);

			Assert.Empty(removal.WeaponIds);
			AssertComplete(Assert.Single(character.Gear));
		}

		// Deleting hands nothing over, unlike using up.
		[Fact]
		public void ADeletedCopyLeavesTheOriginalItsWeaponsAndBonuses()
		{
			Gear kit = Bought(2, character.Gear, character.Weapons);

			remover.RemoveGear(mover.Split(kit, 1).InternalId);

			AssertComplete(kit);
		}

		[Fact]
		public void TheStackMergedIntoComesFirst()
		{
			Gear kit = Bought(3, character.Gear, character.Weapons);
			mover.Split(kit, 1);
			Gear chosen = mover.Split(kit, 1);

			mover.Merge(kit, chosen, 1);

			AssertComplete(chosen);
		}

		[Fact]
		public void EquippedAgainGearGivesItsBonusesAgain()
		{
			Gear kit = Bought(1, character.Gear, character.Weapons);
			MainController controller = new MainController(character);

			controller.ChangeGearEquippedStatus(kit, false);
			Assert.Empty(character.Improvements);
			controller.ChangeGearEquippedStatus(kit, true);

			AssertComplete(kit);
		}

		[Fact]
		public void MergingTwoBoughtStacksLeavesOneSetOfWeaponsAndBonuses()
		{
			Gear kit = Bought(1, character.Gear, character.Weapons), other = Bought(1, character.Gear, character.Weapons);

			Assert.Equal(2, mover.Merge(kit, other, 1).WeaponIds.Count);

			AssertComplete(other);
		}

		// The checkbox of the form takes only the stack off, its plugins stay equipped.
		[Fact]
		public void AStackThatIsNotEquippedTakesOverTheWeaponsOnly()
		{
			Gear kit = Bought(2, character.Gear, character.Weapons);
			Gear copy = mover.Split(kit, 1);
			copy.Equipped = false;

			mover.Merge(kit, copy, 1);

			Assert.Equal(new[] { copy.WeaponID, copy.Children[0].WeaponID }, character.Weapons.Select(weapon => weapon.InternalId));
			Assert.Empty(Sources());
		}

		// The stack beside the copy has a set of its own.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void TheStackThatLacksWeaponsAndBonusesGetsThem(bool merged)
		{
			Gear kit = Bought(2, character.Gear, character.Weapons);
			Gear complete = Bought(1, character.Gear, character.Weapons);
			Gear copy = mover.Split(kit, 1);
			string[] weapons = { kit.WeaponID, kit.Children[0].WeaponID };

			EquipmentRemoval removal = merged ? mover.Merge(kit, complete, 1) : mover.Reduce(kit);

			Assert.Empty(removal.WeaponIds);
			Assert.Equal(weapons, new[] { copy.WeaponID, copy.Children[0].WeaponID });
			Assert.Equal(4, character.Weapons.Count);
			Assert.Equal(new[] { copy, copy.Children[0], complete, complete.Children[0] }.Select(gear => gear.InternalId), Sources());
		}

		[Fact]
		public void TheBonusesPassAStackThatIsNotEquipped()
		{
			Gear kit = Bought(3, character.Gear, character.Weapons);
			mover.Split(kit, 1).Equipped = false;
			Gear equipped = mover.Split(kit, 1);

			Assert.Empty(mover.Reduce(kit).WeaponIds);

			Assert.Equal(2, character.Weapons.Count);
			Assert.Equal(new[] { equipped.InternalId, equipped.Children[0].InternalId }, Sources());
		}

		// As in a save from before the fix.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AWeaponThatIsStillElsewhereIsNotReportedAsGone(bool carried)
		{
			Vehicle first = NewVan();
			Gear kit = carried ? Bought(1, character.Gear, character.Weapons) : Bought(1, first.Gear, first.Weapons);
			Gear copy = Bought(1, NewVan().Gear, null);
			copy.WeaponID = kit.WeaponID;

			Assert.Empty(mover.ReduceInVehicle(copy).WeaponIds);
			Assert.Equal(2, (carried ? mover.Reduce(kit) : mover.ReduceInVehicle(kit)).WeaponIds.Count);
		}

		[Fact]
		public void ACopyInAnotherVehicleDoesNotReferToTheWeapon()
		{
			Vehicle first = NewVan(), second = NewVan();
			Gear kit = Bought(2, first.Gear, first.Weapons);
			Gear carried = mover.MoveToInventory(kit, 1).Item;
			Gear copy = mover.MoveToVehicle(carried, second, 1).Item;

			Assert.Empty(mover.ReduceInVehicle(copy).WeaponIds);

			Assert.Equal(2, first.Weapons.Count);
		}

		// Unequipped gear gives nothing, nor do the plugins in it.
		[Theory]
		[InlineData(true, true, 2)]
		[InlineData(true, false, 1)]
		[InlineData(false, true, 0)]
		public void MountingAndDismountingAWeaponRepeatsNoBonus(bool equipped, bool pluginEquipped, int bonuses)
		{
			Weapon rifle = new Weapon(character) { Name = "rifle", Location = "shelf" };
			character.Weapons.Add(rifle);
			WeaponAccessory scope = new WeaponAccessory(character) { Name = "scope", Parent = rifle };
			rifle.WeaponAccessories.Add(scope);
			Gear kit = Bought(1, scope.Gear, null);
			kit.Equipped = equipped;
			kit.Children[0].Equipped = pluginEquipped;
			VehicleMod mount = new VehicleMod(character) { Name = "Weapon Mount" };
			NewVan().Mods.Add(mount);

			for (int i = 0; i < 2; i++)
			{
				mover.MoveToVehicle(rifle, mount);
				Assert.Equal("", rifle.Location);
				Assert.Empty(character.Improvements);
				Assert.Equal(RemovalRefusal.None, mover.MoveToInventory(rifle));
			}

			Assert.Equal(new[] { kit.InternalId, kit.Children[0].InternalId }.Take(bonuses), Sources());
			mover.MoveToVehicle(rifle, mount);
			Assert.Empty(character.Improvements);
		}

		[Theory]
		[InlineData(true, 2)]
		[InlineData(false, 0)]
		public void GearOutOfAVehicleGivesItsBonusesIfItIsEquipped(bool equipped, int bonuses)
		{
			Gear kit = Bought(1, NewVan().Gear, null);
			kit.Equipped = equipped;

			Gear carried = mover.MoveToInventory(kit, 1).Item;

			Assert.Equal(new[] { carried.InternalId, carried.Children[0].InternalId }.Take(bonuses), Sources());
			mover.Reduce(carried);
			Assert.Empty(character.Improvements);
		}

		[Theory]
		[InlineData("Foci", true)]
		[InlineData("Foci", false)]
		[InlineData("Stacked Focus", true)]
		[InlineData("Stacked Focus", false)]
		public void AFocusGivesItsBonusOnlyWhileItIsBonded(string category, bool bonded)
		{
			Gear focus = NewGear("focus", 1, null);
			focus.Category = category;
			focus.Bonded = bonded && category == "Foci";
			StackedFocus stack = new StackedFocus(character) { GearId = focus.InternalId, Bonded = bonded };
			stack.Gear.Add(NewGear("inside", 1, null));
			character.StackedFoci.Add(stack);

			new CommonFunctions(character).AddGearBonus(focus, improvements);

			Assert.Equal(new[] { category == "Foci" ? focus.InternalId : stack.InternalId }.Take(bonded ? 1 : 0), Sources());
		}

		private Vehicle NewVan()
		{
			Vehicle van = new Vehicle(character) { Name = "van" };
			character.Vehicles.Add(van);
			return van;
		}

		// - with a plugin, both bring a weapon into the given list
		// - carried gear gives its bonuses, with a chosen value
		private Gear Bought(int quantity, List<Gear> holder, List<Weapon> weapons)
		{
			Gear kit = NewGear("kit", quantity, weapons);
			Gear part = NewGear("part", 1, weapons);
			part.Parent = kit;
			kit.Children.Add(part);
			holder.Add(kit);
			if (holder == character.Gear || character.Weapons.Any(weapon => weapon.WeaponAccessories.Any(accessory => accessory.Gear == holder)))
				foreach (Gear gear in new[] { kit, part })
				{
					improvements.ForcedValue = gear.Extra;
					Assert.True(improvements.CreateImprovements(Improvement.ImprovementSource.Gear, gear.InternalId, gear.Bonus, false, 1, gear.Name));
				}
			return kit;
		}

		private Gear NewGear(string name, int quantity, List<Weapon> weapons)
		{
			Gear gear = ProbeObjects.NewGear(character, name, weapons);
			gear.Category = "Tools";
			gear.Extra = "Pistols";
			gear.Quantity = quantity;
			gear.Bonus = ProbeObjects.Bonus("<selecttext />");
			return gear;
		}

		private void AssertComplete(Gear kit)
		{
			Assert.Equal(new[] { kit.WeaponID, kit.Children[0].WeaponID }, character.Weapons.Select(weapon => weapon.InternalId));
			Assert.Equal(new[] { kit.InternalId, kit.Children[0].InternalId }, Sources());
		}

		private string[] Sources()
		{
			return character.Improvements.Select(entry => entry.SourceName).ToArray();
		}
	}
}
