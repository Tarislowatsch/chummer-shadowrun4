using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// The Vehicle list of a form with the menus of its Nodes.
	/// </summary>
	public sealed class FormVehicleTree
	{
		private readonly TreeView _treVehicles;

		public FormVehicleTree(TreeView treVehicles, ContextMenuStrip cmsVehicle, ContextMenuStrip cmsVehicleLocation, ContextMenuStrip cmsVehicleGear, WeaponMenus objWeaponMenus)
		{
			_treVehicles = treVehicles;
			VehicleMenu = cmsVehicle;
			LocationMenu = cmsVehicleLocation;
			GearMenu = cmsVehicleGear;
			WeaponMenus = objWeaponMenus;
		}

		public TreeNode Root => _treVehicles.Nodes[0];

		public TreeNode SelectedNode
		{
			get => _treVehicles.SelectedNode;
			set => _treVehicles.SelectedNode = value;
		}

		public ContextMenuStrip VehicleMenu { get; }

		public ContextMenuStrip LocationMenu { get; }

		public ContextMenuStrip GearMenu { get; }

		public WeaponMenus WeaponMenus { get; }
	}
}
