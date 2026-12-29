using System;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// The weapons a vehicle comes with go into its weapon mounts.
	[Collection(AppHost.Collection)]
	public class BuiltInVehicleWeaponTests
	{
		private const string Tank = "BMP-5 IFV (Battle Tank)";
		private const string Missile = "Missile: Khrizantema (AT-15 Springer)";

		// - the first vehicle has a mount to spare
		// - the second one has five weapons for two mounts: what finds no free one goes into the first
		[Theory]
		[InlineData("M-2A4 Bradley (Infantry Fighting Vehicle)",
			"Weapon Mount (Reinforced, External, Heavy Turret, Armored): 30mm Auto Cannon",
			"Weapon Mount (Reinforced, External, Turret, Remote): M-240", "Weapon Mount (Normal, Internal, Turret, Armored): ")]
		[InlineData(Tank, "Weapon Mount (Reinforced, External, Heavy Turret, Armored): 30mm Auto Cannon, "
			+ Missile + ", " + Missile + ", " + Missile, "Weapon Mount (Normal, External, Turret, Remote): " + Missile)]
		public void AWeaponTakesTheFirstFreeMount(string name, params string[] pinned)
		{
			PinnedLines.AssertEqual(name, pinned, New(name).Mods.Where(mod => mod.Name.StartsWith("Weapon Mount") || mod.Weapons.Count > 0)
				.Select(mod => mod.Name + ": " + string.Join(", ", mod.Weapons.Select(weapon => weapon.Name))));
		}

		[Fact]
		public void WithoutAMountTheWeaponIsLeftOut()
		{
			Vehicle vehicle = New(Tank, record => ProbeObjects.SetField(record, "mods", null));

			Assert.Empty(vehicle.Mods);
			Assert.Empty(vehicle.Weapons);
		}

		// No vehicle in the data has such a weapon, custom data can.
		[Fact]
		public void AWeaponBringsItsPartsForFree()
		{
			Weapon weapon = New(Tank, record => record["weapons"].InnerXml = "<weapon><name>Ares HVAR</name>"
				+ "<accessories><accessory><name>Imaging Scope</name><mount>Top</mount></accessory></accessories>"
				+ "<mods><mod><name>Laser Sight</name></mod></mods></weapon>").Mods.SelectMany(mod => mod.Weapons).Single();

			WeaponAccessory scope = weapon.WeaponAccessories.Single(part => part.Name == "Imaging Scope");
			Assert.Equal("Top 0", scope.Mount + " " + scope.Cost);
			Assert.Equal("0", weapon.WeaponMods.Single(part => part.Name == "Laser Sight").Cost);
		}

		private static Vehicle New(string name, Action<XmlNode> change = null)
		{
			XmlNode record = CreateBaseline.Record("vehicles", name).CloneNode(true);
			change?.Invoke(record);
			return CreateBaseline.NewVehicle(record, new Character());
		}
	}
}
