using System.Linq;

namespace Chummer
{
	/// <summary>
	/// The items of a character that hold more than their Capacity or Slots.
	/// </summary>
	public static class OverfilledItems
	{
		public static int Count(Character objCharacter)
		{
			return EquipmentWalk.All(objCharacter).Count(objPlace => Remaining(objPlace) < 0);
		}

		// - gear is checked with one level of plugins, and only where nothing else holds it
		// - cyberware built into a vehicle is not checked
		private static int Remaining(EquipmentPlace objPlace)
		{
			switch (objPlace.Item)
			{
				case Armor objArmor:
					return objArmor.CapacityRemaining;
				case Weapon objWeapon:
					return objWeapon.SlotsRemaining;
				case Vehicle objVehicle:
					return objVehicle.Slots - objVehicle.SlotsUsed;
				case Cyberware objCyberware when !(objPlace.Root.Item is Vehicle):
					return objCyberware.CapacityRemaining;
				case Gear objGear when IsLoose(objPlace) || (objPlace.Holder.Item is Gear && IsLoose(objPlace.Holder)):
					return objGear.CapacityRemaining;
				default:
					return 0;
			}
		}

		private static bool IsLoose(EquipmentPlace objPlace)
		{
			return objPlace.Holder == null || objPlace.Holder.Item is Vehicle;
		}
	}
}
