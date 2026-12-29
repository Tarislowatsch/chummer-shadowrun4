using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// The Weapon list of a form with the menus of its Nodes.
	/// </summary>
	public sealed class FormWeaponTree
	{
		private readonly TreeView _treWeapons;

		public FormWeaponTree(TreeView treWeapons, ContextMenuStrip cmsWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear)
		{
			_treWeapons = treWeapons;
			WeaponMenu = cmsWeapon;
			ModMenu = cmsWeaponMod;
			AccessoryMenu = cmsWeaponAccessory;
			AccessoryGearMenu = cmsWeaponAccessoryGear;
		}

		public TreeNode Root => _treWeapons.Nodes[0];

		public ContextMenuStrip WeaponMenu { get; }

		public ContextMenuStrip ModMenu { get; }

		public ContextMenuStrip AccessoryMenu { get; }

		public ContextMenuStrip AccessoryGearMenu { get; }
	}
}
