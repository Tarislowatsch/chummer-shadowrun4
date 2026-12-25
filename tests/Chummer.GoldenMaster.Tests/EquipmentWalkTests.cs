using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No form here: the mutation job runs this class once per mutant.
	[Collection(AppHost.Collection)]
	public class EquipmentWalkTests
	{
		private static readonly Dictionary<string, string[]> Parts = new Dictionary<string, string[]>
		{
			{ "Gear", new[] { "Gear" } },
			{ "Cyberware", new[] { "Cyberware", "Gear" } },
			{ "Armor", new[] { "ArmorMod", "Gear" } },
			{ "Weapon", new[] { "WeaponMod", "Accessory", "Underbarrel" } },
			{ "Underbarrel", new[] { "WeaponMod", "Accessory" } },
			{ "Accessory", new[] { "Gear" } },
			{ "Vehicle", new[] { "VehicleMod", "Gear", "Weapon" } },
			{ "VehicleMod", new[] { "Weapon", "Cyberware" } },
		};

		// One level deeper than the walk goes.
		private static void Grow(Character character, object parent, string kind, int levels = 8)
		{
			object item = FinishProbe.Add(character, parent, kind, kind);
			if (levels > 1 && Parts.ContainsKey(kind))
			{
				foreach (string part in Parts[kind])
					Grow(character, item, part, levels - 1);
			}
		}

		[Theory]
		[InlineData("Gear", "Gear(Gear(Gear))")]
		[InlineData("Cyberware", "Cyberware(Cyberware(Gear(Gear(Gear))) Gear(Gear(Gear)))")]
		[InlineData("Armor", "Armor(ArmorMod Gear(Gear(Gear)))")]
		[InlineData("Weapon", "Weapon(WeaponMod Accessory(Gear(Gear(Gear))) Underbarrel(WeaponMod Accessory(Gear(Gear(Gear)))))")]
		[InlineData("Vehicle", "Vehicle(VehicleMod("
			+ "Weapon(WeaponMod Accessory(Gear(Gear(Gear))) Underbarrel(WeaponMod Accessory(Gear(Gear(Gear))))) "
			+ "Cyberware(Cyberware(Gear(Gear(Gear))) Gear(Gear(Gear)))) "
			+ "Gear(Gear(Gear)) "
			+ "Weapon(WeaponMod Accessory(Gear(Gear(Gear))) Underbarrel(WeaponMod Accessory(Gear(Gear(Gear))))))")]
		public void EachItemComesBeforeItsParts(string kind, string expected)
		{
			Character character = new Character();
			Grow(character, null, kind);

			string seen = "";
			int last = 0;
			foreach (EquipmentPlace place in EquipmentWalk.All(character))
			{
				int depth = Depth(place);
				Assert.Equal(kind, place.Root.Name);
				seen += depth > last ? "(" : new string(')', last - depth) + " ";
				seen += place.Name;
				last = depth;
			}

			FinishProbe.AssertSame(expected, (seen + new string(')', last)).Trim());
		}

		private static int Depth(EquipmentPlace place)
		{
			return place.Holder == null ? 0 : 1 + Depth(place.Holder);
		}

		// The form can hang an underbarrel weapon on another one.
		[Fact]
		public void UnderbarrelWeaponsAreFoundAtAnyDepth()
		{
			Character character = new Character();
			FinishProbe.Put(character, "Weapon/Underbarrel/Underbarrel/WeaponMod", "0", "Probe");

			Assert.Equal("Holder1, Holder2, Holder3, Probe",
				string.Join(", ", EquipmentWalk.All(character).Select(place => place.Name)));
		}

		[Fact]
		public void EachKindFollowsTheOthersInTheOrderOfTheMessage()
		{
			Character character = new Character();
			foreach (string kind in new[] { "Vehicle", "Weapon", "Armor", "Cyberware", "Gear" })
				FinishProbe.Put(character, kind, "0", kind);

			Assert.Equal("Gear, Cyberware, Armor, Weapon, Vehicle",
				string.Join(", ", EquipmentWalk.All(character).Select(place => place.Name)));
		}

		[Theory]
		[InlineData("Weapon/WeaponMod", true)]
		[InlineData("Weapon/Accessory", true)]
		[InlineData("Weapon/Underbarrel", true)]
		[InlineData("Vehicle/VehicleMod", true)]
		[InlineData("Armor/ArmorMod", false)]
		public void PartsThatCameWithTheirHolderAreMarked(string path, bool marked)
		{
			Character character = new Character();
			FinishProbe.Put(character, path, "0", included: true);
			FinishProbe.Put(character, path, "0");

			Assert.Equal(new[] { false, marked, false, false },
				EquipmentWalk.All(character).Select(place => place.BuiltIn));
		}
	}
}
