using System.Linq;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// Bound spirits and registered sprites, in frmCreate and frmCareer alike.
	internal static class SpiritForms
	{
		internal static SpiritControl[] Controls(Form form)
		{
			return Panel(form, "panSpirits");
		}

		internal static SpiritControl[] Sprites(Form form)
		{
			return Panel(form, "panSprites");
		}

		// The Add button: returns the new spirit's control.
		internal static SpiritControl Add(Form form)
		{
			FormHost.Click(form, "cmdAddSpirit_Click");
			return Controls(form).Last();
		}

		internal static SpiritControl AddSprite(Form form)
		{
			FormHost.Click(form, "cmdAddSprite_Click");
			return Sprites(form).Last();
		}

		private static SpiritControl[] Panel(Form form, string name)
		{
			return FormHost.ControlField<Panel>(form, name).Controls.Cast<SpiritControl>().ToArray();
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
