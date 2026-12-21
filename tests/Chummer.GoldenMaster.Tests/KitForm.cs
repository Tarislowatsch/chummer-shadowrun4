using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	internal static class KitForm
	{
		// The caller confirms the dialog.
		internal static void Select(Form dialog, string category, string kit)
		{
			FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = category;
			FormHost.ControlField<ListBox>(dialog, "lstKits").SelectedValue = kit;
		}
	}
}
