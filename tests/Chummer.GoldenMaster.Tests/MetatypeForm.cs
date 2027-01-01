using System;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	internal static class MetatypeForm
	{
		// Confirms the form with OK.
		internal static FormHost.Result Choose(
			Character character, string file, string category, string metatype, string metavariant,
			Action<Form> prepare = null)
		{
			return FormHost.Shared.Run(metatype, run =>
			{
				using (frmMetatype form = new frmMetatype(character))
				{
					form.XmlFile = file;
					FormHost.ShowQuietly(form, run);
					Select(form, category, metatype, metavariant);
					prepare?.Invoke(form);
					FormHost.Click(form, "cmdOK_Click");
				}
				return null;
			}).Checked();
		}

		// The caller confirms the dialog.
		internal static void Select(Form dialog, string category, string metatype, string metavariant)
		{
			FormHost.Choose(dialog, "lstMetatypes", category, metatype);
			FormHost.ControlField<ComboBox>(dialog, "cboMetavariant").SelectedValue = metavariant;
		}
	}
}
