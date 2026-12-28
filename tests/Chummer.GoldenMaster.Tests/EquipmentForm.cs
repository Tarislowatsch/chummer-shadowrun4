using System;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	internal static class EquipmentForm
	{
		// - the caller confirms the dialog
		// - a null category leaves a dialog without one as it is
		internal static void Pick(Form dialog, string list, string category, string item, int markup,
			bool free)
		{
			if (category != null)
				FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = category;
			FormHost.ControlField<ListBox>(dialog, list).SelectedValue = item;
			SetMarkupAndFree(dialog, markup, free);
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

		// Then sets what else the case needs, once the item is selected.
		internal static bool PickCyberware(Form dialog, string category, string item, bool free,
			string button = "cmdOK_Click", Action then = null)
		{
			return FormHost.Confirm<frmSelectCyberware>(dialog, () =>
			{
				Pick(dialog, "lstCyberware", category, item, 0, free);
				then?.Invoke();
			}, button);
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
