using System.Linq;
using System.Windows.Forms;

namespace Chummer.GoldenMaster.Tests
{
	// The dialogs and buttons that teach a character something.
	internal static class LearningForm
	{
		internal static bool PickProgram(Form dialog, string name)
		{
			return FormHost.Confirm<frmSelectProgram>(dialog, () => FormHost.Pick(dialog, "trePrograms", name));
		}

		internal static bool PickSpell(Form dialog, string name)
		{
			return FormHost.Confirm<frmSelectSpell>(dialog, () => FormHost.Pick(dialog, "treSpells", name));
		}

		// A health spell: a combat spell needs more choices.
		internal static bool DesignSpell(Form dialog, string name)
		{
			return FormHost.Confirm<frmCreateSpell>(dialog, () =>
			{
				FormHost.ControlField<TextBox>(dialog, "txtName").Text = name;
				FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = "Health";
			});
		}

		// To the art of AddMartialArt, always the first one.
		internal static void ClickAddAdvantage(Form form)
		{
			FormHost.Pick(form, "treMartialArts", FormHost.CharacterOf(form).MartialArts.First().Name);
			FormHost.Click(form, "tsMartialArtsAddAdvantage_Click");
		}

		// To the only complex form.
		internal static void ClickAddOption(Form form)
		{
			FormHost.Pick(form, "treComplexForms", FormHost.CharacterOf(form).TechPrograms.Single().InternalId);
			FormHost.Click(form, "tsAddComplexFormOption_Click");
		}

		internal static void BuyOff(Form form, string id)
		{
			FormHost.Pick(form, "treQualities", id);
			FormHost.Click(form, "cmdDeleteQuality_Click");
		}

		internal static void Swap(Form form, string id)
		{
			FormHost.Pick(form, "treQualities", id);
			FormHost.Click(form, "cmdSwapQuality_Click");
		}
	}
}
