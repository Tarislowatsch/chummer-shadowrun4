using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// What came of moving Gear between the character and a Vehicle.
	/// </summary>
	public sealed class GearMove
	{
		internal GearMove(Gear objItem, bool blnJoinedStack, IReadOnlyList<Weapon> lstWeapons, EquipmentRemoval objRemoval)
		{
			Item = objItem;
			JoinedStack = blnJoinedStack;
			Weapons = lstWeapons;
			Removal = objRemoval;
		}

		/// <summary>
		/// The Gear where it is now: a new item, or the stack it joined.
		/// </summary>
		public Gear Item { get; }

		/// <summary>
		/// Whether the Item was there before.
		/// </summary>
		public bool JoinedStack { get; }

		/// <summary>
		/// The Weapons the Gear brought that moved with it.
		/// </summary>
		public IReadOnlyList<Weapon> Weapons { get; }

		/// <summary>
		/// What went from the old place with the last piece, null if some are left there.
		/// </summary>
		public EquipmentRemoval Removal { get; }
	}
}
