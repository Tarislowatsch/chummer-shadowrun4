using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// Why a piece of equipment was not added.
	/// </summary>
	public enum AdditionRefusal
	{
		None,
		ChoiceCancelled,
		CapacityReached,
		NotEnoughNuyen,
		NoAccessoryOnCyberweapon,
		NoUnderbarrelOnCyberweapon,
		WeaponTakesNoAccessory,
		WeaponTakesNoMod,
		NoWeaponMount,
	}

	/// <summary>
	/// What came of adding a piece of equipment.
	/// </summary>
	public sealed class EquipmentAddition<T> where T : CatalogEntity
	{
		internal EquipmentAddition(AdditionRefusal enmRefusal)
		{
			Refusal = enmRefusal;
			Weapons = new Weapon[0];
		}

		internal EquipmentAddition(T objItem) : this(objItem, new Weapon[0])
		{
		}

		internal EquipmentAddition(T objItem, IReadOnlyList<Weapon> lstWeapons)
		{
			Item = objItem;
			Weapons = lstWeapons;
		}

		/// <summary>
		/// Why nothing was added, None if it was.
		/// </summary>
		public AdditionRefusal Refusal { get; }

		/// <summary>
		/// The new item, null if it was refused.
		/// </summary>
		public T Item { get; }

		/// <summary>
		/// Weapons the character got with the item.
		/// </summary>
		public IReadOnlyList<Weapon> Weapons { get; }

		/// <summary>
		/// Sensor of the Vehicle that the item improved, null if there is none.
		/// </summary>
		public Gear ChangedSensor { get; internal set; }
	}
}
