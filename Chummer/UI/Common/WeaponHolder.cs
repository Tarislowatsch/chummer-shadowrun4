using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// The Weapon the user has selected to add something to, with its Node.
	/// </summary>
	public sealed class WeaponHolder
	{
		public WeaponHolder(Weapon objWeapon, TreeNode objNode, WeaponMenus objMenus, bool blnOnVehicle)
		{
			Weapon = objWeapon;
			Node = objNode;
			Menus = objMenus;
			OnVehicle = blnOnVehicle;
		}

		/// <summary>
		/// Null if no Weapon is selected.
		/// </summary>
		public Weapon Weapon { get; }

		public TreeNode Node { get; }

		public WeaponMenus Menus { get; }

		public bool OnVehicle { get; }
	}
}
