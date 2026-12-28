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
					FormHost.ControlField<ComboBox>(form, "cboCategory").SelectedValue = category;
					FormHost.ControlField<ListBox>(form, "lstMetatypes").SelectedValue = metatype;
					FormHost.ControlField<ComboBox>(form, "cboMetavariant").SelectedValue = metavariant;
					prepare?.Invoke(form);
					FormHost.Click(form, "cmdOK_Click");
				}
				return null;
			});
		}
	}
}
