using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// The Weapon list of a form with the menus of its Nodes.
	/// </summary>
	public sealed class FormWeaponTree
	{
		private readonly TreeView _treWeapons;

		public FormWeaponTree(TreeView treWeapons, WeaponMenus objMenus)
		{
			_treWeapons = treWeapons;
			Menus = objMenus;
		}

		public TreeNode Root => _treWeapons.Nodes[0];

		public WeaponMenus Menus { get; }
	}
}
