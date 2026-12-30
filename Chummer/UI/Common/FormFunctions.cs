using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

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
			switch (enmRefusal)
			{
				case AdditionRefusal.CapacityReached:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CapacityReached"), LanguageManager.Instance.GetString("MessageTitle_CapacityReached"));
					break;
				case AdditionRefusal.NotEnoughNuyen:
					ShowRefusal(LanguageManager.Instance.GetString("Message_NotEnoughNuyen"), LanguageManager.Instance.GetString("MessageTitle_NotEnoughNuyen"));
					break;
				case AdditionRefusal.NoAccessoryOnCyberweapon:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CyberweaponNoAccessory"), LanguageManager.Instance.GetString("MessageTitle_CyberweaponNoAccessory"));
					break;
				case AdditionRefusal.NoUnderbarrelOnCyberweapon:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CyberwareUnderbarrel"), LanguageManager.Instance.GetString("MessageTitle_WeaponUnderbarrel"));
					break;
				case AdditionRefusal.WeaponTakesNoAccessory:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotModifyWeapon"), LanguageManager.Instance.GetString("MessageTitle_CannotModifyWeapon"));
					break;
				case AdditionRefusal.WeaponTakesNoMod:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotModifyWeaponMod"), LanguageManager.Instance.GetString("MessageTitle_CannotModifyWeapon"));
					break;
				case AdditionRefusal.NoWeaponMount:
					ShowRefusal(LanguageManager.Instance.GetString("Message_CannotAddWeapon"), LanguageManager.Instance.GetString("MessageTitle_CannotAddWeapon"));
					break;
			}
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
		/// Create what the user picked in the dialog for Gear. Null if the user cancelled a choice it needs.
		/// </summary>
		/// <param name="frmPickGear">Dialog that was accepted.</param>
		/// <param name="lstWeapons">Takes the Weapons that the Gear brings along.</param>
		/// <param name="blnAddImprovements">Whether the character gets the bonuses.</param>
		/// <param name="blnMayBeInherent">Whether the box for the Inherent Programs of an A.I. counts.</param>
		/// <param name="strForceValue">Answer to the question for a choice.</param>
		/// <param name="blnFreeHasNoPrice">Whether Gear marked as free loses its price.</param>
		public Gear CreatePickedGear(frmSelectGear frmPickGear, List<Weapon> lstWeapons, bool blnAddImprovements = true, bool blnMayBeInherent = true, string strForceValue = "", bool blnFreeHasNoPrice = true)
		{
			XmlNode objXmlGear = XmlManager.Instance.Load("gear.xml").SelectSingleNode("/chummer/gears/gear[name = \"" + frmPickGear.SelectedGear + "\" and category = \"" + frmPickGear.SelectedCategory + "\"]");
			Gear objGear = Gear.CreateByCategory(objXmlGear, _objCharacter, frmPickGear.SelectedRating, lstWeapons, strForceValue, frmPickGear.Hacked, blnMayBeInherent && frmPickGear.InherentProgram, blnAddImprovements, true, frmPickGear.Aerodynamic);
			if (objGear.InternalId == Guid.Empty.ToString())
				return null;

			objGear.Quantity = frmPickGear.SelectedQty;
			objGear.ApplyPurchaseDiscounts(frmPickGear.DoItYourself, frmPickGear.Hacked);
			if (blnFreeHasNoPrice && frmPickGear.FreeCost)
				objGear.MakeFree();
			return objGear;
		}

		/// <summary>
		/// Add a piece of Gear to the selected Gear, or to the character if none is selected.
		/// </summary>
		/// <param name="objGear">Gear to add.</param>
		/// <param name="objSelectedGear">Gear of the selected Node.</param>
		/// <param name="treGear">Tree of the character's Gear.</param>
		/// <param name="cmsGear">ContextMenuStrip for the Gear Nodes.</param>
		/// <returns>The new Node.</returns>
		public TreeNode AddToSelectedGear(Gear objGear, Gear objSelectedGear, TreeView treGear, ContextMenuStrip cmsGear)
		{
			bool blnPlugin = treGear.SelectedNode?.Level > 0;
			(blnPlugin ? objSelectedGear.Children : _objCharacter.Gear).Add(objGear);
			return CreateGearTreeNode(objGear, blnPlugin ? treGear.SelectedNode : treGear.Nodes[0], cmsGear);
		}

		/// <summary>
		/// Add a piece of Gear and everything in it to the Node of the item that holds it.
		/// </summary>
		/// <param name="objGear">Gear to add.</param>
		/// <param name="objParentNode">Node of the item that holds the Gear.</param>
		/// <param name="cmsGear">ContextMenuStrip for the Gear Nodes.</param>
		/// <returns>The new Node.</returns>
		public TreeNode CreateGearTreeNode(Gear objGear, TreeNode objParentNode, ContextMenuStrip cmsGear)
		{
			TreeNode objNode = AddBelow(objParentNode, NewNode(objGear.DisplayName, objGear.InternalId, objGear.Notes, cmsGear));
			BuildGearTree(objGear, objNode, cmsGear);
			return objNode;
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
		/// Add a Vehicle and everything in it to the Vehicle list.
		/// </summary>
		/// <param name="objVehicle">Vehicle to add.</param>
		/// <param name="objVehicleTree">Vehicle list to append the Node to.</param>
		public TreeNode CreateVehicleTreeNode(Vehicle objVehicle, FormVehicleTree objVehicleTree)
		{
			TreeNode objNode = NewNode(objVehicle.DisplayName, objVehicle.InternalId, objVehicle.Notes, objVehicleTree.VehicleMenu);

			foreach (string strLocation in objVehicle.Locations)
				objNode.Nodes.Add(NewNode(strLocation, strLocation, "", objVehicleTree.LocationMenu));

			foreach (VehicleMod objMod in objVehicle.Mods)
				CreateVehicleModTreeNode(objMod, objNode, objVehicleTree);

			// Vehicle Weapons (not attached to a mount).
			ShowWeapons(objVehicle.Weapons, objNode, objVehicleTree.WeaponMenus);

			foreach (Gear objGear in objVehicle.Gear)
			{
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

				CreateGearTreeNode(objGear, objParent, objVehicleTree.GearMenu);
			}

			return AddBelow(objVehicleTree.Root, objNode);
		}

		/// <summary>
		/// Add a Vehicle Mod and everything in it to the Node of its Vehicle.
		/// </summary>
		/// <param name="objMod">Vehicle Mod to add.</param>
		/// <param name="objVehicleNode">Node of the Vehicle.</param>
		/// <param name="objVehicleTree">Vehicle list with the menus of the Nodes.</param>
		public TreeNode CreateVehicleModTreeNode(VehicleMod objMod, TreeNode objVehicleNode, FormVehicleTree objVehicleTree)
		{
			TreeNode objNode = AddBelow(objVehicleNode, NewNode(objMod.DisplayName, objMod.InternalId, objMod.Notes, objVehicleTree.VehicleMenu, objMod.IncludedInVehicle ? SystemColors.GrayText : Color.Empty));

			foreach (Cyberware objCyberware in objMod.Cyberware)
				BuildCyberwareTree(objCyberware, objNode, null, null);

			ShowWeapons(objMod.Weapons, objNode, objVehicleTree.WeaponMenus);
			return objNode;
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

			return ShowAddition(objAdder.AddArmor(frmPickArmor.SelectedArmor, frmPickArmor.Markup, frmPickArmor.FreeCost), frmPickArmor.AddAgain, objAddition =>
			{
				treArmor.SelectedNode = CreateArmorTreeNode(objAddition.Item, treArmor, cmsArmor, cmsArmorMod, cmsArmorGear);
				actAdded();
			});
		}

		/// <summary>
		/// Add the Armor Mod picked in a dialog to the selected Armor and show it, or tell the user why not.
		/// </summary>
		/// <param name="objAdder">Adds the Armor Mod to the character.</param>
		/// <param name="objArmor">The selected Armor.</param>
		/// <param name="frmPickArmorMod">Dialog the user has closed.</param>
		/// <param name="treArmor">TreeView that holds the list of Armor.</param>
		/// <param name="cmsArmorMod">ContextMenuStrip for the Armor Mod Node.</param>
		/// <param name="objWeaponTree">Weapon list to append the Nodes of new Weapons to.</param>
		/// <param name="actAdded">Updates the form after the Armor Mod was added.</param>
		/// <returns>Whether the user wants to pick another one.</returns>
		public bool AddArmorMod(EquipmentAdder objAdder, Armor objArmor, frmSelectArmorMod frmPickArmorMod, TreeView treArmor, ContextMenuStrip cmsArmorMod, FormWeaponTree objWeaponTree, Action actAdded)
		{
			if (frmPickArmorMod.DialogResult == DialogResult.Cancel)
				return false;

			return ShowAddition(objAdder.AddArmorMod(objArmor, frmPickArmorMod.SelectedArmorMod, frmPickArmorMod.SelectedRating, frmPickArmorMod.Markup, frmPickArmorMod.FreeCost), frmPickArmorMod.AddAgain, objAddition =>
			{
				treArmor.SelectedNode = CreateArmorModTreeNode(objAddition.Item, treArmor.SelectedNode, cmsArmorMod);
				ShowWeapons(objAddition.Weapons, objWeaponTree);
				actAdded();
			});
		}

		// - shows the item, or tells the user why it was refused
		// - returns whether they want to pick another one
		private bool ShowAddition<T>(EquipmentAddition<T> objAddition, bool blnAddAgain, Action<EquipmentAddition<T>> actShow) where T : CatalogEntity
		{
			if (!ShowRefusal(objAddition.Refusal))
				actShow(objAddition);
			return blnAddAgain && objAddition.Refusal != AdditionRefusal.ChoiceCancelled;
		}

		// The dialog returns whether the user wants another one.
		private static void PickWhileWanted(Func<bool> funcPickOne)
		{
			while (funcPickOne())
			{
			}
		}

		/// <summary>
		/// Let the user pick Weapons for the character.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the Weapons to the character.</param>
		/// <param name="objWeaponTree">Weapon list to append the Nodes to.</param>
		/// <param name="actAdded">Updates the form after a Weapon was added.</param>
		public void PickWeapons(IWin32Window frmOwner, EquipmentAdder objAdder, FormWeaponTree objWeaponTree, Action actAdded)
		{
			PickWeapons(frmOwner, objAdder.AddWeapon, objWeapon =>
			{
				objWeaponTree.SelectedNode = CreateWeaponTreeNode(objWeapon, objWeaponTree);
				actAdded();
			});
		}

		/// <summary>
		/// Let the user pick Vehicles for the character.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the Vehicles to the character.</param>
		/// <param name="objVehicleTree">Vehicle list to append the Nodes to.</param>
		/// <param name="actAdded">Updates the form after a Vehicle was added.</param>
		public void PickVehicles(IWin32Window frmOwner, EquipmentAdder objAdder, FormVehicleTree objVehicleTree, Action actAdded)
		{
			PickWhileWanted(() =>
			{
				frmSelectVehicle frmPickVehicle = new frmSelectVehicle(_objCharacter, _objCharacter.Created);
				if (frmPickVehicle.ShowDialog(frmOwner) == DialogResult.Cancel)
					return false;

				EquipmentAddition<Vehicle> objAdded = frmPickVehicle.UsedVehicle
					? objAdder.AddUsedVehicle(frmPickVehicle.SelectedVehicle, frmPickVehicle.UsedAvail, frmPickVehicle.UsedCost, frmPickVehicle.Markup, frmPickVehicle.FreeCost)
					: objAdder.AddVehicle(frmPickVehicle.SelectedVehicle, frmPickVehicle.Markup, frmPickVehicle.FreeCost);
				return ShowAddition(objAdded, frmPickVehicle.AddAgain, objAddition =>
				{
					objVehicleTree.SelectedNode = CreateVehicleTreeNode(objAddition.Item, objVehicleTree);
					actAdded();
				});
			});
		}

		/// <summary>
		/// Let the user pick mods for the Vehicle that the selected item belongs to, or tell them to select one.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the mods to the Vehicle.</param>
		/// <param name="objVehicleTree">Vehicle list that holds the Vehicle.</param>
		/// <param name="actAdded">Updates the form after a mod was added.</param>
		public void PickVehicleMods(IWin32Window frmOwner, EquipmentAdder objAdder, FormVehicleTree objVehicleTree, Action actAdded)
		{
			Vehicle objVehicle = SelectVehicleOfPart(objVehicleTree);
			if (objVehicle == null)
			{
				ShowRefusal(LanguageManager.Instance.GetString("Message_SelectVehicle"), LanguageManager.Instance.GetString("MessageTitle_SelectVehicle"));
				return;
			}

			TreeNode objVehicleNode = objVehicleTree.SelectedNode;
			PickWhileWanted(() =>
			{
				frmSelectVehicleMod frmPickMod = new frmSelectVehicleMod(_objCharacter, _objCharacter.Created)
				{
					VehicleCost = Convert.ToInt32(objVehicle.Cost),
					Body = objVehicle.Body,
					Speed = objVehicle.Speed,
					AccelRunning = objVehicle.AccelRunning,
					AccelWalking = objVehicle.AccelWalking,
					DeviceRating = objVehicle.DeviceRating,
					HasModularElectronics = objVehicle.HasModularElectronics(),
				};
				if (frmPickMod.ShowDialog(frmOwner) == DialogResult.Cancel)
					return false;

				return ShowAddition(objAdder.AddVehicleMod(frmPickMod.SelectedMod, frmPickMod.SelectedRating, frmPickMod.Markup, frmPickMod.FreeCost, objVehicle), frmPickMod.AddAgain, objAddition =>
				{
					CreateVehicleModTreeNode(objAddition.Item, objVehicleNode, objVehicleTree);
					ShowSensor(objAddition.ChangedSensor, objVehicleNode.TreeView);
					actAdded();
				});
			});
		}

		// Null if no Vehicle or part of one is selected.
		private Vehicle SelectVehicleOfPart(FormVehicleTree objVehicleTree)
		{
			TreeNode objNode = objVehicleTree.SelectedNode;
			while (objNode?.Level > 1)
				objNode = objNode.Parent;
			objVehicleTree.SelectedNode = objNode;
			return FindVehicle(objNode?.Tag.ToString(), _objCharacter.Vehicles);
		}

		/// <summary>
		/// Delete what is selected in the Vehicle list, if the user confirms it. An outdated Vehicle gets a retrofit.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objRemover">Removes the item from the character.</param>
		/// <param name="objAdder">Retrofits the Vehicle.</param>
		/// <param name="objVehicleTree">Vehicle list that holds the item.</param>
		/// <returns>Whether anything changed.</returns>
		public bool DeleteFromVehicles(IWin32Window frmOwner, EquipmentRemover objRemover, EquipmentAdder objAdder, FormVehicleTree objVehicleTree)
		{
			TreeNode objNode = objVehicleTree.SelectedNode;
			if (objNode == null || objNode.Level == 0)
				return false;

			string strId = objNode.Tag.ToString();
			if (ShowRefusal(objRemover.RefusalFor(strId)))
				return false;

			// Anything else has an InternalId for its Tag. After a renaming, only the text is right.
			Vehicle objVehicle = FindVehicle(objNode.Parent.Tag.ToString(), _objCharacter.Vehicles);
			if (objVehicle != null && !Guid.TryParse(strId, out _))
			{
				if (!ConfirmDelete(LanguageManager.Instance.GetString("Message_DeleteVehicleLocation")))
					return false;

				objRemover.RemoveVehicleLocation(objNode.Text, objVehicle);
				DissolveLocation(objNode, objNode.Parent);
				return true;
			}

			if (!ConfirmDelete(LanguageManager.Instance.GetString("Message_DeleteVehicle")))
				return false;

			VehicleMod objMod = FindVehicleMod(strId, _objCharacter.Vehicles, out objVehicle);
			return objMod != null && objAdder.NeedsRetrofit(objMod)
				? PickRetrofit(frmOwner, objAdder, objMod, objVehicle, objVehicleTree)
				: ShowRemoval(objRemover.RemoveVehicle(strId), objNode.TreeView, objNode.TreeView);
		}

		private bool PickRetrofit(IWin32Window frmOwner, EquipmentAdder objAdder, VehicleMod objMod, Vehicle objVehicle, FormVehicleTree objVehicleTree)
		{
			frmSelectNumber frmPickPercent = new frmSelectNumber
			{
				Minimum = 0,
				Maximum = 1000,
				Description = LanguageManager.Instance.GetString("String_Retrofit"),
			};
			if (frmPickPercent.ShowDialog(frmOwner) == DialogResult.Cancel)
				return false;

			EquipmentAddition<VehicleMod> objRetrofit = objAdder.Retrofit(objMod, objVehicle, frmPickPercent.SelectedValue);
			if (ShowRefusal(objRetrofit.Refusal))
				return false;

			TreeNode objNode = objVehicleTree.SelectedNode;
			CreateVehicleModTreeNode(objRetrofit.Item, objNode.Parent, objVehicleTree);
			objNode.Remove();
			return true;
		}

		/// <summary>
		/// Let the user pick Weapons for the selected mount of a Vehicle.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the Weapons to the Vehicle Mod.</param>
		/// <param name="objVehicleTree">Vehicle list that holds the Vehicle Mod.</param>
		/// <param name="actAdded">Updates the form after a Weapon was added.</param>
		public void PickVehicleWeapons(IWin32Window frmOwner, EquipmentAdder objAdder, FormVehicleTree objVehicleTree, Action actAdded)
		{
			TreeNode objModNode = objVehicleTree.SelectedNode;
			VehicleMod objMod = FindVehicleMod(objModNode?.Tag.ToString(), _objCharacter.Vehicles, out _);
			if (ShowRefusal(objMod == null ? AdditionRefusal.NoWeaponMount : objAdder.RefusalForWeapon(objMod)))
				return;

			PickWeapons(frmOwner, (strName, intMarkup, blnFree) => objAdder.AddVehicleWeapon(strName, intMarkup, blnFree, objMod), objWeapon =>
			{
				CreateWeaponTreeNode(objWeapon, objModNode, objVehicleTree.WeaponMenus);
				actAdded();
			});
		}

		private void PickWeapons(IWin32Window frmOwner, Func<string, int, bool, EquipmentAddition<Weapon>> funcAdd, Action<Weapon> actShow)
		{
			PickWhileWanted(() =>
			{
				frmSelectWeapon frmPickWeapon = new frmSelectWeapon(_objCharacter, _objCharacter.Created);
				if (frmPickWeapon.ShowDialog(frmOwner) == DialogResult.Cancel)
					return false;

				return ShowAddition(funcAdd(frmPickWeapon.SelectedWeapon, frmPickWeapon.Markup, frmPickWeapon.FreeCost), frmPickWeapon.AddAgain,
					objAddition => actShow(objAddition.Item));
			});
		}

		/// <summary>
		/// The Weapon selected in the Weapon list.
		/// </summary>
		public WeaponHolder SelectedWeapon(FormWeaponTree objWeaponTree)
		{
			TreeNode objNode = objWeaponTree.SelectedNode;
			return new WeaponHolder(FindWeapon(objNode?.Tag.ToString(), _objCharacter.Weapons), objNode, objWeaponTree.Menus, false);
		}

		/// <summary>
		/// Select the carried Weapon that the selected part belongs to.
		/// </summary>
		public WeaponHolder SelectWeaponOfPart(FormWeaponTree objWeaponTree)
		{
			objWeaponTree.SelectedNode = NodeOfCarriedWeapon(objWeaponTree.SelectedNode, strGuid => FindWeapon(strGuid, _objCharacter.Weapons));
			return SelectedWeapon(objWeaponTree);
		}

		/// <summary>
		/// Select the Weapon in the Vehicle list that the selected part belongs to.
		/// </summary>
		public WeaponHolder SelectWeaponOfPart(FormVehicleTree objVehicleTree)
		{
			objVehicleTree.SelectedNode = NodeOfCarriedWeapon(objVehicleTree.SelectedNode, strGuid => FindVehicleWeapon(strGuid, _objCharacter.Vehicles, out _));
			return SelectedWeapon(objVehicleTree);
		}

		// The outermost Weapon above the Node: an Underbarrel Weapon is only a part of it.
		private static TreeNode NodeOfCarriedWeapon(TreeNode objSelected, Func<string, Weapon> funcFind)
		{
			TreeNode objCarried = objSelected;
			for (TreeNode objNode = objSelected; objNode != null; objNode = objNode.Parent)
			{
				if (funcFind(objNode.Tag.ToString()) != null)
					objCarried = objNode;
			}
			return objCarried;
		}

		/// <summary>
		/// The Weapon selected in the Vehicle list.
		/// </summary>
		public WeaponHolder SelectedWeapon(FormVehicleTree objVehicleTree)
		{
			TreeNode objNode = objVehicleTree.SelectedNode;
			return new WeaponHolder(FindVehicleWeapon(objNode?.Tag.ToString(), _objCharacter.Vehicles, out _), objNode, objVehicleTree.WeaponMenus, true);
		}

		// Tells the user if no Weapon is selected, or why it takes no such part.
		private bool CanTakePart(WeaponHolder objHolder, string strNoWeapon, string strNoVehicleWeapon, string strNoVehicleWeaponTitle, Func<Weapon, AdditionRefusal> funcRefusal)
		{
			if (objHolder.Weapon != null)
				return !ShowRefusal(funcRefusal(objHolder.Weapon));

			if (objHolder.OnVehicle)
				ShowRefusal(strNoVehicleWeapon, strNoVehicleWeaponTitle);
			else
				ShowRefusal(strNoWeapon, LanguageManager.Instance.GetString("MessageTitle_SelectWeapon"));
			return false;
		}

		/// <summary>
		/// Let the user pick Underbarrel Weapons for a Weapon, or tell them to select one.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the Weapons to the holder.</param>
		/// <param name="objHolder">The selected Weapon.</param>
		/// <param name="actAdded">Updates the form after a Weapon was added.</param>
		public void PickUnderbarrelWeapons(IWin32Window frmOwner, EquipmentAdder objAdder, WeaponHolder objHolder, Action actAdded)
		{
			if (!CanTakePart(objHolder, LanguageManager.Instance.GetString("Message_SelectWeaponUnderbarrel"),
				LanguageManager.Instance.GetString("Message_VehicleWeaponUnderbarrel"), LanguageManager.Instance.GetString("MessageTitle_VehicleWeaponUnderbarrel"),
				objSelected => objAdder.RefusalForUnderbarrel(objSelected, objHolder.OnVehicle)))
				return;

			PickWeapons(frmOwner, (strName, intMarkup, blnFree) => objAdder.AddUnderbarrelWeapon(strName, intMarkup, blnFree, objHolder.Weapon, objHolder.OnVehicle), objWeapon =>
			{
				TreeNode objNode = CreateWeaponTreeNode(objWeapon, objHolder.Node, objHolder.Menus);
				if (!objHolder.OnVehicle)
					objNode.TreeView.SelectedNode = objNode;
				actAdded();
			});
		}

		/// <summary>
		/// Let the user pick Accessories for a Weapon, or tell them to select one.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the Accessories to the Weapon.</param>
		/// <param name="objHolder">The selected Weapon.</param>
		/// <param name="actAdded">Updates the form after an Accessory was added.</param>
		public void PickWeaponAccessories(IWin32Window frmOwner, EquipmentAdder objAdder, WeaponHolder objHolder, Action actAdded)
		{
			Weapon objWeapon = objHolder.Weapon;
			if (!CanTakePart(objHolder, LanguageManager.Instance.GetString("Message_SelectWeaponAccessory"),
				LanguageManager.Instance.GetString("Message_VehicleWeaponAccessories"), LanguageManager.Instance.GetString("MessageTitle_VehicleWeaponAccessories"),
				objSelected => objAdder.RefusalForAccessory(objSelected, objHolder.OnVehicle)))
				return;

			PickWhileWanted(() =>
			{
				frmSelectWeaponAccessory frmPickAccessory = new frmSelectWeaponAccessory(_objCharacter, _objCharacter.Created)
				{
					AllowedMounts = string.Join("/", objAdder.AccessoryMounts(objWeapon, objHolder.OnVehicle)),
					WeaponCost = objWeapon.Cost,
					AccessoryMultiplier = objWeapon.AccessoryMultiplier,
				};
				if (frmPickAccessory.ShowDialog(frmOwner) == DialogResult.Cancel)
					return false;

				return ShowAddition(objAdder.AddWeaponAccessory(frmPickAccessory.SelectedAccessory, frmPickAccessory.SelectedMount, frmPickAccessory.Markup, frmPickAccessory.FreeCost, objWeapon, objHolder.OnVehicle), frmPickAccessory.AddAgain, objAddition =>
				{
					CreateWeaponAccessoryTreeNode(objAddition.Item, objHolder.Node, objHolder.Menus);
					actAdded();
				});
			});
		}

		/// <summary>
		/// Let the user pick Mods for a Weapon, or tell them to select one.
		/// </summary>
		/// <param name="frmOwner">Form that owns the dialog.</param>
		/// <param name="objAdder">Adds the Mods to the Weapon.</param>
		/// <param name="objHolder">The selected Weapon.</param>
		/// <param name="actAdded">Updates the form after a Mod was added.</param>
		public void PickWeaponMods(IWin32Window frmOwner, EquipmentAdder objAdder, WeaponHolder objHolder, Action actAdded)
		{
			Weapon objWeapon = objHolder.Weapon;
			if (!CanTakePart(objHolder, LanguageManager.Instance.GetString("Message_SelectWeaponMod"),
				LanguageManager.Instance.GetString("Message_VehicleWeaponMods"), LanguageManager.Instance.GetString("MessageTitle_VehicleWeaponMods"),
				objSelected => objAdder.RefusalForMod(objSelected)))
				return;

			PickWhileWanted(() =>
			{
				frmSelectVehicleMod frmPickMod = new frmSelectVehicleMod(_objCharacter, _objCharacter.Created)
				{
					WeaponCost = objWeapon.Cost,
					TotalWeaponCost = objWeapon.TotalCost,
					ModMultiplier = objWeapon.ModMultiplier,
					InputFile = "weapons",
				};
				if (frmPickMod.ShowDialog(frmOwner) == DialogResult.Cancel)
					return false;

				return ShowAddition(objAdder.AddWeaponMod(frmPickMod.SelectedMod, frmPickMod.SelectedRating, frmPickMod.Markup, frmPickMod.FreeCost, objWeapon, objHolder.OnVehicle), frmPickMod.AddAgain, objAddition =>
				{
					CreateWeaponModTreeNode(objAddition.Item, objHolder.Node, objHolder.Menus);
					actAdded();
				});
			});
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
		/// <param name="objWeaponTree">Weapon list to append the Nodes of new Weapons to.</param>
		/// <param name="actAdded">Updates the form after the Cyberware was added.</param>
		/// <returns>Whether the user wants to pick another one.</returns>
		public bool PickCyberware(IWin32Window frmOwner, EquipmentAdder objAdder, Improvement.ImprovementSource objSource, TreeView treCyberware, ContextMenuStrip cmsCyberware, ContextMenuStrip cmsBioware, ContextMenuStrip cmsCyberwareGear, FormWeaponTree objWeaponTree, Action actAdded)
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

			return ShowAddition(objAdder.AddCyberware(frmPickCyberware.SelectedCyberware, objSource, frmPickCyberware.SelectedGrade, frmPickCyberware.SelectedRating, frmPickCyberware.FreeCost, frmPickCyberware.ForceTransgenic, frmPickCyberware.SelectedESSDiscount, objHolder), frmPickCyberware.AddAgain, objAddition =>
			{
				TreeNode objNode = objHolder == null
					? ShowCyberware(objAddition.Item, treCyberware, cmsCyberware, cmsBioware, cmsCyberwareGear)
					: ShowCyberware(objAddition.Item, treCyberware.SelectedNode, cmsCyberware, cmsBioware, cmsCyberwareGear);
				ShowWeapons(objAddition.Weapons, objWeaponTree);
				SortTree(treCyberware);
				treCyberware.SelectedNode = objNode;
				actAdded();
			});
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
			if (!objHolder.GrantsCapacity)
				return;

			frmPickCyberware.ShowOnlySubsystems = true;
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
		/// <param name="objVehicleTree">Vehicle list that holds the Vehicle Mod.</param>
		/// <param name="actAdded">Updates the form after the Cyberware was added.</param>
		/// <returns>Whether the user wants to pick another one.</returns>
		public bool PickVehicleCyberware(IWin32Window frmOwner, EquipmentAdder objAdder, FormVehicleTree objVehicleTree, Action actAdded)
		{
			TreeNode objModNode = objVehicleTree.SelectedNode;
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
			frmPickCyberware.ShowDialog(frmOwner);
			if (frmPickCyberware.DialogResult == DialogResult.Cancel)
				return false;

			return ShowAddition(objAdder.AddVehicleCyberware(frmPickCyberware.SelectedCyberware, frmPickCyberware.SelectedGrade, frmPickCyberware.SelectedRating, frmPickCyberware.FreeCost, objMod, objVehicle), frmPickCyberware.AddAgain, objAddition =>
			{
				BuildCyberwareTree(objAddition.Item, objModNode, null, null);
				ShowWeapons(objAddition.Weapons, objModNode.Parent, objVehicleTree.WeaponMenus);
				actAdded();
			});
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
		/// <param name="objWeaponTree">Weapon list to append the Nodes of new Weapons to.</param>
		/// <returns>The pieces of the Suite.</returns>
		public IReadOnlyList<Cyberware> AddSuite(EquipmentAdder objAdder, string strSuite, Improvement.ImprovementSource objSource, TreeView treCyberware, ContextMenuStrip cmsCyberware, ContextMenuStrip cmsBioware, ContextMenuStrip cmsCyberwareGear, FormWeaponTree objWeaponTree)
		{
			List<Weapon> lstWeapons = new List<Weapon>();
			IReadOnlyList<Cyberware> lstPieces = objAdder.AddSuite(strSuite, objSource, lstWeapons);
			foreach (Cyberware objPiece in lstPieces)
				ShowCyberware(objPiece, treCyberware, cmsCyberware, cmsBioware, cmsCyberwareGear);
			ShowWeapons(lstWeapons, objWeaponTree);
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
		/// <param name="objWeaponTree">Weapon list to append the Nodes of new Weapons to.</param>
		public void AddWeapons(IReadOnlyCollection<Weapon> lstWeapons, FormWeaponTree objWeaponTree)
		{
			_objCharacter.Weapons.AddRange(lstWeapons);
			ShowWeapons(lstWeapons, objWeaponTree);
		}

		private void ShowWeapons(IEnumerable<Weapon> lstWeapons, FormWeaponTree objWeaponTree)
		{
			ShowWeapons(lstWeapons, objWeaponTree.Root, objWeaponTree.Menus);
		}

		/// <summary>
		/// Show the Weapons the character got with an item.
		/// </summary>
		/// <param name="lstWeapons">Weapons to show.</param>
		/// <param name="objWeaponsNode">Node to append the Weapon Nodes to.</param>
		/// <param name="objMenus">Menus of the new Nodes.</param>
		private void ShowWeapons(IEnumerable<Weapon> lstWeapons, TreeNode objWeaponsNode, WeaponMenus objMenus)
		{
			foreach (Weapon objWeapon in lstWeapons)
				CreateWeaponTreeNode(objWeapon, objWeaponsNode, objMenus);
		}

		/// <summary>
		/// Add a Weapon to the Weapon list of a form.
		/// </summary>
		/// <param name="objWeapon">Weapon to add.</param>
		/// <param name="objWeaponTree">Weapon list to append the Node to.</param>
		public TreeNode CreateWeaponTreeNode(Weapon objWeapon, FormWeaponTree objWeaponTree)
		{
			return CreateWeaponTreeNode(objWeapon, objWeaponTree.Root, objWeaponTree.Menus);
		}

		/// <summary>
		/// Add a Weapon and its parts to the Node of the item that holds it.
		/// </summary>
		/// <param name="objWeapon">Weapon to add.</param>
		/// <param name="objWeaponsNode">Node to append the Weapon Node to.</param>
		/// <param name="objMenus">Menus of the new Nodes.</param>
		public TreeNode CreateWeaponTreeNode(Weapon objWeapon, TreeNode objWeaponsNode, WeaponMenus objMenus)
		{
			bool blnFromItem = objWeapon.IsCyberweapon || objWeapon.Category == "Gear" || objWeapon.Category.StartsWith("Quality");
			TreeNode objNode = NewNode(objWeapon.DisplayName, objWeapon.InternalId, objWeapon.Notes, objMenus.Weapon, blnFromItem ? SystemColors.GrayText : Color.Empty);

			foreach (WeaponAccessory objAccessory in objWeapon.WeaponAccessories)
				CreateWeaponAccessoryTreeNode(objAccessory, objNode, objMenus);

			foreach (WeaponMod objMod in objWeapon.WeaponMods)
				CreateWeaponModTreeNode(objMod, objNode, objMenus);

			ShowWeapons(objWeapon.UnderbarrelWeapons, objNode, objMenus);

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

			return AddBelow(objWeaponsNode, objNode);
		}

		/// <summary>
		/// Add a Weapon Accessory and its Gear to the Node of its Weapon.
		/// </summary>
		/// <param name="objAccessory">Weapon Accessory to add.</param>
		/// <param name="objWeaponNode">Node of the Weapon.</param>
		/// <param name="objMenus">Menus of the new Nodes.</param>
		public TreeNode CreateWeaponAccessoryTreeNode(WeaponAccessory objAccessory, TreeNode objWeaponNode, WeaponMenus objMenus)
		{
			TreeNode objNode = AddBelow(objWeaponNode, NewNode(objAccessory.DisplayName, objAccessory.InternalId, objAccessory.Notes, objMenus.Accessory));

			foreach (Gear objGear in objAccessory.Gear)
				CreateGearTreeNode(objGear, objNode, objMenus.AccessoryGear);

			return objNode;
		}

		/// <summary>
		/// Add a Weapon Mod to the Node of its Weapon.
		/// </summary>
		/// <param name="objMod">Weapon Mod to add.</param>
		/// <param name="objWeaponNode">Node of the Weapon.</param>
		/// <param name="objMenus">Menus of the new Nodes.</param>
		public TreeNode CreateWeaponModTreeNode(WeaponMod objMod, TreeNode objWeaponNode, WeaponMenus objMenus)
		{
			return AddBelow(objWeaponNode, NewNode(objMod.DisplayName, objMod.InternalId, objMod.Notes, objMenus.Mod));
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
