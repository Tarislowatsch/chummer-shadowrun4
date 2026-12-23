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
