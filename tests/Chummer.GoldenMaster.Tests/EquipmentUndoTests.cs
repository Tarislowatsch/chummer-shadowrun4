using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.EquipmentOutfit;

namespace Chummer.GoldenMaster.Tests
{
	// - undoing the purchase of any item, however deep it is
	// - NuyenUndoTests covers stacks, locations and items that are gone
	[Collection(AppHost.Collection)]
	public class EquipmentUndoTests
	{
		// An undo without a fault is only its type: everything inside is gone, "./" is the undone item.
		private static readonly Dictionary<string, string> PinnedUndos = new Dictionary<string, string>
		{
			{ "ware", "AddCyberware; leaves the bonus of ./part/gun/scope/gear; leaves ./part/gun/scope/gear/gun" },
			{ "ware/chip", "AddCyberwareGear" },
			{ "ware/chip/sub", "AddCyberwareGear" },
			{ "ware/part", "AddCyberware; leaves the bonus of ./gun/scope/gear; leaves ./gun/scope/gear/gun" },
			{ "ware/part/chip", "AddCyberwareGear" },
			{ "ware/part/gun/scope", "AddWeaponAccessory; leaves the bonus of ./gear; leaves ./gear/gun" },
			{ "ware/part/gun/scope/gear", "AddWeaponGear" },
			{ "armor", "AddArmor" },
			{ "armor/gear", "AddArmorGear" },
			{ "armor/gear/sub", "AddArmorGear" },
			{ "armor/mod", "AddArmorMod" },
			{ "rifle", "AddWeapon"
				+ "; leaves the bonus of ./scope/gear, ./under/scope/gear, ./scope/gear/sub"
				+ "; leaves ./scope/gear/gun, ./under/scope/gear/gun, ./scope/gear/sub/gun" },
			{ "rifle/scope", "AddWeaponAccessory"
				+ "; leaves the bonus of ./gear, ./gear/sub"
				+ "; leaves ./gear/gun, ./gear/sub/gun" },
			{ "rifle/scope/gear", "AddWeaponGear" },
			{ "rifle/scope/gear/sub", "AddWeaponGear" },
			{ "rifle/stock", "AddWeaponMod" },
			{ "rifle/under", "AddWeapon"
				+ "; leaves rifle/under, ./scope, ./scope/gear, ./scope/gear/gun, ./stock"
				+ "; leaves the bonus of ./scope/gear" },
			{ "rifle/under/scope", "AddWeaponAccessory"
				+ "; leaves rifle/under/scope, ./gear, ./gear/gun"
				+ "; leaves the bonus of ./gear" },
			{ "rifle/under/scope/gear", "AddWeaponGear" },
			{ "rifle/under/stock", "AddWeaponMod; leaves rifle/under/stock" },
			{ "pack", "AddGear" },
			{ "pack/box", "AddGear" },
			{ "pack/box/bag", "AddGear" },
			{ "van", "AddVehicle"
				+ "; leaves the bonus of ./gear, ./gear/box, ./gear/box/bag, ./stored, ./stored/box, ./stored/box/bag, "
				+ "./mount/turret/scope/gear, ./mount/turret/under/scope/gear, ./mount/turret/scope/gear/sub, ./mount/arm/gun/scope/gear" },
			{ "van/gear", "AddVehicleGear"
				+ "; leaves the bonus of van/gear, ./box, ./box/bag"
				+ "; leaves ./gun, ./box/gun, ./box/bag/gun" },
			{ "van/gear/box", "AddVehicleGear; leaves the bonus of van/gear/box, ./bag; leaves ./gun, ./bag/gun" },
			{ "van/gear/box/bag", "AddVehicleGear; leaves the bonus of van/gear/box/bag; leaves ./gun" },
			{ "van/mount", "AddVehicleMod"
				+ "; leaves the bonus of ./turret/scope/gear, ./turret/under/scope/gear, ./turret/scope/gear/sub, ./arm/gun/scope/gear"
				+ "; leaves ./turret/scope/gear/gun, ./turret/under/scope/gear/gun, ./turret/scope/gear/sub/gun, "
				+ "./arm/gun, ./arm/gun/scope, ./arm/gun/scope/gear, ./arm/gun/scope/gear/gun" },
			{ "van/mount/arm", "AddVehicleModCyberware"
				+ "; leaves ./gun, ./gun/scope, ./gun/scope/gear, ./gun/scope/gear/gun"
				+ "; leaves the bonus of ./gun/scope/gear" },
			{ "van/mount/arm/gun/scope", "AddVehicleWeaponAccessory"
				+ "; leaves van/mount/arm/gun/scope, ./gear, ./gear/gun"
				+ "; leaves the bonus of ./gear" },
			{ "van/mount/arm/gun/scope/gear", "AddWeaponGear; leaves ./gun" },
			{ "van/mount/turret", "AddVehicleWeapon"
				+ "; leaves the bonus of ./scope/gear, ./under/scope/gear, ./scope/gear/sub"
				+ "; leaves ./scope/gear/gun, ./under/scope/gear/gun, ./scope/gear/sub/gun" },
			{ "van/mount/turret/scope", "AddVehicleWeaponAccessory"
				+ "; leaves the bonus of ./gear, ./gear/sub"
				+ "; leaves ./gear/gun, ./gear/sub/gun" },
			{ "van/mount/turret/scope/gear", "AddWeaponGear; leaves ./gun, ./sub/gun" },
			{ "van/mount/turret/scope/gear/sub", "AddWeaponGear; leaves ./gun" },
			{ "van/mount/turret/stock", "AddVehicleWeaponMod" },
			{ "van/mount/turret/under", "AddVehicleWeapon"
				+ "; leaves the bonus of ./scope/gear"
				+ "; leaves ./scope/gear/gun" },
			{ "van/mount/turret/under/scope", "AddVehicleWeaponAccessory"
				+ "; leaves the bonus of ./gear"
				+ "; leaves ./gear/gun" },
			{ "van/mount/turret/under/scope/gear", "AddWeaponGear; leaves ./gun" },
			{ "van/mount/turret/under/stock", "AddVehicleWeaponMod" },
			{ "van/stored", "AddVehicleGear"
				+ "; leaves the bonus of van/stored, ./box, ./box/bag"
				+ "; leaves ./gun, ./box/gun, ./box/bag/gun" },
			{ "van/stored/box", "AddVehicleGear; leaves the bonus of van/stored/box, ./bag; leaves ./gun, ./bag/gun" },
			{ "van/stored/box/bag", "AddVehicleGear; leaves the bonus of van/stored/box/bag; leaves ./gun" },
		};

