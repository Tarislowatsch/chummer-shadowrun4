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

		internal const int NoShare = -1;

		// NoShare leaves the character as it is.
		internal static void MysticAdept(Character character, int magicianShare)
		{
			if (magicianShare == NoShare)
				return;
			character.AdeptEnabled = true;
			character.MAGMagician = magicianShare;
		}
	}
}
