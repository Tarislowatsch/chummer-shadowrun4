using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// CommonFunctions plus the equipment trees and the question before a deletion.
	/// </summary>
	public class FormFunctions : CommonFunctions
	{
		private readonly Character _objCharacter;

		public FormFunctions(Character objCharacter) : base(objCharacter)
		{
			_objCharacter = objCharacter;
		}

		#region Tree Functions
		/// <summary>
		/// Find a TreeNode in a TreeView based on its Tag.
		/// </summary>
		/// <param name="strGuid">InternalId of the Node to find.</param>
		/// <param name="treTree">TreeView to search.</param>
		public TreeNode FindNode(string strGuid, TreeView treTree)
		{
			TreeNode objFound = new TreeNode();
			foreach (TreeNode objNode in treTree.Nodes)
			{
				if (objNode.Tag.ToString() == strGuid)
					return objNode;
				else
				{
					objFound = FindNode(strGuid, objNode);
					if (objFound != null)
						return objFound;
				}
			}
			return null;
		}

		/// <summary>
		/// Find a TreeNode in a TreeNode based on its Tag.
		/// </summary>
		/// <param name="strGuid">InternalId of the Node to find.</param>
		/// <param name="objNode">TreeNode to search.</param>
		public TreeNode FindNode(string strGuid, TreeNode objNode)
		{
			TreeNode objFound = new TreeNode();
			foreach (TreeNode objChild in objNode.Nodes)
			{
				if (objChild.Tag.ToString() == strGuid)
					return objChild;
				else
				{
					objFound = FindNode(strGuid, objChild);
					if (objFound != null)
						return objFound;
				}
			}
			return null;
		}

		/// <summary>
		/// Clear the background colour for all TreeNodes except the one currently being hovered over during a drag-and-drop operation.
		/// </summary>
		/// <param name="treTree">TreeView to check.</param>
		/// <param name="objHighlighted">TreeNode that is currently being hovered over.</param>
		public void ClearNodeBackground(TreeView treTree, TreeNode objHighlighted)
		{
			foreach (TreeNode objNode in treTree.Nodes)
			{
				if (objNode != objHighlighted)
					objNode.BackColor = SystemColors.Window;
				ClearNodeBackground(objNode, objHighlighted);
			}
		}

		/// <summary>
		/// Recursive method to clear the background colour for all TreeNodes except the one currently being hovered over during a drag-and-drop operation.
		/// </summary>
		/// <param name="objNode">Parent TreeNode to check.</param>
		/// <param name="objHighlighted">TreeNode that is currently being hovered over.</param>
		private void ClearNodeBackground(TreeNode objNode, TreeNode objHighlighted)
		{
			foreach (TreeNode objChild in objNode.Nodes)
			{
				if (objChild != objHighlighted)
					objChild.BackColor = SystemColors.Window;
				if (objChild.Nodes.Count > 0)
					ClearNodeBackground(objChild, objHighlighted);
			}
		}

		/// <summary>
		/// Build up the Tree for the current piece of Gear and all of its children.
		/// </summary>
		/// <param name="objGear">Gear to iterate through.</param>
		/// <param name="objNode">TreeNode to append to.</param>
		/// <param name="objMenu">ContextMenuStrip that the new TreeNodes should use.</param>
		public void BuildGearTree(Gear objGear, TreeNode objNode, ContextMenuStrip objMenu)
		{
			foreach (Gear objChild in objGear.Children)
			{
				TreeNode objChildNode = new TreeNode();
				objChildNode.Text = objChild.DisplayName;
				objChildNode.Tag = objChild.InternalId;
				objChildNode.ContextMenuStrip = objMenu;
				if (objChild.Notes != string.Empty)
					objChildNode.ForeColor = Color.SaddleBrown;
				objChildNode.ToolTipText = objChild.Notes;

				objNode.Nodes.Add(objChildNode);
				objNode.Expand();

				// Set the Gear's Parent.
				objChild.Parent = objGear;

				BuildGearTree(objChild, objChildNode, objMenu);
			}
		}

		/// <summary>
		/// Build up the Tree for the current piece of Cyberware and all of its children.
		/// </summary>
		/// <param name="objCyberware">Cyberware to iterate through.</param>
		/// <param name="objParentNode">TreeNode to append to.</param>
		/// <param name="objMenu">ContextMenuStrip that the new Cyberware TreeNodes should use.</param>
		/// <param name="objGearMenu">ContextMenuStrip that the new Gear TreeNodes should use.</param>
		public void BuildCyberwareTree(Cyberware objCyberware, TreeNode objParentNode, ContextMenuStrip objMenu, ContextMenuStrip objGearMenu)
		{
				TreeNode objNode = new TreeNode();
				objNode.Text = objCyberware.DisplayName;
				objNode.Tag = objCyberware.InternalId;
				if (objCyberware.Notes != string.Empty)
					objNode.ForeColor = Color.SaddleBrown;
				objNode.ToolTipText = objCyberware.Notes;
				objNode.ContextMenuStrip = objMenu;

				objParentNode.Nodes.Add(objNode);
				objParentNode.Expand();

				foreach (Cyberware objChild in objCyberware.Children)
					BuildCyberwareTree(objChild, objNode, objMenu, objGearMenu);

				foreach (Gear objGear in objCyberware.Gear)
				{
					TreeNode objGearNode = new TreeNode();
					objGearNode.Text = objGear.DisplayName;
					objGearNode.Tag = objGear.InternalId;
					if (objGear.Notes != string.Empty)
						objGearNode.ForeColor = Color.SaddleBrown;
					objGearNode.ToolTipText = objGear.Notes;
					objGearNode.ContextMenuStrip = objGearMenu;

					BuildGearTree(objGear, objGearNode, objGearMenu);

					objNode.Nodes.Add(objGearNode);
					objNode.Expand();
				}

		}

		/// <summary>
		/// Sort the contents of a TreeView alphabetically within each group Node.
		/// </summary>
		/// <param name="treTree">TreeView to sort.</param>
		public void SortTree(TreeView treTree)
		{
			for (int i = 0; i <= treTree.Nodes.Count - 1; i++)
			{
				List<TreeNode> lstNodes = new List<TreeNode>();
				foreach (TreeNode objNode in treTree.Nodes[i].Nodes)
					lstNodes.Add(objNode);
				treTree.Nodes[i].Nodes.Clear();
				try
				{
					SortByName objSort = new SortByName();
					lstNodes.Sort(objSort.Compare);
				}
				catch
				{
				}

				foreach (TreeNode objNode in lstNodes)
					treTree.Nodes[i].Nodes.Add(objNode);

				treTree.Nodes[i].Expand();
			}
		}

		/// <summary>
		/// Delete a piece of Gear from the character, and its Weapons from their TreeView.
		/// </summary>
		/// <param name="objGear">Gear to delete.</param>
		/// <param name="treWeapons">TreeView that holds the list of Weapons.</param>
		/// <param name="objImprovementManager">Improvement Manager the character is using.</param>
		public void DeleteGear(Gear objGear, TreeView treWeapons, ImprovementManager objImprovementManager)
		{
			RemoveNodes(DeleteGear(objGear, objImprovementManager), treWeapons);
		}

		/// <summary>
		/// Delete a piece of Gear from a Vehicle, and its Weapons from their TreeView.
		/// </summary>
		/// <param name="objGear">Gear to delete.</param>
		/// <param name="treVehicles">TreeView that holds the list of Vehicles.</param>
		/// <param name="objVehicle">Vehicle to remove items from.</param>
		/// <param name="objImprovementManager">Improvement Manager the character is using.</param>
		public void DeleteVehicleGear(Gear objGear, TreeView treVehicles, Vehicle objVehicle, ImprovementManager objImprovementManager)
		{
			RemoveNodes(DeleteVehicleGear(objGear, objVehicle, objImprovementManager), treVehicles);
		}

		/// <summary>
		/// Tell the user why an item cannot be removed.
		/// </summary>
		/// <returns>Whether there was anything to tell.</returns>
		public bool ShowRefusal(RemovalRefusal enmRefusal)
		{
			switch (enmRefusal)
			{
				case RemovalRefusal.BuiltInCyberware:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotRemoveCyberware"), LanguageManager.Instance.GetString("MessageTitle_CannotRemoveCyberware"));
					return true;
				case RemovalRefusal.Cyberweapon:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotRemoveCyberweapon"), LanguageManager.Instance.GetString("MessageTitle_CannotRemoveCyberweapon"));
					return true;
				case RemovalRefusal.GearWeapon:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotRemoveGearWeapon"), LanguageManager.Instance.GetString("MessageTitle_CannotRemoveGearWeapon"));
					return true;
				case RemovalRefusal.QualityWeapon:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotRemoveQualityWeapon"), LanguageManager.Instance.GetString("MessageTitle_CannotRemoveQualityWeapon"));
					return true;
				case RemovalRefusal.VehicleGearWeapon:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotRemoveGearWeaponVehicle"), LanguageManager.Instance.GetString("MessageTitle_CannotRemoveGearWeapon"));
					return true;
				default:
					return false;
			}
		}

		private static void ShowRefusal(string strMessage, string strTitle)
		{
			MessageBox.Show(strMessage, strTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
		}

		/// <summary>
		/// Delete the selected Martial Art, Advantage or Maneuver once the user agrees.
		/// </summary>
		/// <returns>Whether it was deleted.</returns>
		public bool DeleteMartialArt(TreeView treMartialArts, ImprovementManager objImprovementManager)
		{
			TreeNode objSelected = treMartialArts.SelectedNode;
			if (objSelected.Level == 0 || !ConfirmDelete(LanguageManager.Instance.GetString("Message_DeleteMartialArt")))
				return false;

			if (DeleteMartialArt(objSelected.Tag.ToString(), objImprovementManager) != CreationLimit.None)
			{
				ShowRefusal(LanguageManager.Instance.GetString("Message_MartialArtManeuverLimit"), LanguageManager.Instance.GetString("MessageTitle_MartialArtManeuverLimit"));
				return false;
			}
			objSelected.Remove();
			return true;
		}

		/// <summary>
		/// Take a removed item and its Weapons off the screen, or tell why it was not removed.
		/// </summary>
		/// <param name="objRemoval">What came of removing the selected item.</param>
		/// <param name="treItems">TreeView the item is selected in.</param>
		/// <param name="treWeapons">TreeView that holds the Weapons.</param>
		/// <returns>Whether the item was removed.</returns>
		public bool ShowRemoval(EquipmentRemoval objRemoval, TreeView treItems, TreeView treWeapons)
		{
			if (ShowRefusal(objRemoval.Refusal))
				return false;

			TreeNode objNode = treItems.SelectedNode;
			RemoveNodes(objRemoval.WeaponIds, treWeapons);
			ShowSensor(objRemoval.ChangedSensor, treItems);
			objNode.Remove();
			return true;
		}

		/// <summary>
		/// Show the name of a Vehicle's Sensor after it changed. Null is no change.
		/// </summary>
		public void ShowSensor(Gear objSensor, TreeView treVehicles)
		{
			if (objSensor != null)
				FindNode(objSensor.InternalId, treVehicles).Text = objSensor.DisplayNameShort;
		}

		/// <summary>
		/// Remove the Node of a location and hang what was in it below another one.
		/// </summary>
		public void DissolveLocation(TreeNode objLocation, TreeNode objNewParent)
		{
			foreach (TreeNode objNode in objLocation.Nodes.Cast<TreeNode>().ToList())
			{
				objNode.Remove();
				objNewParent.Nodes.Add(objNode);
			}
			objNewParent.Expand();
			objLocation.Remove();
		}

		private void RemoveNodes(IEnumerable<string> lstIds, TreeView treTree)
		{
			foreach (string strId in lstIds)
				FindNode(strId, treTree)?.Remove();
		}
		#endregion

		#region TreeNode Creation Methods
		/// <summary>
		/// Add a piece of Armor to the Armor TreeView.
		/// </summary>
		/// <param name="objArmor">Armor to add.</param>
		/// <param name="treArmor">Armor TreeView.</param>
		/// <param name="cmsArmor">ContextMenuStrip for the Armor Node.</param>
		/// <param name="cmsArmorMod">ContextMenuStrip for Armor Mod Nodes.</param>
		/// <param name="cmsArmorGear">ContextMenuStrip for Armor Gear Nodes.</param>
		public void CreateArmorTreeNode(Armor objArmor, TreeView treArmor, ContextMenuStrip cmsArmor, ContextMenuStrip cmsArmorMod, ContextMenuStrip cmsArmorGear)
		{
			TreeNode objNode = new TreeNode();
			objNode.Text = objArmor.DisplayName;
			objNode.Tag = objArmor.InternalId;
			if (objArmor.Notes != string.Empty)
				objNode.ForeColor = Color.SaddleBrown;
			objNode.ToolTipText = objArmor.Notes;

			foreach (ArmorMod objMod in objArmor.ArmorMods)
			{
				TreeNode objChild = new TreeNode();
				objChild.Text = objMod.DisplayName;
				objChild.Tag = objMod.InternalId;
				objChild.ContextMenuStrip = cmsArmorMod;
				if (objMod.Notes != string.Empty)
					objChild.ForeColor = Color.SaddleBrown;
				objChild.ToolTipText = objMod.Notes;
				objNode.Nodes.Add(objChild);
				objNode.Expand();
			}

			foreach (Gear objGear in objArmor.Gear)
			{
				TreeNode objChild = new TreeNode();
				objChild.Text = objGear.DisplayName;
				objChild.Tag = objGear.InternalId;
				if (objGear.Notes != string.Empty)
					objChild.ForeColor = Color.SaddleBrown;
				objChild.ToolTipText = objGear.Notes;

				BuildGearTree(objGear, objChild, cmsArmorGear);

				objChild.ContextMenuStrip = cmsArmorGear;
				objNode.Nodes.Add(objChild);
				objNode.Expand();
			}

			// An unknown Location falls back to the first Node: the Armor would not be shown at all.
			TreeNode objParent = treArmor.Nodes[0];
			if (objArmor.Location != "")
			{
				foreach (TreeNode objFind in treArmor.Nodes)
				{
					if (objFind.Text == objArmor.Location)
					{
						objParent = objFind;
						break;
					}
				}
			}

			objNode.ContextMenuStrip = cmsArmor;
			objParent.Nodes.Add(objNode);
			objParent.Expand();
		}

		/// <summary>
		/// Add a Vehicle to the TreeView.
		/// </summary>
		/// <param name="objVehicle">Vehicle to add.</param>
		/// <param name="treVehicles">Vehicle TreeView.</param>
		/// <param name="cmsVehicle">ContextMenuStrip for the Vehicle Node.</param>
		/// <param name="cmsVehicleLocation">ContextMenuStrip for Vehicle Location Nodes.</param>
		/// <param name="cmsVehicleWeapon">ContextMenuStrip for Vehicle Weapon Nodes.</param>
		/// <param name="cmsWeaponMod">ContextMenuStrip for Vehicle Weapon Mod Nodes.</param>
		/// <param name="cmsWeaponAccessory">ContextMenuStrip for Vehicle Weapon Accessory Nodes.</param>
		/// <param name="cmsWeaponAccessoryGear">ContextMenuStrip for Vehicle Weapon Accessory Gear Nodes.</param>
		/// <param name="cmsVehicleGear">ContextMenuStrip for Vehicle Gear Nodes.</param>
		public void CreateVehicleTreeNode(Vehicle objVehicle, TreeView treVehicles, ContextMenuStrip cmsVehicle, ContextMenuStrip cmsVehicleLocation, ContextMenuStrip cmsVehicleWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear, ContextMenuStrip cmsVehicleGear)
		{
			TreeNode objNode = new TreeNode();
			objNode.Text = objVehicle.DisplayName;
			objNode.Tag = objVehicle.InternalId;
			if (objVehicle.Notes != string.Empty)
				objNode.ForeColor = Color.SaddleBrown;
			objNode.ToolTipText = objVehicle.Notes;

			// Populate the list of Vehicle Locations.
			foreach (string strLocation in objVehicle.Locations)
			{
				TreeNode objLocation = new TreeNode();
				objLocation.Tag = strLocation;
				objLocation.Text = strLocation;
				objLocation.ContextMenuStrip = cmsVehicleLocation;
				objNode.Nodes.Add(objLocation);
			}

			// VehicleMods.
			foreach (VehicleMod objMod in objVehicle.Mods)
			{
				TreeNode objChildNode = new TreeNode();
				objChildNode.Text = objMod.DisplayName;
				objChildNode.Tag = objMod.InternalId;
				if (objMod.IncludedInVehicle)
					objChildNode.ForeColor = SystemColors.GrayText;
				if (objMod.Notes != string.Empty)
					objChildNode.ForeColor = Color.SaddleBrown;
				objChildNode.ToolTipText = objMod.Notes;

				// Cyberware.
				foreach (Cyberware objCyberware in objMod.Cyberware)
				{
					TreeNode objCyberwareNode = new TreeNode();
					objCyberwareNode.Text = objCyberware.DisplayName;
					objCyberwareNode.Tag = objCyberware.InternalId;
					if (objCyberware.Notes != string.Empty)
						objCyberwareNode.ForeColor = Color.SaddleBrown;
					objCyberwareNode.ToolTipText = objCyberware.Notes;
					objChildNode.Nodes.Add(objCyberwareNode);
					objChildNode.Expand();
				}

				// VehicleWeapons.
				foreach (Weapon objWeapon in objMod.Weapons)
					CreateWeaponTreeNode(objWeapon, objChildNode, cmsVehicleWeapon, cmsWeaponMod, cmsWeaponAccessory, cmsWeaponAccessoryGear);

				// Attach the ContextMenuStrip.
				objChildNode.ContextMenuStrip = cmsVehicle;

				objNode.Nodes.Add(objChildNode);
				objNode.Expand();
			}

			// Vehicle Weapons (not attached to a mount).
			foreach (Weapon objWeapon in objVehicle.Weapons)
				CreateWeaponTreeNode(objWeapon, objNode, cmsVehicleWeapon, cmsWeaponMod, cmsWeaponAccessory, cmsWeaponAccessoryGear);

			// Vehicle Gear.
			foreach (Gear objGear in objVehicle.Gear)
			{
				TreeNode objGearNode = new TreeNode();
				objGearNode.Text = objGear.DisplayName;
				objGearNode.Tag = objGear.InternalId;
				if (objGear.Notes != string.Empty)
					objGearNode.ForeColor = Color.SaddleBrown;
				objGearNode.ToolTipText = objGear.Notes;

				BuildGearTree(objGear, objGearNode, cmsVehicleGear);

				objGearNode.ContextMenuStrip = cmsVehicleGear;

				TreeNode objParent = objNode;
				if (objGear.Location != "")
				{
					foreach (TreeNode objFind in objNode.Nodes)
					{
						if (objFind.Text == objGear.Location)
						{
							objParent = objFind;
							break;
						}
					}
				}

				objParent.Nodes.Add(objGearNode);
				objParent.Expand();
			}

			objNode.ContextMenuStrip = cmsVehicle;
			treVehicles.Nodes[0].Nodes.Add(objNode);
			treVehicles.Nodes[0].Expand();
		}

		/// <summary>
		/// Add a Weapon to the TreeView.
		/// </summary>
		/// <param name="objWeapon">Weapon to add.</param>
		/// <param name="objWeaponsNode">Node to append the Weapon Node to.</param>
		/// <param name="cmsWeapon">ContextMenuStrip for the Weapon Node.</param>
		/// <param name="cmsWeaponMod">ContextMenuStrip for Weapon Mod Nodes.</param>
		/// <param name="cmsWeaponAccessory">ContextMenuStrip for Vehicle Accessory Nodes.</param>
		/// <param name="cmsWeaponAccessoryGear">ContextMenuStrip for Vehicle Weapon Accessory Gear Nodes.</param>
		public void CreateWeaponTreeNode(Weapon objWeapon, TreeNode objWeaponsNode, ContextMenuStrip cmsWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear)
		{
			TreeNode objNode = new TreeNode();
			objNode.Text = objWeapon.DisplayName;
			objNode.Tag = objWeapon.InternalId;
			if (objWeapon.Category.StartsWith("Cyberware") || objWeapon.Category == "Gear" || objWeapon.Category.StartsWith("Quality"))
				objNode.ForeColor = SystemColors.GrayText;
			if (objWeapon.Notes != string.Empty)
				objNode.ForeColor = Color.SaddleBrown;
			objNode.ToolTipText = objWeapon.Notes;

			// Add attached Weapon Accessories.
			foreach (WeaponAccessory objAccessory in objWeapon.WeaponAccessories)
			{
				TreeNode objChild = new TreeNode();
				objChild.Text = objAccessory.DisplayName;
				objChild.Tag = objAccessory.InternalId;
				objChild.ContextMenuStrip = cmsWeaponAccessory;
				if (objAccessory.Notes != string.Empty)
					objChild.ForeColor = Color.SaddleBrown;
				objChild.ToolTipText = objAccessory.Notes;

				// Add any Gear attached to the Weapon Accessory.
				foreach (Gear objGear in objAccessory.Gear)
				{
					TreeNode objGearChild = new TreeNode();
					objGearChild.Text = objGear.DisplayName;
					objGearChild.Tag = objGear.InternalId;
					if (objGear.Notes != string.Empty)
						objGearChild.ForeColor = Color.SaddleBrown;
					objGearChild.ToolTipText = objGear.Notes;

					BuildGearTree(objGear, objGearChild, cmsWeaponAccessoryGear);

					objGearChild.ContextMenuStrip = cmsWeaponAccessoryGear;
					objChild.Nodes.Add(objGearChild);
					objChild.Expand();
				}

				objNode.Nodes.Add(objChild);
				objNode.Expand();
			}

			// Add Attached Weapon Modifications.
			foreach (WeaponMod objMod in objWeapon.WeaponMods)
			{
				TreeNode objChild = new TreeNode();
				objChild.Text = objMod.DisplayName;
				objChild.Tag = objMod.InternalId;
				objChild.ContextMenuStrip = cmsWeaponMod;
				if (objMod.Notes != string.Empty)
					objChild.ForeColor = Color.SaddleBrown;
				objChild.ToolTipText = objMod.Notes;
				objNode.Nodes.Add(objChild);
				objNode.Expand();
			}

			// Add Underbarrel Weapons.
			if (objWeapon.UnderbarrelWeapons.Count > 0)
			{
				foreach (Weapon objUnderbarrelWeapon in objWeapon.UnderbarrelWeapons)
					CreateWeaponTreeNode(objUnderbarrelWeapon, objNode, cmsWeapon, cmsWeaponMod, cmsWeaponAccessory, cmsWeaponAccessoryGear);
			}

			// If this is not an Underbarrel Weapon and it has a Location, find the Location Node that this should be attached to instead.
			if (!objWeapon.IsUnderbarrelWeapon && objWeapon.Location != string.Empty)
			{
				foreach (TreeNode objLocationNode in objWeaponsNode.TreeView.Nodes)
				{
					if (objLocationNode.Text == objWeapon.Location)
					{
						objWeaponsNode = objLocationNode;
						break;
					}
				}
			}

			objNode.ContextMenuStrip = cmsWeapon;
			objWeaponsNode.Nodes.Add(objNode);
			objWeaponsNode.Expand();
		}
		#endregion

		/// <summary>
		/// Verify that the user wants to delete an item.
		/// </summary>
		public bool ConfirmDelete(string strMessage)
		{
			if (!_objCharacter.Options.ConfirmDelete)
				return true;
			else
			{
				if (MessageBox.Show(strMessage, LanguageManager.Instance.GetString("MessageTitle_Delete"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
					return false;
				else
					return true;
			}
		}
	}
}
