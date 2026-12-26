using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Sensor of a Vehicle, which some mods improve by one step.
	/// </summary>
	public static class VehicleSensor
	{
		private static readonly string[] Steps =
		{
			"Microdrone Sensor", "Minidrone Sensor", "Small Drone Sensor", "Medium Drone Sensor",
			"Large Drone Sensor", "Vehicle Sensor", "Extra-Large Vehicle Sensor",
		};

		/// <summary>
		/// Raise the Sensor by one step.
		/// </summary>
		/// <returns>The Sensor, null if it stays as it is.</returns>
		public static Gear Improve(Vehicle objVehicle, Character objCharacter)
		{
			return Change(objVehicle, objCharacter, 1);
		}

		/// <summary>
		/// Lower the Sensor by one step if the mod had improved it.
		/// </summary>
		/// <returns>The Sensor, null if it stays as it is.</returns>
		public static Gear TakeBack(VehicleMod objMod, Vehicle objVehicle, Character objCharacter)
		{
			return objMod.Bonus?["improvesensor"] == null ? null : Change(objVehicle, objCharacter, -1);
		}

		private static Gear Change(Vehicle objVehicle, Character objCharacter, int intSteps)
		{
			Gear objSensor = objVehicle.Gear.Find(objGear => Steps.Contains(objGear.Name));
			if (objSensor == null)
				return null;
			int intStep = Array.IndexOf(Steps, objSensor.Name) + intSteps;
			if (intStep < 0 || intStep >= Steps.Length)
				return null;

			XmlNode objXmlSensor = XmlManager.Instance.Load("gear.xml")
				.SelectSingleNode("/chummer/gears/gear[name = \"" + Steps[intStep] + "\" and category = \"Sensors\"]");
			Gear objNewSensor = new Gear(objCharacter);
			objNewSensor.Create(objXmlSensor, objCharacter, new TreeNode(), 0, new List<Weapon>(), new List<TreeNode>());

			objSensor.Name = objNewSensor.Name;
			objSensor.Rating = objNewSensor.Rating;
			objSensor.Capacity = objNewSensor.Capacity;
			objSensor.Signal = objNewSensor.Signal;
			objSensor.Avail = objNewSensor.Avail;
			objSensor.Cost = objNewSensor.Cost;
			objSensor.Source = objNewSensor.Source;
			objSensor.Page = objNewSensor.Page;
			return objSensor;
		}
	}
}
