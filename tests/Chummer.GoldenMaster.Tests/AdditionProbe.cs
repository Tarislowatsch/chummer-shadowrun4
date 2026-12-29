using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// What a click that adds equipment changes, or what a refused one leaves.
	internal static class AdditionProbe
	{
		// A dialog that comes back would add the item, not ask forever.
		internal static readonly string[] CancelThenAccept = { "cmdCancel_Click", "cmdOK_Click" };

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
				.Concat(character.Improvements.Select(improvement => "bonus " + improvement.ImproveSource + " " + improvement.ImproveType + " " + improvement.ImprovedName
						+ (improvement.Augmented == 0 ? "" : " " + improvement.Augmented)))
				.Concat(new[] { "Nuyen " + character.Nuyen, "entries " + character.ExpenseEntries.Count })
				.GroupBy(line => line.Trim())
				.SelectMany(group => group.Select((line, i) => i == 0 ? group.Key : group.Key + " (" + (i + 1) + ")"))
				.ToArray();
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
