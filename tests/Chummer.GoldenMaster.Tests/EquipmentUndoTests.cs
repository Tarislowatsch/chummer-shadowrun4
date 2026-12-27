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
			{ "ware", "AddCyberware" },
			{ "ware/chip", "AddCyberwareGear" },
			{ "ware/chip/sub", "AddCyberwareGear" },
			{ "ware/part", "AddCyberware" },
			{ "ware/part/chip", "AddCyberwareGear" },
			{ "ware/part/gun/scope", "AddWeaponAccessory" },
			{ "ware/part/gun/scope/gear", "AddWeaponGear" },
			{ "armor", "AddArmor" },
			{ "armor/gear", "AddArmorGear" },
			{ "armor/gear/sub", "AddArmorGear" },
			{ "armor/mod", "AddArmorMod" },
			{ "rifle", "AddWeapon" },
			{ "rifle/scope", "AddWeaponAccessory" },
			{ "rifle/scope/gear", "AddWeaponGear" },
			{ "rifle/scope/gear/sub", "AddWeaponGear" },
			{ "rifle/stock", "AddWeaponMod" },
			{ "rifle/under", "AddWeapon" },
			{ "rifle/under/scope", "AddWeaponAccessory" },
			{ "rifle/under/scope/gear", "AddWeaponGear" },
			{ "rifle/under/stock", "AddWeaponMod" },
			{ "pack", "AddGear" },
			{ "pack/box", "AddGear" },
			{ "pack/box/bag", "AddGear" },
			{ "van", "AddVehicle" },
			{ "van/gear", "AddVehicleGear" },
			{ "van/gear/box", "AddVehicleGear" },
			{ "van/gear/box/bag", "AddVehicleGear" },
			{ "van/mount", "AddVehicleMod" },
			{ "van/mount/arm", "AddVehicleModCyberware" },
			{ "van/mount/arm/gun/scope", "AddVehicleWeaponAccessory" },
			{ "van/mount/arm/gun/scope/gear", "AddWeaponGear" },
			{ "van/mount/turret", "AddVehicleWeapon" },
			{ "van/mount/turret/scope", "AddVehicleWeaponAccessory" },
			{ "van/mount/turret/scope/gear", "AddWeaponGear" },
			{ "van/mount/turret/scope/gear/sub", "AddWeaponGear" },
			{ "van/mount/turret/stock", "AddVehicleWeaponMod" },
			{ "van/mount/turret/under", "AddVehicleWeapon" },
			{ "van/mount/turret/under/scope", "AddVehicleWeaponAccessory" },
			{ "van/mount/turret/under/scope/gear", "AddWeaponGear" },
			{ "van/mount/turret/under/stock", "AddVehicleWeaponMod" },
			{ "van/stored", "AddVehicleGear" },
			{ "van/stored/box", "AddVehicleGear" },
			{ "van/stored/box/bag", "AddVehicleGear" },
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
