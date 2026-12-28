using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// Why a piece of equipment stays where it is.
	/// </summary>
	public enum RemovalRefusal
	{
		None,
		BuiltInCyberware,
		Cyberweapon,
		GearWeapon,
		QualityWeapon,
		VehicleGearWeapon,
		IncludedVehicleMod,
		NotFound,
	}

	/// <summary>
	/// What came of removing a piece of equipment.
	/// </summary>
	public sealed class EquipmentRemoval
	{
		internal EquipmentRemoval(RemovalRefusal enmRefusal, IReadOnlyList<string> lstWeaponIds, Gear objChangedSensor = null)
		{
			Refusal = enmRefusal;
			WeaponIds = lstWeaponIds;
			ChangedSensor = objChangedSensor;
		}

		/// <summary>
		/// Why nothing was removed, None if it was.
		/// </summary>
		public RemovalRefusal Refusal { get; }

		/// <summary>
		/// InternalIds of the Weapons the item and its parts refer to, whether or not they were still there.
		/// </summary>
		public IReadOnlyList<string> WeaponIds { get; }

		/// <summary>
		/// Sensor of the Vehicle that lost a step with the item, null if there is none.
		/// </summary>
		public Gear ChangedSensor { get; }
	}
}
