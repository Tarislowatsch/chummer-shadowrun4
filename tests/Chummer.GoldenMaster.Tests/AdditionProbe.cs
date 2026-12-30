using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// What a click that adds equipment changes, or what a refused one leaves.
	internal static class AdditionProbe
	{
		// A dialog that comes back would add the item, not ask forever.
		internal static readonly string[] CancelThenAccept = { "cmdCancel_Click", "cmdOK_Click" };

		internal static readonly string[] AddTwo = { "cmdOKAdd_Click", "cmdOK_Click" };

		// The dialogs of the purchases before the one that is looked at.
		private static Func<Form, bool> setUp;

		internal class Addition
		{
			internal string Handler;
			internal string Tree;
			internal string Category;
			internal string Item;
			internal int Nuyen = 1000000;
			// What the item goes into, bought before for free.
			internal Action<Form, Character> Holder;
			// One per dialog: a further one is left open and reported.
			internal string[] Buttons = { "cmdOK_Click" };
		}

		// - pick answers the dialog of the item with the given button
		// - what the click changes, the selected node, and what the user was told
		internal static string Add(string fixture, Addition addition, Func<Form, string, bool> pick, Func<Form, bool> other,
			Action<Character> prepare)
		{
			string added = null;
			int asked = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				TreeView tree = FormHost.ControlField<TreeView>(form, addition.Tree);
				// Selecting an item refreshes the form only on an open tab.
				KarmaTooltipTests.OpenTab(tree);
				addition.Holder?.Invoke(form, character);
				setUp = null;
				character.Nuyen = addition.Nuyen;
				try
				{
					added = Click(form, character, addition.Handler) + "; on " + tree.SelectedNode?.Text;
				}
				catch (TargetInvocationException e)
				{
					added = e.InnerException.GetType().Name;
				}
			}, dialog => setUp != null ? setUp(dialog) || EquipmentForm.AcceptSide(dialog)
				: asked < addition.Buttons.Length && pick(dialog, addition.Buttons[asked]) && ++asked > 0
				|| other(dialog), prepare);
			return added + Told(result);
		}

		internal static EquipmentAdder AdderFor(Character character)
		{
			return new EquipmentAdder(character, new EquipmentRemover(character, new ImprovementManager(character)));
		}

		internal static void Buy(Form form, string handler, Func<Form, bool> pick)
		{
			setUp = pick;
			FormHost.Click(form, handler);
		}

		// Answers the dialogs of Buy, for a test that opens the form itself.
		internal static bool AnswerPurchase(Form dialog)
		{
			return setUp(dialog);
		}

		// The first group of the list, no item.
		internal static Action<Form, Character> Group(string tree)
		{
			return (form, character) =>
			{
				TreeView list = FormHost.ControlField<TreeView>(form, tree);
				list.SelectedNode = list.Nodes[0];
			};
		}

		internal static void Drone(Form form, Character character)
		{
			Buy(form, "cmdAddVehicle_Click", EquipmentForm.PickDrone);
			KarmaUndoTests.Pick(form, "treVehicles", character.Vehicles.Last().InternalId);
		}

		internal static void SelectMod(Form form, Character character, string name)
		{
			Drone(form, character);
			KarmaUndoTests.Pick(form, "treVehicles", character.Vehicles.Last().Mods.First(mod => mod.Name.StartsWith(name)).InternalId);
		}

		// The key of a pinned case, or the prefix of all cases of a fixture.
		internal static string Case(string fixture, string name = "")
		{
			return (fixture == DeleteButtonTests.MagicianInCreation ? "creation" : "career") + " | " + name;
		}

		internal static string Click(Form form, Character character, string handler)
		{
			string[] before = Contents(character);
			FormHost.SetClean(form);

			FormHost.Click(form, handler);

			string[] after = Contents(character);
			return string.Join(", ", after.Except(before)
					.Concat(before.Except(after).Where(line => line.StartsWith("bonus ")).Select(line => "lost " + line)))
				+ (FormHost.IsDirty(form) ? "; dirty" : "; clean");
		}

		// The dialogs the test did not answer itself.
		internal static string Told(FormHost.Result result)
		{
			string told = string.Join(", ", result.DialogTexts.Where(text => !text.EndsWith("-> answered")));
			return told == "" ? "" : "; " + told;
		}

		// Numbered: a second item or bonus of the same name must show as well.
		private static string[] Contents(Character character)
		{
			return character.Armor.Select(armor => armor.Name)
				.Concat(character.Armor.SelectMany(armor => armor.ArmorMods).Select(mod => "mod " + mod.Name))
				.Concat(character.Armor.SelectMany(armor => armor.Gear).Select(gear => "gear " + gear.Name))
				.Concat(Implants(character.Cyberware, ""))
				.Concat(character.Vehicles.SelectMany(vehicle => vehicle.Mods)
					.SelectMany(mod => Implants(mod.Cyberware, " in " + mod.Name)))
				.Concat(character.Weapons.Select(weapon => "weapon " + weapon.Name))
				.Concat(character.Vehicles.SelectMany(vehicle => vehicle.Weapons)
					.Select(weapon => "vehicle weapon " + weapon.Name + (weapon.VehicleMounted ? " mounted" : "")))
				.Concat(character.Vehicles.SelectMany(vehicle => vehicle.Mods).SelectMany(mod => mod.Weapons.Select(weapon =>
					weapon.Name + " in " + mod.Name + (weapon.VehicleMounted ? " mounted" : ""))))
				.Concat(character.Weapons.Concat(character.Vehicles.SelectMany(vehicle =>
					vehicle.Weapons.Concat(vehicle.Mods.SelectMany(mod => mod.Weapons)))).SelectMany(BoughtParts))
				.Concat(character.Improvements.Select(improvement => "bonus " + improvement.ImproveSource + " " + improvement.ImproveType + " " + improvement.ImprovedName
						+ (improvement.Augmented == 0 ? "" : " " + improvement.Augmented)))
				.Concat(new[] { "Nuyen " + character.Nuyen, "entries " + character.ExpenseEntries.Count })
				.GroupBy(line => line.Trim())
				.SelectMany(group => group.Select((line, i) => i == 0 ? group.Key : group.Key + " (" + (i + 1) + ")"))
				.ToArray();
		}

		private static IEnumerable<string> BoughtParts(Weapon weapon)
		{
			Func<Weapon, string> on = parent => " on " + (parent == weapon ? weapon.Name : "nothing");
			return weapon.WeaponAccessories.Where(part => !part.IncludedInWeapon)
					.Select(part => "accessory " + part.Name + " at " + part.Mount + on(part.Parent))
				.Concat(weapon.WeaponMods.Where(part => !part.IncludedInWeapon)
					.Select(part => "mod " + part.Name + " " + part.Rating + on(part.Parent)))
				.Concat(weapon.UnderbarrelWeapons.Where(part => !part.IncludedInWeapon)
					.Select(part => "underbarrel " + part.Name + (part.IsUnderbarrelWeapon ? "" : " as a weapon")
						+ (part.VehicleMounted ? " mounted" : "") + on(weapon)))
				.Concat(weapon.UnderbarrelWeapons.SelectMany(BoughtParts));
		}

		private static IEnumerable<string> Implants(IEnumerable<Cyberware> implants, string place)
		{
			return implants.SelectMany(implant =>
			{
				bool linked = implant.Children.All(part => part.Parent == implant);
				string line = implant.Name + place + " (" + implant.Category + ", " + implant.Grade.Name + ", ESS " + implant.CalculatedESS
					+ ", cost " + implant.TotalCost + ")";
				return Implants(implant.Children, " in " + (linked ? implant.Name : "nothing")).Prepend(line);
			});
		}
	}
}
