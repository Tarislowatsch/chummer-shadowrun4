using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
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
			{ "ware", "Sold Cyberware ware; does not pay ./part/gun/scope, ./part/gun/scope/gear; leaves the bonus of ./part/chip, ./part/gun/scope/gear, ./chip, ./chip/sub; leaves ./part/chip/gun, ./part/gun/scope/gear/gun, ./chip/gun, ./chip/sub/gun" },
			{ "ware/chip", "Sold Cyberwear Gear ware/chip" },
			{ "ware/chip/sub", "Sold Cyberwear Gear ware/chip/sub" },
			{ "ware/part", "Sold Cyberware ware/part; does not pay ./gun/scope, ./gun/scope/gear; leaves the bonus of ./chip, ./gun/scope/gear; leaves ./chip/gun, ./gun/scope/gear/gun" },
			{ "ware/part/chip", "Sold Cyberwear Gear ware/part/chip" },
			{ "armor", "Sold Armor armor; leaves the bonus of ./gear, ./gear/sub; leaves ./gear/gun, ./gear/sub/gun" },
			{ "armor/gear", "Sold Armor Gear armor/gear" },
			{ "armor/gear/sub", "Sold Armor Gear armor/gear/sub" },
			{ "armor/mod", "Sold Armor Mod armor/mod" },
			{ "rifle", "Sold Weapon rifle; leaves the bonus of ./scope/gear, ./under/scope/gear, ./scope/gear/sub; leaves ./scope/gear/gun, ./under/scope/gear/gun, ./scope/gear/sub/gun" },
			{ "rifle/scope", "Sold Weapon Accessory rifle/scope; Sold Weapon Mod rifle/stock; pays rifle/stock; leaves the bonus of ./gear, ./gear/sub; leaves ./gear/gun, ./gear/sub/gun; takes rifle/stock" },
			{ "rifle/scope/gear", "Sold Weapon Gear rifle/scope/gear" },
			{ "rifle/scope/gear/sub", "Sold Weapon Gear rifle/scope/gear/sub" },
			{ "rifle/stock", "Sold Weapon Mod rifle/stock" },
			{ "rifle/under", "does not pay rifle/under, ./scope, ./scope/gear, ./stock; leaves rifle/under, ./scope, ./scope/gear, ./scope/gear/gun, ./stock; leaves the bonus of ./scope/gear; not a change" },
			{ "rifle/under/scope", "does not pay rifle/under/scope, ./gear; leaves rifle/under/scope, ./gear, ./gear/gun; leaves the bonus of ./gear; not a change" },
			{ "rifle/under/scope/gear", "Sold Weapon Gear rifle/under/scope/gear" },
			{ "rifle/under/stock", "does not pay rifle/under/stock; leaves rifle/under/stock; not a change" },
			{ "pack", "Sold Gear pack" },
			{ "pack/box", "Sold Gear pack/box" },
			{ "pack/box/bag", "Sold Gear ; does not pay pack/box/bag; leaves in the save pack/box/bag; leaves the bonus of pack/box/bag; leaves ./gun" },
			{ "van", "Sold Vehicle van; does not pay ./mount/arm/gun/scope, ./mount/arm/gun/scope/gear; leaves the bonus of ./gear, ./gear/box, ./gear/box/bag, ./stored, ./stored/box, ./mount/turret/scope/gear, ./mount/turret/under/scope/gear, ./mount/arm/gun/scope/gear" },
			{ "van/gear", "Sold Vehicle Gear van/gear; leaves the bonus of van/gear, ./box, ./box/bag; leaves ./box/gun, ./box/bag/gun" },
			{ "van/gear/box", "Sold Vehicle Gear van/gear/box; leaves the bonus of van/gear/box, ./bag; leaves ./gun, ./bag/gun" },
			{ "van/gear/box/bag", "Sold Vehicle Gear van/gear/box/bag" },
			{ "van/mount", "Sold Vehicle Mod van/mount; does not pay ./arm/gun/scope, ./arm/gun/scope/gear; leaves the bonus of ./turret/scope/gear, ./turret/under/scope/gear, ./arm/gun/scope/gear; leaves ./turret/scope/gear/gun, ./turret/under/scope/gear/gun, ./arm/gun, ./arm/gun/scope, ./arm/gun/scope/gear, ./arm/gun/scope/gear/gun" },
			{ "van/mount/arm", "Sold Vehicle Cyberware Plugin van/mount/arm; does not pay ./gun/scope, ./gun/scope/gear; leaves ./gun, ./gun/scope, ./gun/scope/gear, ./gun/scope/gear/gun; leaves the bonus of ./gun/scope/gear" },
			{ "van/mount/arm/gun/scope", "does not pay van/mount/arm/gun/scope, ./gear; leaves van/mount/arm/gun/scope, ./gear, ./gear/gun; leaves the bonus of ./gear" },
			{ "van/mount/arm/gun/scope/gear", "does not pay van/mount/arm/gun/scope/gear; leaves van/mount/arm/gun/scope/gear, ./gun; leaves the bonus of van/mount/arm/gun/scope/gear; not a change" },
			{ "van/mount/turret", "Sold Vehicle Weapon van/mount/turret; leaves the bonus of ./scope/gear, ./under/scope/gear; leaves ./scope/gear/gun, ./under/scope/gear/gun" },
			{ "van/mount/turret/scope", "Sold Vehicle Weapon Accessory van/mount/turret/scope; Sold Vehicle Weapon Mod van/mount; Sold Vehicle Weapon van/mount; pays van/mount/turret/stock, van/mount/turret/under, van/mount/turret/under/scope, van/mount/turret/under/scope/gear, van/mount/turret/under/stock; leaves the bonus of ./gear; leaves ./gear/gun; takes van/mount/turret/stock, van/mount/turret/under, van/mount/turret/under/scope, van/mount/turret/under/scope/gear, van/mount/turret/under/stock" },
			{ "van/mount/turret/scope/gear", "does not pay van/mount/turret/scope/gear; leaves van/mount/turret/scope/gear, ./gun; leaves the bonus of van/mount/turret/scope/gear; not a change" },
			{ "van/mount/turret/stock", "Sold Vehicle Weapon Mod van/mount; Sold Vehicle Weapon van/mount; pays van/mount/turret/under, van/mount/turret/under/scope, van/mount/turret/under/scope/gear, van/mount/turret/under/stock; takes van/mount/turret/under, van/mount/turret/under/scope, van/mount/turret/under/scope/gear, van/mount/turret/under/stock" },
			{ "van/mount/turret/under", "Sold Vehicle Weapon van/mount; leaves the bonus of ./scope/gear; leaves ./scope/gear/gun" },
			{ "van/mount/turret/under/scope", "Sold Vehicle Weapon Accessory van/mount/turret/under/scope; Sold Vehicle Weapon Mod van/mount; pays van/mount/turret/under/stock; leaves the bonus of ./gear; leaves ./gear/gun; takes van/mount/turret/under/stock" },
			{ "van/mount/turret/under/scope/gear", "does not pay van/mount/turret/under/scope/gear; leaves van/mount/turret/under/scope/gear, ./gun; leaves the bonus of van/mount/turret/under/scope/gear; not a change" },
			{ "van/mount/turret/under/stock", "Sold Vehicle Weapon Mod van/mount" },
			{ "van/stored", "does not pay van/stored, ./box; leaves van/stored, ./gun, ./box, ./box/gun; leaves the bonus of van/stored, ./box; not a change" },
		};

		[Theory]
		[InlineData("Cyberware")]
		[InlineData("Armor")]
		[InlineData("Weapon")]
		[InlineData("Gear")]
		[InlineData("Vehicle")]
		public void AnItemIsSoldWithWhatIsInsideIt(string kind)
		{
			string[] items = EquipmentOutfit.Deletable.Where(item => KindOf(item) == kind).ToArray();
			EquipmentOutfit[] outfits = null;
			Dictionary<string, string> sales = new Dictionary<string, string>();
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				ShowTrees(form);
				for (int i = 0; i < items.Length; i++)
					sales.Add(items[i], Outcome(form, character, outfits[i], items[i]));
			}, SellAt(25), character => outfits = items.Select(item => new EquipmentOutfit(character, kind)).ToArray());
			PinnedLines.AssertEqual("Sales differ from the pin",
				PinnedSales.Where(sale => KindOf(sale.Key) == kind).ToDictionary(sale => sale.Key, sale => sale.Value), sales);
		}

		[Fact]
		public void ACancelledSaleChangesNothing()
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				ShowTrees(form);
				string before = Saved(character);

				foreach (string item in EquipmentOutfit.Deletable)
					Sell(form, outfit, item);

				Assert.Equal(before, Saved(character));
			}, dialog => false, character => outfit = new EquipmentOutfit(character));
		}

		[Fact]
		public void AnItemThatBelongsToAnotherIsNotSold()
		{
			EquipmentOutfit outfit = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				ShowTrees(form);
				string before = Saved(character);

				foreach (string item in BroughtByAnother.Concat(new[] { "skill", "ware/builtin", "van/builtin" }))
					Sell(form, outfit, item);

				Assert.Equal(before, Saved(character));
			}, SellAt(25), character =>
			{
				outfit = new EquipmentOutfit(character);
				outfit.AddRefused();
			}, new[] { FormHost.IDOK });
			Assert.Equal(new[] { "Cyberweapon", "Gear Weapon", "Gear Weapon", "Quality Weapon", "Cyberware", "Modification" }
				.Select(what => "Cannot Remove " + what), result.DialogTitles);
		}

		[Theory]
		[InlineData(5, 50, 2)]
		[InlineData(7, 50, 4)]
		[InlineData(999, 33, 330)]
		[InlineData(100, 0, 0)]
		[InlineData(100, 150, 150)]
		public void ASalePaysWholeNuyen(int cost, int percent, int paid)
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				int nuyen = character.Nuyen;

				Sell(form, outfit, "ware/part/chip");

				Assert.Equal(paid, character.Nuyen - nuyen);
				Assert.Equal(paid, character.ExpenseEntries.Last().Amount);
			}, SellAt(percent), character =>
			{
				outfit = new EquipmentOutfit(character, "Cyberware");
				character.Cyberware.Last().Children[0].Gear[0].Cost = cost.ToString();
			});
		}

		[Fact]
		public void BiowareIsBookedAsBioware()
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				Sell(form, outfit, "ware/part");

				Assert.Equal("Sold Bioware ware/part", character.ExpenseEntries.Last().Reason);
			}, SellAt(25), character =>
			{
				outfit = new EquipmentOutfit(character, "Cyberware");
				character.Cyberware.Last().Children[0].SourceType = Improvement.ImprovementSource.Bioware;
			});
		}

		// The better sensor is part of what the mod was worth.
		[Fact]
		public void AModThatImprovedTheSensorTakesThatAlong()
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				Vehicle van = character.Vehicles.Last();
				int nuyen = character.Nuyen;
				int worth = van.TotalCost;

				Sell(form, outfit, "van/mount");

				Assert.Equal("Large Drone Sensor", van.Gear[0].Name);
				Assert.Equal(worth - van.TotalCost, character.Nuyen - nuyen);
			}, SellAt(100), character =>
			{
				outfit = new EquipmentOutfit(character, "Vehicle");
				Vehicle van = character.Vehicles.Last();
				van.Gear[0].Name = "Vehicle Sensor";
				XmlDocument bonus = new XmlDocument();
				bonus.LoadXml("<bonus><improvesensor /></bonus>");
				van.Mods[0].Bonus = bonus.DocumentElement;
			});
		}

		private static Func<Form, bool> SellAt(int percent)
		{
			return dialog => FormHost.Confirm<frmSellItem>(dialog,
				() => FormHost.ControlField<NumericUpDown>(dialog, "nudPercent").Value = percent);
		}

		private static void Sell(Form form, EquipmentOutfit outfit, string item)
		{
			KarmaUndoTests.Pick(form, TreeOf(item), outfit.Ids[item]);
			FormHost.Click(form, Handlers[ShownAs(item)]);
		}

		private static string Outcome(Form form, Character character, EquipmentOutfit outfit, string sold)
		{
			int nuyen = character.Nuyen;
			int entries = character.ExpenseEntries.Count;
			FormHost.SetClean(form);

			Sell(form, outfit, sold);

			ExpenseLogEntry[] booked = character.ExpenseEntries.Skip(entries).ToArray();
			int paid = character.Nuyen - nuyen;
			Assert.Equal(paid, booked.Sum(entry => entry.Amount));
			IEnumerable<string> faults = outfit.Prices.Where(price => price.Value > 0 && IsIn(sold, price.Key) != ((paid * 4 & price.Value) != 0))
				.Select(price => (IsIn(sold, price.Key) ? "does not pay " : "pays ") + price.Key)
				.Concat(outfit.FaultsWithout(sold, form));
			// Grouped by what is wrong: the last word is the item.
			return string.Join("; ", booked.Select(entry => entry.Reason).Concat(
				faults.GroupBy(fault => fault.Substring(0, fault.LastIndexOf(' ')), fault => fault.Substring(fault.LastIndexOf(' ') + 1))
					.Select(items => items.Key + " " + string.Join(", ", items.Select(item => item.Replace(sold + "/", "./"))))));
		}
	}
}
