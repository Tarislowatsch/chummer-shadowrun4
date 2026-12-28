using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.EquipmentOutfit;

namespace Chummer.GoldenMaster.Tests
{
	// What the Sell commands for equipment pay, book and take along.
	[Collection(AppHost.Collection)]
	public class EquipmentSaleTests
	{
		private static readonly Dictionary<string, string> Handlers = new Dictionary<string, string>
		{
			{ "Cyberware", "tsCyberwareSell_Click" },
			{ "Armor", "tsArmorSell_Click" },
			{ "Weapon", "tsWeaponSell_Click" },
			{ "Gear", "sellItemToolStripMenuItem_Click" },
			{ "Vehicle", "tsVehicleSell_Click" },
		};

		// - a sale without a fault is only its log entry: everything inside is paid for and gone
		// - whatever follows an entry is a fault, "./" is the sold item
		// - a second entry, or an entry that names another item, is one too
		private static readonly Dictionary<string, string> PinnedSales = new Dictionary<string, string>
		{
			{ "ware", "Sold Cyberware ware" },
			{ "ware/chip", "Sold Cyberwear Gear ware/chip" },
			{ "ware/chip/sub", "Sold Cyberwear Gear ware/chip/sub" },
			{ "ware/part", "Sold Cyberware ware/part" },
			{ "ware/part/chip", "Sold Cyberwear Gear ware/part/chip" },
			{ "ware/part/gun/scope", "Sold Weapon Accessory ware/part/gun/scope" },
			{ "ware/part/gun/scope/gear", "Sold Weapon Gear ware/part/gun/scope/gear" },
			{ "armor", "Sold Armor armor" },
			{ "armor/gear", "Sold Armor Gear armor/gear" },
			{ "armor/gear/sub", "Sold Armor Gear armor/gear/sub" },
			{ "armor/mod", "Sold Armor Mod armor/mod" },
			{ "rifle", "Sold Weapon rifle" },
			{ "rifle/scope", "Sold Weapon Accessory rifle/scope" },
			{ "rifle/scope/gear", "Sold Weapon Gear rifle/scope/gear" },
			{ "rifle/scope/gear/sub", "Sold Weapon Gear rifle/scope/gear/sub" },
			{ "rifle/stock", "Sold Weapon Mod rifle/stock" },
			{ "rifle/under", "Sold Weapon rifle/under" },
			{ "rifle/under/scope", "Sold Weapon Accessory rifle/under/scope" },
			{ "rifle/under/scope/gear", "Sold Weapon Gear rifle/under/scope/gear" },
			{ "rifle/under/stock", "Sold Weapon Mod rifle/under/stock" },
			{ "pack", "Sold Gear pack" },
			{ "pack/box", "Sold Gear pack/box" },
			{ "pack/box/bag", "Sold Gear pack/box/bag" },
			{ "van", "Sold Vehicle van" },
			{ "van/gear", "Sold Vehicle Gear van/gear" },
			{ "van/gear/box", "Sold Vehicle Gear van/gear/box" },
			{ "van/gear/box/bag", "Sold Vehicle Gear van/gear/box/bag" },
			{ "van/mount", "Sold Vehicle Mod van/mount" },
			{ "van/mount/arm", "Sold Vehicle Cyberware Plugin van/mount/arm" },
			{ "van/mount/arm/gun/scope", "Sold Vehicle Weapon Accessory van/mount/arm/gun/scope" },
			{ "van/mount/arm/gun/scope/gear", "Sold Vehicle Gear van/mount/arm/gun/scope/gear" },
			{ "van/mount/turret", "Sold Vehicle Weapon van/mount/turret" },
			{ "van/mount/turret/scope", "Sold Vehicle Weapon Accessory van/mount/turret/scope" },
			{ "van/mount/turret/scope/gear", "Sold Vehicle Gear van/mount/turret/scope/gear" },
			{ "van/mount/turret/scope/gear/sub", "Sold Vehicle Gear van/mount/turret/scope/gear/sub" },
			{ "van/mount/turret/stock", "Sold Vehicle Weapon Mod van/mount/turret/stock" },
			{ "van/mount/turret/under", "Sold Vehicle Weapon van/mount/turret/under" },
			{ "van/mount/turret/under/scope", "Sold Vehicle Weapon Accessory van/mount/turret/under/scope" },
			{ "van/mount/turret/under/scope/gear", "Sold Vehicle Gear van/mount/turret/under/scope/gear" },
			{ "van/mount/turret/under/stock", "Sold Vehicle Weapon Mod van/mount/turret/under/stock" },
			{ "van/stored", "Sold Vehicle Gear van/stored" },
			{ "van/stored/box", "Sold Vehicle Gear van/stored/box" },
			{ "van/stored/box/bag", "Sold Vehicle Gear van/stored/box/bag" },
		};