		[Theory]
		[InlineData("Cyberware")]
		[InlineData("Armor")]
		[InlineData("Weapon")]
		[InlineData("Gear")]
		[InlineData("Vehicle")]
		public void AnUndoneItemTakesAlongWhatIsInsideIt(string kind)
		{
			Dictionary<string, ExpenseLogEntry> entries = new Dictionary<string, ExpenseLogEntry>();
			Dictionary<string, string> undos = OutcomePerCase(KarmaRaiseTests.Magician, DeletableIn(kind), (character, item) =>
			{
				EquipmentOutfit outfit = new EquipmentOutfit(character, kind);
				entries.Add(item, NuyenUndoTests.Book(character, TypeOf(item).ToString(), outfit.Ids[item], -outfit.Prices[item]));
				return outfit;
			}, (form, character, outfit, item) => Outcome(form, character, outfit, item, entries[item]), dialog => false,
				new[] { FormHost.IDYES });
			PinnedLines.AssertEqual("Undos differ from the pin",
				PinnedUndos.Where(undo => KindOf(undo.Key) == kind).ToDictionary(undo => undo.Key, undo => undo.Value), undos);
		}

		// The type the form books when the item is bought where it is.
		private static NuyenExpenseType TypeOf(string item)
		{
			bool vehicle = KindOf(item) == "Vehicle";
			switch (item.Split('/').Last())
			{
				case "ware":
				case "part":
					return NuyenExpenseType.AddCyberware;
				case "armor":
					return NuyenExpenseType.AddArmor;
				case "mod":
					return NuyenExpenseType.AddArmorMod;
				case "rifle":
					return NuyenExpenseType.AddWeapon;
				case "turret":
					return NuyenExpenseType.AddVehicleWeapon;
				case "under":
					return vehicle ? NuyenExpenseType.AddVehicleWeapon : NuyenExpenseType.AddWeapon;
				case "stock":
					return vehicle ? NuyenExpenseType.AddVehicleWeaponMod : NuyenExpenseType.AddWeaponMod;
				case "scope":
					return vehicle ? NuyenExpenseType.AddVehicleWeaponAccessory : NuyenExpenseType.AddWeaponAccessory;
				case "van":
					return NuyenExpenseType.AddVehicle;
				case "mount":
					return NuyenExpenseType.AddVehicleMod;
				case "arm":
					return NuyenExpenseType.AddVehicleModCyberware;
			}
			if (item.Contains("/scope/"))
				return NuyenExpenseType.AddWeaponGear;
			switch (KindOf(item))
			{
				case "Cyberware": return NuyenExpenseType.AddCyberwareGear;
				case "Armor": return NuyenExpenseType.AddArmorGear;
				case "Vehicle": return NuyenExpenseType.AddVehicleGear;
				default: return NuyenExpenseType.AddGear;
			}
		}

		private static string Outcome(Form form, Character character, EquipmentOutfit outfit, string undone, ExpenseLogEntry entry)
		{
			int nuyen = character.Nuyen;
			FormHost.SetClean(form);
			string type = entry.Undo.NuyenType.ToString();
			try
			{
				KarmaUndoTests.UndoExpense(form, entry);
			}
			catch (TargetInvocationException exception)
			{
				type += " throws " + exception.InnerException.GetType().Name;
			}

			List<string> faults = outfit.FaultsWithout(undone, form).ToList();
			if (character.Nuyen - nuyen != outfit.Prices[undone])
				faults.Add("pays back " + (character.Nuyen - nuyen));
			if (character.ExpenseEntries.Contains(entry))
				faults.Add("keeps the entry");
			// Grouped by what is wrong: the last word is the item.
			return string.Join("; ", new[] { type }.Concat(
				faults.GroupBy(fault => fault.Substring(0, fault.LastIndexOf(' ')), fault => fault.Substring(fault.LastIndexOf(' ') + 1))
					.Select(items => items.Key + " " + string.Join(", ", items.Select(item => item.Replace(undone + "/", "./"))))));
		}
	}
}
