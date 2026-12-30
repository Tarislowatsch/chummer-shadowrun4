using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// Lets the user pick Gear for the selected item of a list, or tells them to select one.
	/// </summary>
	public sealed class GearPicker
	{
		private readonly IWin32Window _frmOwner;
		private readonly Character _objCharacter;
		private readonly FormFunctions _objFunctions;
		private readonly EquipmentAdder _objAdder;
		private readonly TreeView _treGear;
		private readonly ContextMenuStrip _cmsGear;
		private readonly FormWeaponTree _objWeaponTree;
		private readonly Action _actAdded;

		/// <param name="frmOwner">Form that owns the dialogs.</param>
		/// <param name="objAdder">Adds the Gear to its holder.</param>
		/// <param name="treGear">List of the carried Gear.</param>
		/// <param name="cmsGear">ContextMenuStrip for the Nodes of carried Gear.</param>
		/// <param name="objWeaponTree">Weapon list to append the Nodes of new Weapons to.</param>
		/// <param name="actAdded">Updates the form after each piece of Gear, wherever it went.</param>
		public GearPicker(IWin32Window frmOwner, Character objCharacter, FormFunctions objFunctions, EquipmentAdder objAdder, TreeView treGear, ContextMenuStrip cmsGear, FormWeaponTree objWeaponTree, Action actAdded)
		{
			_frmOwner = frmOwner;
			_objCharacter = objCharacter;
			_objFunctions = objFunctions;
			_objAdder = objAdder;
			_treGear = treGear;
			_cmsGear = cmsGear;
			_objWeaponTree = objWeaponTree;
			_actAdded = actAdded;
		}

		/// <summary>
		/// Pick Gear for the character.
		/// </summary>
		/// <param name="actRefresh">Shows the selected item after each piece of Gear.</param>
		public void PickGear(Action actRefresh)
		{
			Pick(Carried(), null, actRefresh);
		}

		/// <summary>
		/// Pick plugins for the selected carried Gear.
		/// </summary>
		public void PickPlugins(Action actRefresh)
		{
			Gear objGear = SelectedGear();
			if (objGear == null)
				FormFunctions.ShowRefusal(LanguageManager.Instance.GetString("Message_SelectGear"), LanguageManager.Instance.GetString("MessageTitle_SelectGear"));
			else
				Pick(new Target(GearHolder.For(_objCharacter).Inside(objGear), _treGear.SelectedNode, _cmsGear), null, actRefresh);
		}

		/// <summary>
		/// Pick more of the selected carried ammunition. It goes where the selected one is.
		/// </summary>
		public void PickMore(Action actRefresh)
		{
			Gear objGear = SelectedGear();
			if (objGear == null)
				return;

			GearHolder objHolder = GearHolder.For(_objCharacter);
			Pick(new Target(objGear.Parent == null ? objHolder : objHolder.Inside(objGear.Parent), _treGear.SelectedNode.Parent, _cmsGear),
				new Ammunition(objGear, objGear.Extra), actRefresh);
		}

		/// <summary>
		/// Pick ammunition for the character.
		/// </summary>
		/// <param name="strWeaponCategory">Weapons it is for.</param>
		public void PickAmmunition(string strWeaponCategory, Action actRefresh)
		{
			Pick(Carried(), new Ammunition(null, strWeaponCategory), actRefresh);
		}

		/// <summary>
		/// Put a Nexus together for the character.
		/// </summary>
		public void PickNexus(Action actRefresh)
		{
			PickNexus(Carried(), actRefresh);
		}

		/// <summary>
		/// Pick Gear for the selected Armor.
		/// </summary>
		public void PickArmorGear(TreeView treArmor, ContextMenuStrip cmsArmorGear, Action actRefresh)
		{
			TreeNode objNode = treArmor.SelectedNode;
			Armor objArmor = _objFunctions.FindArmor(IdOf(objNode), _objCharacter.Armor);
			if (objArmor == null)
				ShowNoArmor();
			else
				Pick(new Target(GearHolder.For(objArmor), objNode, cmsArmorGear), null, actRefresh);
		}

		/// <summary>
		/// Pick plugins for the selected Gear in an Armor.
		/// </summary>
		public void PickArmorPlugins(TreeView treArmor, ContextMenuStrip cmsArmorGear, Action actRefresh)
		{
			TreeNode objNode = treArmor.SelectedNode;
			Gear objGear = _objFunctions.FindArmorGear(IdOf(objNode), _objCharacter.Armor, out Armor objArmor);
			if (objGear == null)
				ShowNoArmor();
			else
				Pick(new Target(GearHolder.For(objArmor).Inside(objGear), objNode, cmsArmorGear), null, actRefresh);
		}

		private static void ShowNoArmor()
		{
			FormFunctions.ShowRefusal(LanguageManager.Instance.GetString("Message_SelectArmor"), LanguageManager.Instance.GetString("MessageTitle_SelectArmor"));
		}

		/// <summary>
		/// Pick Gear for the selected Cyberware.
		/// </summary>
		public void PickImplantGear(TreeView treCyberware, ContextMenuStrip cmsCyberwareGear, Action actRefresh)
		{
			TreeNode objNode = treCyberware.SelectedNode;
			Cyberware objImplant = _objFunctions.FindCyberware(IdOf(objNode), _objCharacter.Cyberware);
			if (objImplant == null)
				FormFunctions.ShowRefusal(LanguageManager.Instance.GetString("Message_SelectCyberware"), LanguageManager.Instance.GetString("MessageTitle_SelectCyberware"));
			else
				Pick(new Target(GearHolder.For(objImplant), objNode, cmsCyberwareGear), null, actRefresh);
		}

		/// <summary>
		/// Pick plugins for the selected Gear in a piece of Cyberware.
		/// </summary>
		public void PickImplantPlugins(TreeView treCyberware, ContextMenuStrip cmsCyberwareGear, Action actRefresh)
		{
			TreeNode objNode = treCyberware.SelectedNode;
			Gear objGear = _objFunctions.FindCyberwareGear(IdOf(objNode), _objCharacter.Cyberware, out Cyberware objImplant);
			if (objGear == null)
				ShowNoHolder(LanguageManager.Instance.GetString("MessageTitle_SelectGear"));
			else
				Pick(new Target(GearHolder.For(objImplant).Inside(objGear), objNode, cmsCyberwareGear), null, actRefresh);
		}

		/// <summary>
		/// Pick Gear for the selected Accessory of a carried Weapon.
		/// </summary>
		public void PickAccessoryGear(Action actRefresh)
		{
			PickAccessoryGear(_objFunctions.FindWeaponAccessory(IdOf(_objWeaponTree.SelectedNode), _objCharacter.Weapons), false, _objWeaponTree.SelectedNode, _objWeaponTree.Menus, actRefresh);
		}

		/// <summary>
		/// Pick Gear for the selected Accessory of a Weapon on a Vehicle.
		/// </summary>
		public void PickAccessoryGear(FormVehicleTree objVehicleTree, Action actRefresh)
		{
			PickAccessoryGear(_objFunctions.FindVehicleWeaponAccessory(IdOf(objVehicleTree.SelectedNode), _objCharacter.Vehicles), true, objVehicleTree.SelectedNode, objVehicleTree.WeaponMenus, actRefresh);
		}

		private void PickAccessoryGear(WeaponAccessory objAccessory, bool blnOnVehicle, TreeNode objNode, WeaponMenus objMenus, Action actRefresh)
		{
			if (objAccessory == null)
				_objFunctions.ShowRefusal(AdditionRefusal.AccessoryTakesNoGear);
			else
				Pick(new Target(GearHolder.For(objAccessory, blnOnVehicle), objNode, objMenus.AccessoryGear), null, actRefresh);
		}

		/// <summary>
		/// Pick plugins for the selected Gear in an Accessory of a carried Weapon.
		/// </summary>
		public void PickAccessoryPlugins(Action actRefresh)
		{
			PickAccessoryPlugins(_objCharacter.Weapons, false, _objWeaponTree.SelectedNode, _objWeaponTree.Menus, actRefresh);
		}

		/// <summary>
		/// Pick plugins for the selected Gear in an Accessory of a Weapon on a Vehicle.
		/// </summary>
		public void PickAccessoryPlugins(FormVehicleTree objVehicleTree, Action actRefresh)
		{
			PickAccessoryPlugins(_objCharacter.Vehicles.SelectMany(CommonFunctions.WeaponsOf).ToList(), true, objVehicleTree.SelectedNode, objVehicleTree.WeaponMenus, actRefresh);
		}

		private void PickAccessoryPlugins(List<Weapon> lstWeapons, bool blnOnVehicle, TreeNode objNode, WeaponMenus objMenus, Action actRefresh)
		{
			Gear objGear = _objFunctions.FindWeaponGear(IdOf(objNode), lstWeapons, out WeaponAccessory objAccessory);
			if (objGear == null)
				ShowNoHolder(LanguageManager.Instance.GetString("MessageTitle_SelectGear"));
			else
				Pick(new Target(GearHolder.For(objAccessory, blnOnVehicle).Inside(objGear), objNode, objMenus.AccessoryGear), null, actRefresh);
		}

		private static void ShowNoHolder(string strTitle)
		{
			FormFunctions.ShowRefusal(LanguageManager.Instance.GetString("Message_ModifyVehicleGear"), strTitle);
		}

		/// <summary>
		/// Pick Gear for the Vehicle that the selected item belongs to.
		/// </summary>
		public void PickVehicleGear(FormVehicleTree objVehicleTree, Action actRefresh)
		{
			Target objTarget = SelectVehicle(objVehicleTree);
			if (objTarget != null)
				Pick(objTarget, null, actRefresh);
		}

		/// <summary>
		/// Put a Nexus together for the Vehicle that the selected item belongs to.
		/// </summary>
		public void PickNexus(FormVehicleTree objVehicleTree, Action actRefresh)
		{
			Target objTarget = SelectVehicle(objVehicleTree);
			if (objTarget != null)
				PickNexus(objTarget, actRefresh);
		}

		// Null if no Vehicle is selected.
		private Target SelectVehicle(FormVehicleTree objVehicleTree)
		{
			Vehicle objVehicle = _objFunctions.SelectVehicleOfPart(objVehicleTree);
			if (objVehicle != null)
				return new Target(GearHolder.For(objVehicle), objVehicleTree.SelectedNode, objVehicleTree.GearMenu);

			FormFunctions.ShowRefusal(LanguageManager.Instance.GetString("Message_SelectGearVehicle"), LanguageManager.Instance.GetString("MessageTitle_SelectGearVehicle"));
			return null;
		}

		/// <summary>
		/// Pick plugins for the selected Gear in a Vehicle.
		/// </summary>
		public void PickVehiclePlugins(FormVehicleTree objVehicleTree, Action actRefresh)
		{
			TreeNode objNode = objVehicleTree.SelectedNode;
			Gear objGear = _objFunctions.FindVehicleGear(IdOf(objNode), _objCharacter.Vehicles, out Vehicle objVehicle);
			if (objGear == null)
				ShowNoHolder(LanguageManager.Instance.GetString("MessageTitle_ModifyVehicleGear"));
			else
				Pick(new Target(GearHolder.For(objVehicle).Inside(objGear), objNode, objVehicleTree.GearMenu), null, actRefresh);
		}

		// Null if no Gear is selected in the list of the carried Gear.
		private Gear SelectedGear()
		{
			return _objFunctions.FindGear(IdOf(_treGear.SelectedNode), _objCharacter.Gear);
		}

		private Target Carried()
		{
			return new Target(GearHolder.For(_objCharacter), _treGear.Nodes[0], _cmsGear);
		}

		private static string IdOf(TreeNode objNode)
		{
			return objNode?.Tag.ToString();
		}

		// A null objAmmunition offers all kinds of Gear.
		private void Pick(Target objTarget, Ammunition objAmmunition, Action actRefresh)
		{
			if (_objFunctions.ShowRefusal(_objAdder.RefusalForGear(objTarget.Holder)))
				return;

			FormFunctions.PickWhileWanted(() =>
			{
				frmSelectGear frmPickGear = CreateDialog(objTarget.Holder, objAmmunition);
				if (frmPickGear.ShowDialog(_frmOwner) == DialogResult.Cancel)
					return false;

				return _objFunctions.ShowAddition(_objAdder.AddGear(OrderOf(frmPickGear, objAmmunition), objTarget.Holder), frmPickGear.AddAgain,
					objAddition => Show(objAddition, objTarget, actRefresh));
			});
		}

		private void PickNexus(Target objTarget, Action actRefresh)
		{
			frmSelectNexus frmPickNexus = new frmSelectNexus(_objCharacter, _objCharacter.Created);
			if (frmPickNexus.ShowDialog(_frmOwner) == DialogResult.Cancel)
				return;

			_objFunctions.ShowAddition(_objAdder.AddNexus(frmPickNexus.SelectedNexus, frmPickNexus.FreeCost, objTarget.Holder), false,
				objAddition => Show(objAddition, objTarget, actRefresh));
		}

		private void Show(EquipmentAddition<Gear> objAddition, Target objTarget, Action actRefresh)
		{
			TreeNode objNode;
			if (objAddition.JoinedStack)
			{
				TreeView treStack = objTarget.Holder.Place == GearPlace.Armor ? _treGear : objTarget.Node.TreeView;
				objNode = _objFunctions.FindNode(objAddition.Item.InternalId, treStack);
				// Gear in a location that the character does not have has no Node.
				if (objNode != null)
					objNode.Text = objAddition.Item.DisplayName;
			}
			else
			{
				objNode = _objFunctions.CreateGearTreeNode(objAddition.Item, objTarget.Node, objTarget.Menu);
			}
			_objFunctions.ShowWeapons(objAddition.Weapons, _objWeaponTree);

			// Elsewhere the holder stays selected: it can take the next one.
			if (objTarget.Holder.Place == GearPlace.Carried && objTarget.Holder.Parent == null && objNode != null)
				_treGear.SelectedNode = objNode;
			_actAdded();
			actRefresh();
		}

		private frmSelectGear CreateDialog(GearHolder objHolder, Ammunition objAmmunition)
		{
			Gear objParent = objHolder.Parent;
			// An A.I. can get its Inherent Programs for free.
			bool blnShowPrice = _objCharacter.Created || (objHolder.IsOnPerson && _objCharacter.IsDigitalBeing);
			frmSelectGear frmPickGear = new frmSelectGear(_objCharacter, blnShowPrice, objParent?.ChildAvailModifier ?? 0, objParent?.ChildCostMultiplier ?? 1)
			{
				AllowedCategories = string.Join(",", objHolder.AllowedCategories),
				ShowArmorCapacityOnly = objHolder.Place == GearPlace.Armor && objParent == null,
				ShowPositiveCapacityOnly = objHolder.Place == GearPlace.Vehicle && objParent == null,
			};
			if (objHolder.Place != GearPlace.Carried || (objParent != null && objAmmunition == null))
				frmPickGear.EnableStack = false;
			if (objHolder.Armor != null)
				frmPickGear.CapacityDisplayStyle = objHolder.Armor.CapacityDisplayStyle;
			if (objAmmunition != null)
			{
				frmPickGear.AllowedCategories = "Ammunition";
				frmPickGear.SelectedGear = objAmmunition.MoreOf?.Name ?? "";
				return frmPickGear;
			}

			if (objHolder.AddonCategories.Any())
				frmPickGear.AddCategory(string.Join(",", objHolder.AddonCategories));
			if (objParent != null)
				LimitToPlugins(frmPickGear, objParent);
			return frmPickGear;
		}

		private static void LimitToPlugins(frmSelectGear frmPickGear, Gear objParent)
		{
			if (objParent.GrantsCapacity)
				frmPickGear.MaximumCapacity = objParent.CapacityRemaining;

			if (objParent is Commlink objCommlink && objParent.Category == "Commlink")
			{
				frmPickGear.CommlinkResponse = objCommlink.Response;
				frmPickGear.CommlinkSignal = objCommlink.Signal;
				frmPickGear.CommlinkFirewall = objCommlink.Firewall;
				frmPickGear.CommlinkSystem = objCommlink.System;
			}
			else if (objParent is OperatingSystem objSystem && objParent.Category == "Commlink Operating System")
			{
				frmPickGear.CommlinkFirewall = objSystem.Firewall;
				frmPickGear.CommlinkSystem = objSystem.System;
			}
		}

		private static GearOrder OrderOf(frmSelectGear frmPickGear, Ammunition objAmmunition)
		{
			return new GearOrder
			{
				Name = frmPickGear.SelectedGear,
				Category = frmPickGear.SelectedCategory,
				Rating = frmPickGear.SelectedRating,
				Quantity = frmPickGear.SelectedQty,
				Markup = frmPickGear.Markup,
				Free = frmPickGear.FreeCost,
				DoItYourself = frmPickGear.DoItYourself,
				Hacked = frmPickGear.Hacked,
				Inherent = frmPickGear.InherentProgram,
				Aerodynamic = frmPickGear.Aerodynamic,
				Stack = frmPickGear.Stack,
				MoreOf = objAmmunition?.MoreOf,
				ForcedValue = objAmmunition?.WeaponCategory ?? "",
			};
		}

		private sealed class Target
		{
			internal Target(GearHolder objHolder, TreeNode objNode, ContextMenuStrip cmsMenu)
			{
				Holder = objHolder;
				Node = objNode;
				Menu = cmsMenu;
			}

			internal GearHolder Holder { get; }

			internal TreeNode Node { get; }

			internal ContextMenuStrip Menu { get; }
		}

		// A null MoreOf asks for a new stack or the first of the same kind.
		private sealed class Ammunition
		{
			internal Ammunition(Gear objMoreOf, string strWeaponCategory)
			{
				MoreOf = objMoreOf;
				WeaponCategory = strWeaponCategory;
			}

			internal Gear MoreOf { get; }

			internal string WeaponCategory { get; }
		}
	}
}