		private readonly HashSet<Form> asked = new HashSet<Form>();
		private bool cancelled;

		[Theory]
		[InlineData("Cyberware")]
		[InlineData("Armor")]
		[InlineData("Weapon")]
		[InlineData("Gear")]
		[InlineData("Vehicle")]
		public void AnItemIsSoldWithWhatIsInsideIt(string kind)
		{
			Dictionary<string, string> sales = OutcomePerCase(KarmaRaiseTests.Magician, DeletableIn(kind),
				(character, item) => new EquipmentOutfit(character, kind), Outcome, SellAt(25));
			PinnedLines.AssertEqual("Sales differ from the pin",
				PinnedSales.Where(sale => KindOf(sale.Key) == kind).ToDictionary(sale => sale.Key, sale => sale.Value), sales);
		}

		[Fact]
		public void ACancelledSaleChangesNothing()
		{
			cancelled = true;
			WithOutfit(25, null, (form, character, outfit) =>
			{
				string before = Saved(character);

				foreach (string item in EquipmentOutfit.Deletable)
				{
					Sell(form, outfit, item);
					Assert.Single(asked);
					Assert.False(FormHost.IsDirty(form));
				}

				Assert.Equal(before, Saved(character));
				Assert.Equal(outfit.Ids.Keys.Where(item => !item.EndsWith("/gun")).OrderBy(item => item),
					EquipmentOutfit.Deletable.OrderBy(item => item));
			});
		}

		[Fact]
		public void AnItemThatBelongsToAnotherIsNotSold()
		{
			FormHost.Result result = WithOutfit(25, null, (form, character, outfit) =>
			{
				string before = Saved(character);

				foreach (string item in BroughtByAnother.Concat(new[] { "skill", "ware/builtin", "van/builtin" }))
				{
					Sell(form, outfit, item);
					Assert.Empty(asked);
					Assert.False(FormHost.IsDirty(form));
				}

				Assert.Equal(before, Saved(character));
			}, (character, outfit) => outfit.AddRefused());
			Assert.Equal(new[] { "Cyberweapon", "Gear Weapon", "Gear Weapon", "Quality Weapon", "Cyberware", "Modification" }
				.Select(what => "Cannot Remove " + what), result.DialogTitles);
		}

		[Theory]
		[InlineData("Cyberware", null)]
		[InlineData("Armor", "armor")]
		[InlineData("Weapon", "rifle")]
		[InlineData("Gear", "pack")]
		[InlineData("Vehicle", "van/stored")]
		public void ARootOrALocationIsNotSold(string kind, string stored)
		{
			FormHost.Result result = WithOutfit(25, kind, (form, character, outfit) =>
			{
				TreeView tree = FormHost.ControlField<TreeView>(form, TreeName(kind));
				string before = Saved(character);
				List<TreeNode> nodes = new List<TreeNode> { tree.Nodes[0] };
				if (stored != null)
				{
					nodes.Add(KarmaUndoTests.Node(form, tree.Name, outfit.Ids[stored]).Parent);
					Assert.Equal(LocationOf(kind), nodes[1].Text);
				}
				foreach (TreeNode node in nodes)
				{
					tree.SelectedNode = node;
					FormHost.SetClean(form);

					FormHost.Click(form, Handlers[kind]);

					Assert.False(FormHost.IsDirty(form));
				}
				Assert.Equal(before, Saved(character));
			}, (character, outfit) =>
			{
				if (stored != null)
					outfit.Store(kind);
			});
			Assert.Empty(result.DialogTitles);
		}

