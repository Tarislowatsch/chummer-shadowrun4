using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// The Weapon the user has selected to add something to, with its Node.
	/// </summary>
	public sealed class WeaponHolder
	{
		public WeaponHolder(Weapon objWeapon, TreeNode objNode, WeaponMenus objMenus, bool blnOnVehicle, Vehicle objVehicle = null)
		{
			Weapon = objWeapon;
			Node = objNode;
			Menus = objMenus;
			OnVehicle = blnOnVehicle;
			Vehicle = objVehicle;
		}

		/// <summary>
		/// Null if no Weapon is selected.
		/// </summary>
		public Weapon Weapon { get; }

		public TreeNode Node { get; }

		public WeaponMenus Menus { get; }

		public bool OnVehicle { get; }

		/// <summary>
		/// Vehicle that has the Weapon, null if the character carries it or no Weapon is selected.
		/// </summary>
		public Vehicle Vehicle { get; }
	}
}
