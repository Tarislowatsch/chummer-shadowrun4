using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// The menus of a Weapon Node and the Nodes of its parts.
	/// </summary>
	public sealed class WeaponMenus
	{
		public WeaponMenus(ContextMenuStrip cmsWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear)
		{
			Weapon = cmsWeapon;
			Mod = cmsWeaponMod;
			Accessory = cmsWeaponAccessory;
			AccessoryGear = cmsWeaponAccessoryGear;
		}

		public ContextMenuStrip Weapon { get; }

		public ContextMenuStrip Mod { get; }

		public ContextMenuStrip Accessory { get; }

		public ContextMenuStrip AccessoryGear { get; }
	}
}