		// The form asks before it opens the dialog, another caller may not.
		[Fact]
		public void TheSaleItselfRefusesToo()
		{
			Character character = new Character();
			EquipmentOutfit outfit = new EquipmentOutfit(character);
			outfit.AddRefused();
			EquipmentSeller seller = new EquipmentSeller(character, new EquipmentRemover(character, new ImprovementManager(character)));
			int mods = character.Vehicles[0].Mods.Count;

			Assert.Equal(RemovalRefusal.IncludedVehicleMod, seller.SellVehicle(outfit.Ids["van/builtin"], 1).Refusal);
			Assert.Equal(RemovalRefusal.QualityWeapon, seller.SellWeapon(outfit.Ids["skill"], 1).Refusal);

			Assert.Equal(mods, character.Vehicles[0].Mods.Count);
			Assert.Contains(character.Weapons, weapon => weapon.InternalId == outfit.Ids["skill"]);
			Assert.Empty(character.ExpenseEntries);
			Assert.Equal(0, character.Nuyen);
		}

		[Fact]
		public void AnUnknownItemIsNotSold()
		{
			Character character = new Character();
			new EquipmentOutfit(character);
			EquipmentSeller seller = new EquipmentSeller(character, new EquipmentRemover(character, new ImprovementManager(character)));

			foreach (Func<string, double, EquipmentRemoval> sell in new Func<string, double, EquipmentRemoval>[]
				{ seller.SellCyberware, seller.SellArmor, seller.SellWeapon, seller.SellGear, seller.SellVehicle })
			{
				EquipmentRemoval removal = sell("unknown", 1);
				Assert.Equal(RemovalRefusal.NotFound, removal.Refusal);
				Assert.Empty(removal.WeaponIds);
			}

			Assert.Empty(character.ExpenseEntries);
			Assert.Equal(0, character.Nuyen);
		}

		[Theory]
		[InlineData(5, 50, 2)]
		[InlineData(7, 50, 4)]
		[InlineData(999, 33, 330)]
		[InlineData(100, 0, 0)]
		[InlineData(100, 150, 150)]
		public void ASalePaysWholeNuyen(int cost, int percent, int paid)
		{
			WithOutfit(percent, "Cyberware", (form, character, outfit) =>
			{
				int nuyen = character.Nuyen;

				Sell(form, outfit, "ware/part/chip");

				Assert.Equal(paid, character.Nuyen - nuyen);
				Assert.Equal(paid, character.ExpenseEntries.Last().Amount);
			}, (character, outfit) => character.Cyberware.Last().Children[0].Gear[0].Cost = cost.ToString());
		}

		[Fact]
		public void AModOfAWeaponWithoutAccessoriesIsSold()
		{
			WithOutfit(25, "Weapon", (form, character, outfit) =>
			{
				Sell(form, outfit, "rifle/stock");

				Assert.Equal("Sold Weapon Mod rifle/stock", character.ExpenseEntries.Last().Reason);
				Assert.Empty(character.Weapons.Last().WeaponMods);
			}, (character, outfit) =>
			{
				character.Weapons.RemoveAll(weapon => weapon.InternalId != outfit.Ids["rifle"]);
				character.Weapons[0].WeaponAccessories.Clear();
				character.Weapons[0].UnderbarrelWeapons.Clear();
			});
		}

		[Fact]
		public void BiowareIsBookedAsBioware()
		{
			WithOutfit(25, "Cyberware", (form, character, outfit) =>
			{
				Sell(form, outfit, "ware/part");

				Assert.Equal("Sold Bioware ware/part", character.ExpenseEntries.Last().Reason);
			}, (character, outfit) => character.Cyberware.Last().Children[0].SourceType = Improvement.ImprovementSource.Bioware);
		}

