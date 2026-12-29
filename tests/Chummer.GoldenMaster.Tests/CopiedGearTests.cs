using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Splitting a stack and moving a part of it to a vehicle and back each make a copy.
	[Collection(AppHost.Collection)]
	public class CopiedGearTests
	{
		// The copies lose the values of commlinks and operating systems: a known fault, not a rule.
		private static readonly Dictionary<string, string> Copies = new Dictionary<string, string>
		{
			{ "Hermes Ikon", "2 Hermes Ikon (Response 1, Signal 1), 1 Renraku Ichi (Firewall 1, System 1), "
				+ "1 Response 5 (Response 1, Signal 1), 1 Biometric Reader" },
			{ "Renraku Ichi", "2 Renraku Ichi (Firewall 1, System 1), 1 Firewall 4 (Firewall 1, System 1), "
				+ "1 Response 5 (Response 1, Signal 1), 1 Biometric Reader" },
			{ "Medkit", "2 Medkit, 1 Hermes Ikon (Response 1, Signal 1), 1 Renraku Ichi (Firewall 1, System 1), 1 Biometric Reader" },
		};

		[Fact]
		public void ACopyOfAStackKeepsItsTypeAndParts()
		{
			Dictionary<string, string> pinned = new Dictionary<string, string>();
			Dictionary<string, string> copies = new Dictionary<string, string>();
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				Vehicle vehicle = character.Vehicles.Single();
				foreach (string name in Copies.Keys)
				{
					Gear stack = character.Gear.Single(gear => gear.Name == name);
					Func<string, string, Gear, string, List<Gear>, Gear> copy = (way, from, source, to, target) =>
					{
						KarmaUndoTests.Pick(form, from, source.InternalId);
						FormHost.Click(form, way);
						Gear copied = target.Last();
						Assert.NotSame(source, copied);
						Assert.Equal(All(copied).Select(gear => gear.InternalId), Tags(KarmaUndoTests.Node(form, to, copied.InternalId)));
						pinned.Add(name + " | " + way, Copies[name]);
						copies.Add(name + " | " + way, Describe(copied));
						return copied;
					};
					copy("cmdGearSplitQty_Click", "treGear", stack, "treGear", character.Gear);
					Gear stowed = copy("cmdGearMoveToVehicle_Click", "treGear", stack, "treVehicles", vehicle.Gear);
					// Otherwise it joins the stack it came from.
					stowed.Notes = "stowed";
					copy("cmdVehicleMoveToInventory_Click", "treVehicles", stowed, "treGear", character.Gear);

					Assert.Equal(1, stack.Quantity);
					Assert.DoesNotContain(stowed, vehicle.Gear);
				}
			}, dialog => EquipmentForm.EnterNumber(dialog, 2) || FormHost.Confirm<frmSelectItem>(dialog, () => { }), Prepare);

			PinnedLines.AssertEqual("copies", pinned, copies);
		}

		private static void Prepare(Character character)
		{
			character.Gear.Clear();
			character.Vehicles.Clear();
			character.Vehicles.Add(CreateBaseline.NewVehicle(
				KarmaUndoTests.Data("vehicles.xml", "/chummer/vehicles/vehicle", "Dodge Scoot (Scooter)"), character, new TreeNode()));
			AddStack(character, "Hermes Ikon", "Renraku Ichi", "Response 5", "Biometric Reader");
			AddStack(character, "Renraku Ichi", "Firewall 4", "Response 5", "Biometric Reader");
			AddStack(character, "Medkit", "Hermes Ikon", "Renraku Ichi", "Biometric Reader");
		}

		private static void AddStack(Character character, string name, params string[] parts)
		{
			Func<string, Gear> create = wanted => CreateBaseline.NewGear(
				KarmaUndoTests.Data("gear.xml", "/chummer/gears/gear", wanted), character, new TreeNode(), new List<Weapon>());
			Gear stack = create(name);
			stack.Quantity = 5;
			foreach (Gear part in parts.Select(create))
			{
				part.Parent = stack;
				stack.Children.Add(part);
			}
			character.Gear.Add(stack);
		}

		private static IEnumerable<Gear> All(Gear gear)
		{
			return NuyenUndoTests.WithPlugins(new[] { gear });
		}

		private static IEnumerable<string> Tags(TreeNode node)
		{
			return new[] { node }.Concat(FormHost.Nodes(node.Nodes)).Select(entry => entry.Tag.ToString());
		}

		private static string Describe(Gear gear)
		{
			return string.Join(", ", All(gear).Select(part => part.Quantity + " " + part.Name + Stats(part)));
		}

		private static string Stats(Gear gear)
		{
			Commlink commlink = gear as Commlink;
			OperatingSystem system = gear as OperatingSystem;
			return commlink != null ? " (Response " + commlink.Response + ", Signal " + commlink.Signal + ")"
				: system != null ? " (Firewall " + system.Firewall + ", System " + system.System + ")" : "";
		}
	}
}
