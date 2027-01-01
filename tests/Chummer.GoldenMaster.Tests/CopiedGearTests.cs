using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Splitting a stack and moving a part of it to a vehicle and back each make a copy.
	[Collection(AppHost.Collection)]
	public class CopiedGearTests
	{
		private static readonly Dictionary<string, string> Copies = new Dictionary<string, string>
		{
			{ "Hermes Ikon", "2 Hermes Ikon (Response 4, Signal 3), 1 Renraku Ichi (Firewall 2, System 2), "
				+ "1 Response 5 (Response 5, Signal 0), 1 Biometric Reader" },
			{ "Renraku Ichi", "2 Renraku Ichi (Firewall 2, System 2), 1 Firewall 4 (Firewall 4, System 0), "
				+ "1 Response 5 (Response 5, Signal 0), 1 Biometric Reader" },
			{ "Medkit", "2 Medkit, 1 Hermes Ikon (Response 4, Signal 3), 1 Renraku Ichi (Firewall 2, System 2), 1 Biometric Reader" },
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
						AssertShown(copied, KarmaUndoTests.Node(form, to, copied.InternalId));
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

		// The rounds left in the weapon do not go back into the clip: they become gear of their own.
		[Fact]
		public void ReloadingFromAClipLeavesTheOldRoundsAsGear()
		{
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				Weapon weapon = character.Weapons.Single();
				Gear rounds = character.Gear.Single().Children.Single();
				KarmaUndoTests.Pick(form, "treWeapons", weapon.InternalId);
				FormHost.Click(form, "cmdReloadWeapon_Click");

				Assert.Equal(2, character.Gear.Count);
				Gear left = character.Gear.Last();
				Assert.Equal("4 Ammo: Regular Ammo (Heavy Pistols)", left.DisplayName);
				Assert.Null(left.Parent);
				AssertShown(left, KarmaUndoTests.Node(form, "treGear", left.InternalId));
				Assert.Equal(rounds.InternalId, weapon.AmmoLoaded);
			}, dialog => FormHost.Confirm<frmReload>(dialog, () => { }), character =>
			{
				Gear clip = new Gear(character) { Name = "Spare Clip", Category = "Ammunition" };
				Gear rounds = ProbeObjects.NewGear(character, CreateBaseline.Record("gear", "Ammo: Regular Ammo"), "Heavy Pistols");
				rounds.Quantity = 30;
				rounds.Notes = "note";
				rounds.Parent = clip;
				clip.Children.Add(rounds);
				character.Gear.Clear();
				character.Gear.Add(clip);
				Weapon weapon = ProbeObjects.NewWeapon(character, CreateBaseline.Record("weapons", "Ares Predator IV"));
				weapon.AmmoLoaded = rounds.InternalId;
				weapon.AmmoRemaining = 4;
				character.Weapons.Clear();
				character.Weapons.Add(weapon);
			});
		}

		// - every field gets a value of its own, so a new one that Copy forgets shows here
		// - the copy is a second item: it has its own identity and is not the active commlink
		[Theory]
		[InlineData(typeof(Gear), "_guiID, _objParent")]
		[InlineData(typeof(Commlink), "_blnActiveCommlink, _blnIsLivingPersona, _guiID, _objParent")]
		[InlineData(typeof(OperatingSystem), "_guiID, _objParent")]
		public void ACopyTakesEveryField(Type type, string left)
		{
			Character character = new Character();
			Gear original = (Gear)Activator.CreateInstance(type, character);
			int number = 100;
			foreach (FieldInfo field in Fields(type))
				field.SetValue(original, Distinct(field, original, ++number, character));
			Gear child = new Gear(character) { Name = "child", Parent = original };
			original.Children.Add(child);

			Gear copy = original.Copy();

			Assert.IsType(type, copy);
			Gear copied = Assert.Single(copy.Children);
			Assert.NotSame(child, copied);
			Assert.Equal("child", copied.Name);
			Assert.Same(copy, copied.Parent);
			Assert.Equal(left, string.Join(", ", Fields(type).Where(field => field.FieldType != typeof(List<Gear>)
				&& !Equals(field.GetValue(original), field.GetValue(copy))).Select(field => field.Name).Distinct()
				.OrderBy(name => name, StringComparer.Ordinal)));
		}

		private static IEnumerable<FieldInfo> Fields(Type type)
		{
			return type == typeof(object) ? new FieldInfo[0] : type.GetFields(BindingFlags.Instance | BindingFlags.Public
				| BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Concat(Fields(type.BaseType));
		}

		private static object Distinct(FieldInfo field, Gear original, int number, Character character)
		{
			if (field.FieldType == typeof(string))
				return "text " + number;
			if (field.FieldType == typeof(int))
				return number;
			if (field.FieldType == typeof(bool))
				return !(bool)field.GetValue(original);
			if (field.FieldType == typeof(Guid))
				return Guid.NewGuid();
			if (field.FieldType == typeof(XmlNode))
				return new XmlDocument().CreateElement("n" + number);
			if (field.FieldType == typeof(Gear))
				return new Gear(character);
			Assert.Contains(field.FieldType, new[] { typeof(Character), typeof(List<Gear>) });
			return field.GetValue(original);
		}

		private static void Prepare(Character character)
		{
			character.Gear.Clear();
			character.Vehicles.Clear();
			character.Vehicles.Add(CreateBaseline.NewVehicle(
				KarmaUndoTests.Data("vehicles.xml", "/chummer/vehicles/vehicle", "Dodge Scoot (Scooter)"), character));
			AddStack(character, "Hermes Ikon", "Renraku Ichi", "Response 5", "Biometric Reader");
			AddStack(character, "Renraku Ichi", "Firewall 4", "Response 5", "Biometric Reader");
			AddStack(character, "Medkit", "Hermes Ikon", "Renraku Ichi", "Biometric Reader");
		}

		private static void AddStack(Character character, string name, params string[] parts)
		{
			Func<string, Gear> create = wanted => CreateBaseline.NewGear(
				KarmaUndoTests.Data("gear.xml", "/chummer/gears/gear", wanted), character, new List<Weapon>());
			Gear stack = create(name);
			stack.Quantity = 5;
			stack.Notes = "note";
			foreach (Gear part in parts.Select(create))
			{
				part.Parent = stack;
				stack.Children.Add(part);
			}
			character.Gear.Add(stack);
		}

		private static IEnumerable<Gear> All(Gear gear)
		{
			return CommonFunctions.WithPlugins(new[] { gear });
		}

		private static void AssertShown(Gear copied, TreeNode node)
		{
			TreeNode[] nodes = new[] { node }.Concat(FormHost.Nodes(node.Nodes)).ToArray();
			Assert.Equal(All(copied).Select(gear => gear.InternalId + " " + gear.DisplayName),
				nodes.Select(entry => entry.Tag + " " + entry.Text));
			Assert.Equal("SaddleBrown " + copied.Notes, node.ForeColor.Name + " " + node.ToolTipText);
			Assert.All(nodes, entry => Assert.Same(node.ContextMenuStrip, entry.ContextMenuStrip));
			Assert.NotNull(node.ContextMenuStrip);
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