		// The better sensor is part of what the mod was worth.
		[Fact]
		public void AModThatImprovedTheSensorTakesThatAlong()
		{
			WithOutfit(100, "Vehicle", (form, character, outfit) =>
			{
				Vehicle van = character.Vehicles.Last();
				int nuyen = character.Nuyen;
				int worth = van.TotalCost;

				Sell(form, outfit, "van/mount");

				Assert.Equal("Large Drone Sensor", van.Gear[0].Name);
				Assert.Equal(worth - van.TotalCost, character.Nuyen - nuyen);
			}, (character, outfit) =>
			{
				Vehicle van = character.Vehicles.Last();
				ImproveSensor(van.Mods[0], van.Gear[0]);
				// Vehicle.TotalCost knows nothing of the accessory on the weapon the arm brings.
				van.Mods[0].Cyberware.Clear();
			});
		}

		// The list can show what the search does not find, such as gear without a name.
		[Theory]
		[InlineData("Cyberware", "ware")]
		[InlineData("Armor", "armor")]
		[InlineData("Weapon", "rifle")]
		[InlineData("Gear", "pack")]
		[InlineData("Vehicle", "van")]
		public void AnItemThatIsNotFoundStaysInTheList(string kind, string item)
		{
			WithOutfit(25, kind, (form, character, outfit) =>
			{
				string before = Saved(character);
				TreeNode node = KarmaUndoTests.Node(form, TreeName(kind), outfit.Ids[item]);
				node.TreeView.SelectedNode = node;
				node.Tag = Guid.NewGuid().ToString();
				FormHost.SetClean(form);

				FormHost.Click(form, Handlers[kind]);

				Assert.Single(asked);
				Assert.NotNull(node.TreeView);
				Assert.False(FormHost.IsDirty(form));
				Assert.Equal(before, Saved(character));
			});
		}

		private FormHost.Result WithOutfit(int percent, string kind, Action<Form, Character, EquipmentOutfit> sale,
			Action<Character, EquipmentOutfit> prepare = null)
		{
			EquipmentOutfit outfit = null;
			return FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				ShowTrees(form);
				sale(form, character, outfit);
			}, SellAt(percent), character =>
			{
				outfit = new EquipmentOutfit(character, kind);
				prepare?.Invoke(character, outfit);
			});
		}

		// What is not confirmed is cancelled by the form host.
		private Func<Form, bool> SellAt(int percent)
		{
			return dialog =>
			{
				if (dialog is frmSellItem)
					asked.Add(dialog);
				return !cancelled && FormHost.Confirm<frmSellItem>(dialog,
					() => FormHost.ControlField<NumericUpDown>(dialog, "nudPercent").Value = percent);
			};
		}

		private void Sell(Form form, EquipmentOutfit outfit, string item)
		{
			asked.Clear();
			outfit.PickAndClick(form, item, Handlers[ShownAs(item)]);
		}

		private string Outcome(Form form, Character character, EquipmentOutfit outfit, string sold)
		{
			int nuyen = character.Nuyen;
			int entries = character.ExpenseEntries.Count;

			Sell(form, outfit, sold);

			ExpenseLogEntry[] booked = character.ExpenseEntries.Skip(entries).ToArray();
			Assert.All(booked, entry => Assert.Equal(ExpenseType.Nuyen, entry.Type));
			int paid = character.Nuyen - nuyen;
			Assert.Equal(paid, booked.Sum(entry => entry.Amount));
			IEnumerable<string> faults = outfit.Prices.Where(price => price.Value > 0 && IsIn(sold, price.Key) != ((paid * 4 & price.Value) != 0))
				.Select(price => (IsIn(sold, price.Key) ? "does not pay " : "pays ") + price.Key)
				.Concat(outfit.FaultsWithout(sold, form));
			return string.Join("; ", booked.Select(entry => entry.Reason)
				.Concat(asked.Count == 1 ? new string[0] : new[] { "asks " + asked.Count + " times" })
				.Concat(Grouped(faults, sold)));
		}
	}
}
