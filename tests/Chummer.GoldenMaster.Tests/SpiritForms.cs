using System.Linq;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// Bound spirits on the Magician tab, in frmCreate and frmCareer alike.
	internal static class SpiritForms
	{
		internal static SpiritControl[] Controls(Form form)
		{
			return FormHost.ControlField<Panel>(form, "panSpirits").Controls.Cast<SpiritControl>().ToArray();
		}

		// The Add button: returns the new spirit's control.
		internal static SpiritControl Add(Form form)
		{
			FormHost.Click(form, "cmdAddSpirit_Click");
			return Controls(form).Last();
		}
	}
}
