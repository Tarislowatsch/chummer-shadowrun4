using System;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	internal static class EquipmentForm
	{
		// - the caller confirms the dialog
		// - a null category leaves a dialog without one as it is
		// - then sets what else the case needs, once the item is selected
		internal static void Pick(Form dialog, string list, string category, string item, int markup,
			bool free, Action then = null)
		{
			if (category != null)
				FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = category;
			FormHost.ControlField<ListBox>(dialog, list).SelectedValue = item;
			SetMarkupAndFree(dialog, markup, free);
			then?.Invoke();
		}

		internal static bool PickArmor(Form dialog, string category, string item, bool free,
			string button = "cmdOK_Click")
		{
			return FormHost.Confirm<frmSelectArmor>(dialog, () => Pick(dialog, "lstArmor", category, item, 0, free), button);
		}

		internal static bool PickArmorMod(Form dialog, string item, bool free,
			string button = "cmdOK_Click")
		{
			return FormHost.Confirm<frmSelectArmorMod>(dialog, () => Pick(dialog, "lstMod", null, item, 0, free), button);
		}

		internal static bool PickGear(Form dialog, string category, string item, bool free, Action then = null,
			string button = "cmdOK_Click")
		{
			return FormHost.Confirm<frmSelectGear>(dialog, () => Pick(dialog, "lstGear", category, item, 0, free, then), button);
		}

		internal static bool PickWeapon(Form dialog, string category, string item, bool free,
			string button = "cmdOK_Click")
		{
			return FormHost.Confirm<frmSelectWeapon>(dialog, () => Pick(dialog, "lstWeapon", category, item, 0, free), button);
		}

		internal static bool PickWeaponAccessory(Form dialog, string item, bool free,
			string button = "cmdOK_Click", Action then = null)
		{
			return FormHost.Confirm<frmSelectWeaponAccessory>(dialog, () => Pick(dialog, "lstAccessory", null, item, 0, free, then), button);
		}

		// The mods of weapons and vehicles share a dialog.
		internal static bool PickMod(Form dialog, string item, bool free,
			string button = "cmdOK_Click", Action then = null)
		{
			return FormHost.Confirm<frmSelectVehicleMod>(dialog, () => Pick(dialog, "lstMod", null, item, 0, free, then), button);
		}

		internal static bool PickCyberware(Form dialog, string category, string item, bool free,
			string button = "cmdOK_Click", Action then = null)
		{
			return FormHost.Confirm<frmSelectCyberware>(dialog, () => Pick(dialog, "lstCyberware", category, item, 0, free, then), button);
		}

		internal static void SetGrade(Form cyberwareDialog, string grade)
		{
			FormHost.ControlField<ComboBox>(cyberwareDialog, "cboGrade").SelectedValue = grade;
		}

		// It comes with a weapon mount, a mechanical arm and a sensor.
		internal static bool PickDrone(Form dialog)
		{
			return PickVehicle(dialog, "Drones: Medium", "Ford LEBD-1 (Medium)", true);
		}

		internal static bool PickVehicle(Form dialog, string category, string item, bool free,
			string button = "cmdOK_Click", Action then = null)
		{
			return FormHost.Confirm<frmSelectVehicle>(dialog, () => Pick(dialog, "lstVehicle", category, item, 0, free, then), button);
		}

		internal static bool EnterNumber(Form dialog, int number, string button = "cmdOK_Click")
		{
			return FormHost.Confirm<frmSelectNumber>(dialog, () => ((frmSelectNumber)dialog).SelectedValue = number, button);
		}

		// Left, the side the dialog starts with.
		internal static bool AcceptSide(Form dialog)
		{
			return FormHost.Confirm<frmSelectSide>(dialog, () => { });
		}

		// - the cyberware dialog has no markup
		// - its free box has another name
		internal static void SetMarkupAndFree(Form dialog, int markup, bool free)
		{
			if (dialog is frmSelectCyberware)
			{
				FormHost.ControlField<CheckBox>(dialog, "chkFree").Checked = free;
				return;
			}
			if (!(dialog is frmSelectNexus))
				FormHost.ControlField<NumericUpDown>(dialog, "nudMarkup").Value = markup;
			FormHost.ControlField<CheckBox>(dialog, "chkFreeItem").Checked = free;
		}
	}
}
