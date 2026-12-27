using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class VehicleSensorTests
	{
		[Fact]
		public void ASensorMovesOneStepAtATime()
		{
			Character character = new Character();
			Vehicle vehicle = new Vehicle(character);
			vehicle.Gear.Add(new Gear(character) { Name = "Camera" });
			Assert.Null(VehicleSensor.Improve(vehicle, character));
			Gear sensor = new Gear(character) { Name = "Microdrone Sensor" };
			vehicle.Gear.Add(sensor);
			VehicleMod mod = new VehicleMod(character);
			Assert.Null(VehicleSensor.TakeBack(mod, vehicle, character));
			EquipmentOutfit.ImproveSensor(mod, sensor);
			sensor.Name = "Microdrone Sensor";
			Assert.Null(VehicleSensor.TakeBack(mod, vehicle, character));
			string[] steps =
			{
				"Minidrone Sensor", "Small Drone Sensor", "Medium Drone Sensor", "Large Drone Sensor", "Vehicle Sensor",
				"Extra-Large Vehicle Sensor",
			};

			Assert.Equal(steps, steps.Select(step => VehicleSensor.Improve(vehicle, character).Name));
			Assert.Null(VehicleSensor.Improve(vehicle, character));
			int best = sensor.Signal;
			Assert.Null(VehicleSensor.TakeBack(new VehicleMod(character), vehicle, character));
			Assert.Equal(steps.Last(), sensor.Name);
			Assert.Equal(steps.Reverse().Skip(1).Concat(new[] { "Microdrone Sensor" }),
				steps.Select(step => VehicleSensor.TakeBack(mod, vehicle, character).Name));
			Assert.True(sensor.Signal < best);
			Assert.Equal("Camera", vehicle.Gear[0].Name);
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation)]
		[InlineData(KarmaRaiseTests.Magician)]
		public void AnAddedModImprovesTheSensor(string fixture)
		{
			EquipmentOutfit outfit = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				outfit.PickAndClick(form, "van", "tsVehicleAddMod_Click");

				Assert.Equal("Improved Sensor Array", character.Vehicles.Last().Mods.Last().Name);
				Assert.Equal("Vehicle Sensor", character.Vehicles.Last().Gear[0].Name);
				Assert.StartsWith("Vehicle Sensor", KarmaUndoTests.Node(form, "treVehicles", outfit.Ids["van/gear"]).Text);
			}, dialog => FormHost.Confirm<frmSelectVehicleMod>(dialog,
				() => EquipmentForm.Pick(dialog, "lstMod", null, "Improved Sensor Array", 0, true)), character =>
			{
				outfit = new EquipmentOutfit(character, "Vehicle");
				character.Vehicles.Last().Gear[0].Name = "Large Drone Sensor";
			});
		}
	}
}
