using System;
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

		// In the order of the nodes of the Spell TreeView.
		private static readonly string[] SpellCategories = { "Combat", "Detection", "Health", "Illusion", "Manipulation", "Geomancy Ritual" };

		// In the order of the nodes of the Complex Form TreeView.
		private static readonly string[] ProgramCategories =
		{
			"Advanced", "ARE Programs", "Autosoft", "Common Use", "Hacking", "Malware",
			"Sensor Software", "Skillsofts", "Tactical AR Software",
		};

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
				// Set the Gear's Parent.
				objChild.Parent = objGear;

				CreateGearTreeNode(objChild, objNode, objMenu);
			}
		}

		/// <summary>
		/// Build up the Tree for the current piece of Cyberware and all of its children.
		/// </summary>
		/// <param name="objCyberware">Cyberware to iterate through.</param>
		/// <param name="objParentNode">TreeNode to append to.</param>
		/// <param name="objMenu">ContextMenuStrip that the new Cyberware TreeNodes should use.</param>
		/// <param name="objGearMenu">ContextMenuStrip that the new Gear TreeNodes should use.</param>
		/// <returns>Node of the Cyberware.</returns>
		public TreeNode BuildCyberwareTree(Cyberware objCyberware, TreeNode objParentNode, ContextMenuStrip objMenu, ContextMenuStrip objGearMenu)
		{
			TreeNode objNode = AddBelow(objParentNode, NewNode(objCyberware.DisplayName, objCyberware.InternalId, objCyberware.Notes, objMenu, ColourWithoutNotes(objCyberware)));

			foreach (Cyberware objChild in objCyberware.Children)
				BuildCyberwareTree(objChild, objNode, objMenu, objGearMenu);

			foreach (Gear objGear in objCyberware.Gear)
				CreateGearTreeNode(objGear, objNode, objGearMenu);

			return objNode;
		}

		/// <summary>
		/// Show the notes of a piece of Cyberware in the tool tip and the colour of its Node.
		/// </summary>
		public void ShowNotes(Cyberware objCyberware, TreeNode objNode)
		{
			ShowNotes(objNode, objCyberware.Notes, ColourWithoutNotes(objCyberware));
		}

		private static void ShowNotes(TreeNode objNode, string strNotes, Color objWithoutNotes)
		{
			objNode.ToolTipText = strNotes;
			objNode.ForeColor = strNotes != "" ? Color.SaddleBrown : objWithoutNotes;
		}

		private static Color ColourWithoutNotes(Cyberware objCyberware)
		{
			return objCyberware.IsBuiltIn ? SystemColors.GrayText : Color.Empty;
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
				case RemovalRefusal.IncludedVehicleMod:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotRemoveVehicleMod"), LanguageManager.Instance.GetString("MessageTitle_CannotRemoveVehicleMod"));
					return true;
				default:
					return false;
			}
		}

		/// <summary>
		/// Tell the user why an item was not added. A choice they cancelled needs no word.
		/// </summary>
		/// <returns>Whether it was refused.</returns>
		public bool ShowRefusal(AdditionRefusal enmRefusal)
		{
			if (enmRefusal == AdditionRefusal.CapacityReached)
				ShowRefusal(LanguageManager.Instance.GetString("Message_CapacityReached"), LanguageManager.Instance.GetString("MessageTitle_CapacityReached"));
			if (enmRefusal == AdditionRefusal.NotEnoughNuyen)
				ShowRefusal(LanguageManager.Instance.GetString("Message_NotEnoughNuyen"), LanguageManager.Instance.GetString("MessageTitle_NotEnoughNuyen"));
			return enmRefusal != AdditionRefusal.None;
		}

		internal static void ShowRefusal(string strMessage, string strTitle)
		{
			MessageBox.Show(strMessage, strTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
		}

		/// <summary>
		/// Tell the user which limit of learning was reached.
		/// </summary>
		/// <param name="enmLimit">Limit that was reached.</param>
		/// <param name="strValue">Name of the Martial Art, or capacity of the Complex Form.</param>
		/// <returns>Whether there was no limit.</returns>
		public bool ShowLimit(CreationLimit enmLimit, string strValue = "")
		{
			switch (enmLimit)
			{
				case CreationLimit.MartialArtAdvantages:
					ShowRefusal(LanguageManager.Instance.GetString("Message_MartialArtAdvantageLimit").Replace("{0}", strValue), LanguageManager.Instance.GetString("MessageTitle_MartialArtAdvantageLimit"));
					break;
				case CreationLimit.MartialArtManeuvers:
					ShowRefusal(LanguageManager.Instance.GetString("Message_MartialArtManeuverLimit"), LanguageManager.Instance.GetString("MessageTitle_MartialArtManeuverLimit"));
					break;
				case CreationLimit.NoComplexFormOptions:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotAddComplexFormOption"), LanguageManager.Instance.GetString("MessageTitle_CannotAddComplexFormOption"));
					break;
				case CreationLimit.ComplexFormCapacity:
					ShowRefusal(LanguageManager.Instance.GetString("Message_ConntAddComplexFormOptionLimit").Replace("{0}", strValue), LanguageManager.Instance.GetString("MessageTitle_CannotAddComplexFormOption"));
					break;
			}
			return enmLimit == CreationLimit.None;
		}

		/// <summary>
		/// Whether a Complex Form can get another Option. The user is told if not.
		/// </summary>
		public bool CanAddOption(TechProgram objProgram)
		{
			return ShowLimit(new CreationLimits(_objCharacter).ForNewOption(objProgram), objProgram.CalculatedCapacity.ToString());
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

			if (!ShowLimit(DeleteMartialArt(objSelected.Tag.ToString(), objImprovementManager)))
				return false;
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
			if (objRemoval.Refusal != RemovalRefusal.None)
			{
				ShowRefusal(objRemoval.Refusal);
				return false;
			}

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

		/// <summary>
		/// Remove the Nodes of these items, where the TreeView shows them.
		/// </summary>
		public void RemoveNodes(IEnumerable<string> lstIds, TreeView treTree)
		{
			foreach (string strId in lstIds)
				FindNode(strId, treTree)?.Remove();
		}
		#endregion

		#region TreeNode Creation Methods
		/// <summary>
		/// Add a Spell to the Node of its category.
		/// </summary>
		/// <param name="objSpell">Spell to add.</param>
		/// <param name="treSpells">Spell TreeView.</param>
		/// <param name="cmsSpell">ContextMenuStrip for the Spell Node.</param>
		/// <returns>The new Node, outside the TreeView if the category is unknown.</returns>
		public TreeNode CreateSpellTreeNode(Spell objSpell, TreeView treSpells, ContextMenuStrip cmsSpell)
		{
			return AddBelowCategory(treSpells, SpellCategories, objSpell.Category,
				NewNode(objSpell.DisplayName, objSpell.InternalId, objSpell.Notes, cmsSpell));
		}

		/// <summary>
		/// Add a Complex Form and its Options to the Node of its category.
		/// </summary>
		/// <param name="objProgram">Complex Form to add.</param>
		/// <param name="treComplexForms">Complex Form TreeView.</param>
		/// <param name="cmsComplexForm">ContextMenuStrip for the Node of a Complex Form that takes Options.</param>
		/// <param name="cmsOption">ContextMenuStrip for the Option Nodes.</param>
		/// <returns>The new Node, outside the TreeView if the category is unknown.</returns>
		public TreeNode CreateTechProgramTreeNode(TechProgram objProgram, TreeView treComplexForms, ContextMenuStrip cmsComplexForm, ContextMenuStrip cmsOption)
		{
			ContextMenuStrip cmsMenu = objProgram.CalculatedCapacity > 0 ? cmsComplexForm : null;
			TreeNode objNode = NewNode(objProgram.DisplayName, objProgram.InternalId, objProgram.Notes, cmsMenu);
			foreach (TechProgramOption objOption in objProgram.Options)
				CreateTechProgramOptionTreeNode(objOption, objNode, cmsOption);
			return AddBelowCategory(treComplexForms, ProgramCategories, objProgram.Category, objNode);
		}

		/// <summary>
		/// Add a Complex Form Option to the Node of its Complex Form.
		/// </summary>
		/// <param name="objOption">Option to add.</param>
		/// <param name="objProgramNode">Node of the Complex Form.</param>
		/// <param name="cmsOption">ContextMenuStrip for the Option Node.</param>
		public TreeNode CreateTechProgramOptionTreeNode(TechProgramOption objOption, TreeNode objProgramNode, ContextMenuStrip cmsOption)
		{
			return AddBelow(objProgramNode, NewNode(objOption.DisplayName, objOption.InternalId, objOption.Notes, cmsOption));
		}

		/// <summary>
		/// Add a Critter Power to the Critter Power TreeView, a Weakness below its own Node.
		/// </summary>
		/// <param name="objPower">Critter Power to add.</param>
		/// <param name="treCritterPowers">Critter Power TreeView.</param>
		/// <param name="cmsCritterPower">ContextMenuStrip for the Critter Power Node.</param>
		public TreeNode CreateCritterPowerTreeNode(CritterPower objPower, TreeView treCritterPowers, ContextMenuStrip cmsCritterPower)
		{
			return AddBelow(treCritterPowers.Nodes[objPower.Category != "Weakness" ? 0 : 1],
				NewNode(objPower.DisplayName, objPower.InternalId, objPower.Notes, cmsCritterPower));
		}

		/// <summary>
		/// Add a Martial Art and its Advantages to the Martial Arts TreeView.
		/// </summary>
		/// <param name="objMartialArt">Martial Art to add.</param>
		/// <param name="treMartialArts">Martial Arts TreeView.</param>
		/// <param name="cmsMartialArts">ContextMenuStrip for the Martial Art Node.</param>
		public TreeNode CreateMartialArtTreeNode(MartialArt objMartialArt, TreeView treMartialArts, ContextMenuStrip cmsMartialArts)
		{
			// The tag is the name: a Martial Art has no InternalId.
			TreeNode objNode = NewNode(objMartialArt.DisplayName, objMartialArt.Name, objMartialArt.Notes, cmsMartialArts);
			foreach (MartialArtAdvantage objAdvantage in objMartialArt.Advantages)
				CreateMartialArtAdvantageTreeNode(objAdvantage, objNode);
			return AddBelow(treMartialArts.Nodes[0], objNode);
		}

		/// <summary>
		/// Add a Martial Art Advantage to the Node of its Martial Art.
		/// </summary>
		/// <param name="objAdvantage">Martial Art Advantage to add.</param>
		/// <param name="objMartialArtNode">Node of the Martial Art.</param>
		public TreeNode CreateMartialArtAdvantageTreeNode(MartialArtAdvantage objAdvantage, TreeNode objMartialArtNode)
		{
			return AddBelow(objMartialArtNode, NewNode(objAdvantage.DisplayName, objAdvantage.InternalId, "", null));
		}

		/// <summary>
		/// Add a Martial Art Maneuver to the Martial Arts TreeView.
		/// </summary>
		/// <param name="objManeuver">Martial Art Maneuver to add.</param>
		/// <param name="treMartialArts">Martial Arts TreeView.</param>
		/// <param name="cmsManeuver">ContextMenuStrip for the Maneuver Node.</param>
		public TreeNode CreateMartialArtManeuverTreeNode(MartialArtManeuver objManeuver, TreeView treMartialArts, ContextMenuStrip cmsManeuver)
		{
			return AddBelow(treMartialArts.Nodes[1], NewNode(objManeuver.DisplayName, objManeuver.InternalId, objManeuver.Notes, cmsManeuver));
		}

		/// <summary>
		/// Add a Metamagic or Echo to the Metamagic TreeView.
		/// </summary>
		/// <param name="objMetamagic">Metamagic to add.</param>
		/// <param name="treMetamagic">Metamagic TreeView.</param>
		/// <param name="cmsMetamagic">ContextMenuStrip for the Metamagic Node.</param>
		public TreeNode CreateMetamagicTreeNode(Metamagic objMetamagic, TreeView treMetamagic, ContextMenuStrip cmsMetamagic)
		{
			TreeNode objNode = NewNode(objMetamagic.DisplayName, objMetamagic.InternalId, objMetamagic.Notes, cmsMetamagic);
			treMetamagic.Nodes.Add(objNode);
			return objNode;
		}

		/// <summary>
		/// Add a Lifestyle to the Lifestyle TreeView.
		/// </summary>
		/// <param name="objLifestyle">Lifestyle to add.</param>
		/// <param name="treLifestyles">Lifestyle TreeView.</param>
		/// <param name="cmsLifestyle">ContextMenuStrip for the Node of a standard Lifestyle.</param>
		/// <param name="cmsAdvancedLifestyle">ContextMenuStrip for the Node of an Advanced Lifestyle.</param>
		public TreeNode CreateLifestyleTreeNode(Lifestyle objLifestyle, TreeView treLifestyles, ContextMenuStrip cmsLifestyle, ContextMenuStrip cmsAdvancedLifestyle)
		{
			ContextMenuStrip cmsMenu = objLifestyle.Comforts != "" ? cmsAdvancedLifestyle : cmsLifestyle;
			return AddBelow(treLifestyles.Nodes[0], NewNode(objLifestyle.DisplayName, objLifestyle.InternalId, objLifestyle.Notes, cmsMenu));
		}

		private static TreeNode NewNode(string strText, string strTag, string strNotes, ContextMenuStrip cmsMenu, Color objWithoutNotes = default(Color))
		{
			TreeNode objNode = new TreeNode(strText) { Tag = strTag, ContextMenuStrip = cmsMenu };
			ShowNotes(objNode, strNotes, objWithoutNotes);
			return objNode;
		}

		private static TreeNode AddBelowCategory(TreeView treTree, string[] strCategories, string strCategory, TreeNode objNode)
		{
			int intCategory = Array.IndexOf(strCategories, strCategory);
			return intCategory < 0 ? objNode : AddBelow(treTree.Nodes[intCategory], objNode);
		}

		private static TreeNode AddBelow(TreeNode objParent, TreeNode objNode)
		{
			objParent.Nodes.Add(objNode);
			objParent.Expand();
			return objNode;
		}

		/// <summary>
		/// Add a piece of Gear and everything in it to the Node of the item that holds it.
		/// </summary>
		/// <param name="objGear">Gear to add.</param>
		/// <param name="objParentNode">Node of the item that holds the Gear.</param>
		/// <param name="cmsGear">ContextMenuStrip for the Gear Nodes.</param>
		private void CreateGearTreeNode(Gear objGear, TreeNode objParentNode, ContextMenuStrip cmsGear)
		{
			TreeNode objNode = AddBelow(objParentNode, NewNode(objGear.DisplayName, objGear.InternalId, objGear.Notes, cmsGear));
			BuildGearTree(objGear, objNode, cmsGear);
		}

		/// <summary>
		/// Add an Armor Mod to the Node of its Armor.
		/// </summary>
		/// <param name="objMod">Armor Mod to add.</param>
		/// <param name="objArmorNode">Node of the Armor.</param>
		/// <param name="cmsArmorMod">ContextMenuStrip for the Armor Mod Node.</param>
		public TreeNode CreateArmorModTreeNode(ArmorMod objMod, TreeNode objArmorNode, ContextMenuStrip cmsArmorMod)
		{
			return AddBelow(objArmorNode, NewNode(objMod.DisplayName, objMod.InternalId, objMod.Notes, cmsArmorMod));
		}

		/// <summary>
		/// Add a piece of Armor to the Armor TreeView.
		/// </summary>
		/// <param name="objArmor">Armor to add.</param>
		/// <param name="treArmor">Armor TreeView.</param>
		/// <param name="cmsArmor">ContextMenuStrip for the Armor Node.</param>
		/// <param name="cmsArmorMod">ContextMenuStrip for Armor Mod Nodes.</param>
		/// <param name="cmsArmorGear">ContextMenuStrip for Armor Gear Nodes.</param>
		public TreeNode CreateArmorTreeNode(Armor objArmor, TreeView treArmor, ContextMenuStrip cmsArmor, ContextMenuStrip cmsArmorMod, ContextMenuStrip cmsArmorGear)
		{
			TreeNode objNode = NewNode(objArmor.DisplayName, objArmor.InternalId, objArmor.Notes, cmsArmor);

			foreach (ArmorMod objMod in objArmor.ArmorMods)
				CreateArmorModTreeNode(objMod, objNode, cmsArmorMod);

			foreach (Gear objGear in objArmor.Gear)
				CreateGearTreeNode(objGear, objNode, cmsArmorGear);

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

			return AddBelow(objParent, objNode);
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
					BuildCyberwareTree(objCyberware, objChildNode, null, null);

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
		/// Add the Armor picked in a dialog and show it, or tell the user why not.
		/// </summary>
		/// <param name="objAdder">Adds the Armor to the character.</param>
		/// <param name="frmPickArmor">Dialog the user has closed.</param>
		/// <param name="treArmor">TreeView that holds the list of Armor.</param>
		/// <param name="cmsArmor">ContextMenuStrip for the Armor Node.</param>
		/// <param name="cmsArmorMod">ContextMenuStrip for Armor Mod Nodes.</param>
		/// <param name="cmsArmorGear">ContextMenuStrip for Armor Gear Nodes.</param>
		/// <param name="actAdded">Updates the form after the Armor was added.</param>
		/// <returns>Whether the user wants to pick another one.</returns>
		public bool AddArmor(EquipmentAdder objAdder, frmSelectArmor frmPickArmor, TreeView treArmor, ContextMenuStrip cmsArmor, ContextMenuStrip cmsArmorMod, ContextMenuStrip cmsArmorGear, Action actAdded)
		{
			if (frmPickArmor.DialogResult == DialogResult.Cancel)
				return false;

			EquipmentAddition<Armor> objAddition = objAdder.AddArmor(frmPickArmor.SelectedArmor, frmPickArmor.Markup, frmPickArmor.FreeCost);
			if (!ShowRefusal(objAddition.Refusal))
			{
				treArmor.SelectedNode = CreateArmorTreeNode(objAddition.Item, treArmor, cmsArmor, cmsArmorMod, cmsArmorGear);
				actAdded();
			}
			return AsksAgain(frmPickArmor.AddAgain, objAddition.Refusal);
		}

		/// <summary>
		/// Add the Armor Mod picked in a dialog to the selected Armor and show it, or tell the user why not.
		/// </summary>
		/// <param name="objAdder">Adds the Armor Mod to the character.</param>
		/// <param name="objArmor">The selected Armor.</param>
		/// <param name="frmPickArmorMod">Dialog the user has closed.</param>
		/// <param name="treArmor">TreeView that holds the list of Armor.</param>
		/// <param name="cmsArmorMod">ContextMenuStrip for the Armor Mod Node.</param>
		/// <param name="objWeaponsNode">Node to append the Nodes of new Weapons to.</param>
		/// <param name="cmsWeapon">ContextMenuStrip for the Weapon Nodes.</param>
		/// <param name="cmsWeaponMod">ContextMenuStrip for Weapon Mod Nodes.</param>
		/// <param name="cmsWeaponAccessory">ContextMenuStrip for Weapon Accessory Nodes.</param>
		/// <param name="cmsWeaponAccessoryGear">ContextMenuStrip for Weapon Accessory Gear Nodes.</param>
		/// <param name="actAdded">Updates the form after the Armor Mod was added.</param>
		/// <returns>Whether the user wants to pick another one.</returns>
		public bool AddArmorMod(EquipmentAdder objAdder, Armor objArmor, frmSelectArmorMod frmPickArmorMod, TreeView treArmor, ContextMenuStrip cmsArmorMod, TreeNode objWeaponsNode, ContextMenuStrip cmsWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear, Action actAdded)
		{
			if (frmPickArmorMod.DialogResult == DialogResult.Cancel)
				return false;

			EquipmentAddition<ArmorMod> objAddition = objAdder.AddArmorMod(objArmor, frmPickArmorMod.SelectedArmorMod, frmPickArmorMod.SelectedRating, frmPickArmorMod.Markup, frmPickArmorMod.FreeCost);
			if (!ShowRefusal(objAddition.Refusal))
			{
				treArmor.SelectedNode = CreateArmorModTreeNode(objAddition.Item, treArmor.SelectedNode, cmsArmorMod);
				ShowWeapons(objAddition.Weapons, objWeaponsNode, cmsWeapon, cmsWeaponMod, cmsWeaponAccessory, cmsWeaponAccessoryGear);
				actAdded();
			}
			return AsksAgain(frmPickArmorMod.AddAgain, objAddition.Refusal);
		}

		private static bool AsksAgain(bool blnAddAgain, AdditionRefusal enmRefusal)
		{
			return blnAddAgain && enmRefusal != AdditionRefusal.ChoiceCancelled;
		}

		/// <summary>
		/// Let the user pick plugins for the selected Cyberware, or tell them to select one.
		/// </summary>
		/// <param name="treCyberware">TreeView that holds the list of Cyberware.</param>
		/// <param name="funcPick">Adds a plugin to the selected Cyberware and returns whether the user wants another one.</param>
		public void PickPlugins(TreeView treCyberware, Func<bool> funcPick)
		{
			TreeNode objHolderNode = treCyberware.SelectedNode;
			Cyberware objHolder = SelectedCyberware(treCyberware);
			if (objHolder == null || objHolder.SourceType == Improvement.ImprovementSource.Bioware)
			{
				ShowRefusal(LanguageManager.Instance.GetString("Message_SelectCyberware"), LanguageManager.Instance.GetString("MessageTitle_SelectCyberware"));
				return;
			}

			while (funcPick())
				treCyberware.SelectedNode = objHolderNode;
		}

		/// <summary>
		/// Let the user pick a piece of Cyberware or Bioware and add it, inside the selected one if there is any.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the Cyberware to the character.</param>
		/// <param name="objSource">Whether to pick Cyberware or Bioware.</param>
		/// <param name="treCyberware">TreeView that holds the list of Cyberware.</param>
		/// <param name="cmsCyberware">ContextMenuStrip for Cyberware Nodes.</param>
		/// <param name="cmsBioware">ContextMenuStrip for Bioware Nodes.</param>
		/// <param name="cmsCyberwareGear">ContextMenuStrip for Gear Nodes.</param>
		/// <param name="objWeaponsNode">Node to append the Nodes of new Weapons to.</param>
		/// <param name="cmsWeapon">ContextMenuStrip for the Weapon Nodes.</param>
		/// <param name="cmsWeaponMod">ContextMenuStrip for Weapon Mod Nodes.</param>
		/// <param name="cmsWeaponAccessory">ContextMenuStrip for Weapon Accessory Nodes.</param>
		/// <param name="cmsWeaponAccessoryGear">ContextMenuStrip for Weapon Accessory Gear Nodes.</param>
		/// <param name="actAdded">Updates the form after the Cyberware was added.</param>
		/// <returns>Whether the user wants to pick another one.</returns>
		public bool PickCyberware(IWin32Window frmOwner, EquipmentAdder objAdder, Improvement.ImprovementSource objSource, TreeView treCyberware, ContextMenuStrip cmsCyberware, ContextMenuStrip cmsBioware, ContextMenuStrip cmsCyberwareGear, TreeNode objWeaponsNode, ContextMenuStrip cmsWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear, Action actAdded)
		{
			Cyberware objHolder = SelectedCyberware(treCyberware);
			if (objHolder != null && ShowRefusal(objAdder.RefusalForPlugin(objHolder)))
				return false;

			frmSelectCyberware frmPickCyberware = new frmSelectCyberware(_objCharacter, _objCharacter.Created);
			SetPriceMultipliers(frmPickCyberware, objSource);
			if (objHolder != null)
				LimitToPlugins(frmPickCyberware, objHolder);
			frmPickCyberware.ShowDialog(frmOwner);
			if (frmPickCyberware.DialogResult == DialogResult.Cancel)
				return false;

			EquipmentAddition<Cyberware> objAddition = objAdder.AddCyberware(frmPickCyberware.SelectedCyberware, objSource, frmPickCyberware.SelectedGrade, frmPickCyberware.SelectedRating, frmPickCyberware.FreeCost, frmPickCyberware.ForceTransgenic, frmPickCyberware.SelectedESSDiscount, objHolder);
			if (!ShowRefusal(objAddition.Refusal))
			{
				TreeNode objNode = objHolder == null
					? ShowCyberware(objAddition.Item, treCyberware, cmsCyberware, cmsBioware, cmsCyberwareGear)
					: ShowCyberware(objAddition.Item, treCyberware.SelectedNode, cmsCyberware, cmsBioware, cmsCyberwareGear);
				ShowWeapons(objAddition.Weapons, objWeaponsNode, cmsWeapon, cmsWeaponMod, cmsWeaponAccessory, cmsWeaponAccessoryGear);
				SortTree(treCyberware);
				treCyberware.SelectedNode = objNode;
				actAdded();
			}
			return AsksAgain(frmPickCyberware.AddAgain, objAddition.Refusal);
		}

		private Cyberware SelectedCyberware(TreeView treCyberware)
		{
			TreeNode objNode = treCyberware.SelectedNode;
			return objNode == null || objNode.Level == 0 ? null : FindCyberware(objNode.Tag.ToString(), _objCharacter.Cyberware);
		}

		private void SetPriceMultipliers(frmSelectCyberware frmPickCyberware, Improvement.ImprovementSource objSource)
		{
			ImprovementManager objImprovementManager = new ImprovementManager(_objCharacter);
			if (objSource != Improvement.ImprovementSource.Bioware)
			{
				frmPickCyberware.CharacterESSMultiplier = objImprovementManager.MultiplierOf(Improvement.ImprovementType.CyberwareEssCost);
				return;
			}

			frmPickCyberware.WindowMode = frmSelectCyberware.Mode.Bioware;
			frmPickCyberware.CharacterESSMultiplier = objImprovementManager.MultiplierOf(Improvement.ImprovementType.BiowareEssCost);
			frmPickCyberware.BasicBiowareESSMultiplier = objImprovementManager.MultiplierOf(Improvement.ImprovementType.BasicBiowareEssCost);
			frmPickCyberware.GenetechCostMultiplier = objImprovementManager.MultiplierOf(Improvement.ImprovementType.GenetechCostMultiplier);
			frmPickCyberware.TransgenicsBiowareCostMultiplier = objImprovementManager.MultiplierOf(Improvement.ImprovementType.TransgenicsBiowareCost);
		}

		private static void LimitToPlugins(frmSelectCyberware frmPickCyberware, Cyberware objHolder)
		{
			LimitTo(frmPickCyberware, objHolder.Grade.Name, objHolder.AllowModularPlugins);
			// Brackets: it takes up Capacity instead of granting it.
			if (objHolder.Capacity.Contains("["))
				return;

			frmPickCyberware.ShowOnlySubsystems = true;
			frmPickCyberware.Subsystems = objHolder.Subsytems;
			frmPickCyberware.MaximumCapacity = objHolder.CapacityRemaining;
		}

		private static void LimitTo(frmSelectCyberware frmPickCyberware, string strGrade, bool blnModularPlugins)
		{
			frmPickCyberware.SetGrade = strGrade;
			frmPickCyberware.LockGrade();
			frmPickCyberware.AllowModularPlugins = blnModularPlugins;
		}

		/// <summary>
		/// Let the user pick a piece of Cyberware for the selected Vehicle Mod and add it.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the Cyberware to the Vehicle Mod.</param>
		/// <param name="treVehicles">TreeView that holds the list of Vehicles.</param>
		/// <param name="cmsVehicleWeapon">ContextMenuStrip for the Weapon Nodes.</param>
		/// <param name="cmsVehicleWeaponMod">ContextMenuStrip for Weapon Mod Nodes.</param>
		/// <param name="cmsVehicleWeaponAccessory">ContextMenuStrip for Weapon Accessory Nodes.</param>
		/// <param name="cmsVehicleWeaponAccessoryGear">ContextMenuStrip for Weapon Accessory Gear Nodes.</param>
		/// <param name="actAdded">Updates the form after the Cyberware was added.</param>
		/// <returns>Whether the user wants to pick another one.</returns>
		public bool PickVehicleCyberware(IWin32Window frmOwner, EquipmentAdder objAdder, TreeView treVehicles, ContextMenuStrip cmsVehicleWeapon, ContextMenuStrip cmsVehicleWeaponMod, ContextMenuStrip cmsVehicleWeaponAccessory, ContextMenuStrip cmsVehicleWeaponAccessoryGear, Action actAdded)
		{
			TreeNode objModNode = treVehicles.SelectedNode;
			Vehicle objVehicle;
			VehicleMod objMod = FindVehicleMod(objModNode.Tag.ToString(), _objCharacter.Vehicles, out objVehicle);
			if (objMod == null || !objMod.AllowCyberware)
			{
				ShowRefusal(LanguageManager.Instance.GetString("Message_VehicleCyberwarePlugin"), LanguageManager.Instance.GetString("MessageTitle_NoCyberware"));
				return false;
			}

			frmSelectCyberware frmPickCyberware = new frmSelectCyberware(_objCharacter);
			LimitTo(frmPickCyberware, "Standard", objMod.AllowModularPlugins);
			frmPickCyberware.ShowOnlySubsystems = true;
			frmPickCyberware.Subsystems = objMod.Subsystems;
			frmPickCyberware.ShowDialog(frmOwner);
			if (frmPickCyberware.DialogResult == DialogResult.Cancel)
				return false;

			EquipmentAddition<Cyberware> objAddition = objAdder.AddVehicleCyberware(frmPickCyberware.SelectedCyberware, frmPickCyberware.SelectedGrade, frmPickCyberware.SelectedRating, frmPickCyberware.FreeCost, objMod, objVehicle);
			if (!ShowRefusal(objAddition.Refusal))
			{
				BuildCyberwareTree(objAddition.Item, objModNode, null, null);
				ShowWeapons(objAddition.Weapons, objModNode.Parent, cmsVehicleWeapon, cmsVehicleWeaponMod, cmsVehicleWeaponAccessory, cmsVehicleWeaponAccessoryGear);
				actAdded();
			}
			return AsksAgain(frmPickCyberware.AddAgain, objAddition.Refusal);
		}

		/// <summary>
		/// Add a Cyberware or Bioware Suite to the character and show its pieces.
		/// </summary>
		/// <param name="objAdder">Adds the Suite to the character.</param>
		/// <param name="strSuite">Name in the data.</param>
		/// <param name="objSource">Whether it is a Cyberware or a Bioware Suite.</param>
		/// <param name="treCyberware">TreeView that holds the list of Cyberware.</param>
		/// <param name="cmsCyberware">ContextMenuStrip for Cyberware Nodes.</param>
		/// <param name="cmsBioware">ContextMenuStrip for Bioware Nodes.</param>
		/// <param name="cmsCyberwareGear">ContextMenuStrip for Gear Nodes.</param>
		/// <param name="objWeaponsNode">Node to append the Weapon Nodes to.</param>
		/// <param name="cmsWeapon">ContextMenuStrip for the Weapon Nodes.</param>
		/// <param name="cmsWeaponMod">ContextMenuStrip for Weapon Mod Nodes.</param>
		/// <param name="cmsWeaponAccessory">ContextMenuStrip for Weapon Accessory Nodes.</param>
		/// <param name="cmsWeaponAccessoryGear">ContextMenuStrip for Weapon Accessory Gear Nodes.</param>
		/// <returns>The pieces of the Suite.</returns>
		public IReadOnlyList<Cyberware> AddSuite(EquipmentAdder objAdder, string strSuite, Improvement.ImprovementSource objSource, TreeView treCyberware, ContextMenuStrip cmsCyberware, ContextMenuStrip cmsBioware, ContextMenuStrip cmsCyberwareGear, TreeNode objWeaponsNode, ContextMenuStrip cmsWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear)
		{
			List<Weapon> lstWeapons = new List<Weapon>();
			IReadOnlyList<Cyberware> lstPieces = objAdder.AddSuite(strSuite, objSource, lstWeapons);
			foreach (Cyberware objPiece in lstPieces)
				ShowCyberware(objPiece, treCyberware, cmsCyberware, cmsBioware, cmsCyberwareGear);
			ShowWeapons(lstWeapons, objWeaponsNode, cmsWeapon, cmsWeaponMod, cmsWeaponAccessory, cmsWeaponAccessoryGear);
			return lstPieces;
		}

		/// <summary>
		/// Show a piece of Cyberware or Bioware that is not inside another one.
		/// </summary>
		/// <param name="objCyberware">Cyberware to show.</param>
		/// <param name="treCyberware">TreeView that holds the list of Cyberware.</param>
		/// <param name="cmsCyberware">ContextMenuStrip for Cyberware Nodes.</param>
		/// <param name="cmsBioware">ContextMenuStrip for Bioware Nodes.</param>
		/// <param name="cmsCyberwareGear">ContextMenuStrip for Gear Nodes.</param>
		public TreeNode ShowCyberware(Cyberware objCyberware, TreeView treCyberware, ContextMenuStrip cmsCyberware, ContextMenuStrip cmsBioware, ContextMenuStrip cmsCyberwareGear)
		{
			TreeNode objRoot = treCyberware.Nodes[objCyberware.SourceType == Improvement.ImprovementSource.Bioware ? 1 : 0];
			return ShowCyberware(objCyberware, objRoot, cmsCyberware, cmsBioware, cmsCyberwareGear);
		}

		private TreeNode ShowCyberware(Cyberware objCyberware, TreeNode objParentNode, ContextMenuStrip cmsCyberware, ContextMenuStrip cmsBioware, ContextMenuStrip cmsCyberwareGear)
		{
			ContextMenuStrip cmsMenu = objCyberware.SourceType == Improvement.ImprovementSource.Bioware ? cmsBioware : cmsCyberware;
			return BuildCyberwareTree(objCyberware, objParentNode, cmsMenu, cmsCyberwareGear);
		}

		/// <summary>
		/// Give the character the Weapons that came with an item, and show them.
		/// </summary>
		/// <param name="lstWeapons">Weapons the item created.</param>
		/// <param name="objWeaponsNode">Node to append the Weapon Nodes to.</param>
		/// <param name="cmsWeapon">ContextMenuStrip for the Weapon Nodes.</param>
		/// <param name="cmsWeaponMod">ContextMenuStrip for Weapon Mod Nodes.</param>
		/// <param name="cmsWeaponAccessory">ContextMenuStrip for Weapon Accessory Nodes.</param>
		/// <param name="cmsWeaponAccessoryGear">ContextMenuStrip for Weapon Accessory Gear Nodes.</param>
		public void AddWeapons(IReadOnlyCollection<Weapon> lstWeapons, TreeNode objWeaponsNode, ContextMenuStrip cmsWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear)
		{
			_objCharacter.Weapons.AddRange(lstWeapons);
			ShowWeapons(lstWeapons, objWeaponsNode, cmsWeapon, cmsWeaponMod, cmsWeaponAccessory, cmsWeaponAccessoryGear);
		}

		/// <summary>
		/// Show the Weapons the character got with an item.
		/// </summary>
		/// <param name="lstWeapons">Weapons to show.</param>
		/// <param name="objWeaponsNode">Node to append the Weapon Nodes to.</param>
		/// <param name="cmsWeapon">ContextMenuStrip for the Weapon Nodes.</param>
		/// <param name="cmsWeaponMod">ContextMenuStrip for Weapon Mod Nodes.</param>
		/// <param name="cmsWeaponAccessory">ContextMenuStrip for Weapon Accessory Nodes.</param>
		/// <param name="cmsWeaponAccessoryGear">ContextMenuStrip for Weapon Accessory Gear Nodes.</param>
		public void ShowWeapons(IEnumerable<Weapon> lstWeapons, TreeNode objWeaponsNode, ContextMenuStrip cmsWeapon, ContextMenuStrip cmsWeaponMod, ContextMenuStrip cmsWeaponAccessory, ContextMenuStrip cmsWeaponAccessoryGear)
		{
			foreach (Weapon objWeapon in lstWeapons)
				CreateWeaponTreeNode(objWeapon, objWeaponsNode, cmsWeapon, cmsWeaponMod, cmsWeaponAccessory, cmsWeaponAccessoryGear);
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
