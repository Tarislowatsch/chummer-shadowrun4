using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What the attribute fields of the creation form do when code sets them, as a kit or a lost quality does.
	[Collection(AppHost.Collection)]
	public class AttributeFieldTests
	{
		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, "MAG")]
		[InlineData(DeleteButtonTests.TechnomancerInCreation, "RES")]
		public void SwitchingAnAttributeOffResetsIt(string fixture, string name)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Assert.True(character.GetAttribute(name).Value > 1);

				Switch(character, name, false);
				Assert.Equal("1 1", Shown(form, character, name));

				Switch(character, name, true);
				Assert.Equal("1 1", Shown(form, character, name));
				Field(form, name).Value = 3;
				Assert.Equal("3 3", Shown(form, character, name));
			});
		}

		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation, "MAG")]
		[InlineData(DeleteButtonTests.TechnomancerInCreation, "RES")]
		public void AnAttributeSwitchedOffCannotRise(string fixture, string name)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Switch(character, name, false);
				Field(form, name).Value = 3;
				Assert.Equal("1 1", Shown(form, character, name));
			});
		}

		[Fact]
		public void AnAttributeTheMetatypeLocksCannotRise()
		{
			FormHost.Shared.OpenChecked(DeleteButtonTests.TechnomancerInCreation, (form, character) =>
			{
				int before = character.BOD.Value;
				Field(form, "BOD").Value = before + 1;
				Assert.Equal(before + " " + before, Shown(form, character, "BOD"));
				Field(form, "BOD").Value = 1;
				Assert.Equal("1 1", Shown(form, character, "BOD"));
			}, loaded: character =>
			{
				character.IgnoreRules = true;
				character.BOD.Value = 2;
				character.Metatype = "Fault Sprite";
				character.MetatypeCategory = "Sprites";
			});
		}

		// A kit's quality has to switch the attribute on before the kit sets it.
		[Theory]
		[InlineData("Combat Mage", "MAG")]
		[InlineData("Resonance Prophet", "RES")]
		public void AKitSetsTheAttributeItsQualityAdds(string kit, string name)
		{
			FormHost.Shared.OpenChecked(@"examples\Weapon Specialist.chum", (form, character) =>
			{
				Assert.Equal("1 1", Shown(form, character, name));
				((frmCreate)form).AddPACKSKit();
				Assert.Equal("5 5", Shown(form, character, name));
			}, dialog => FormHost.Confirm<frmSelectPACKSKit>(dialog,
				() => KitForm.Select(dialog, "Attribute Kits", kit)));
		}

		private static void Switch(Character character, string name, bool enabled)
		{
			if (name == "MAG")
				character.MAGEnabled = enabled;
			else
				character.RESEnabled = enabled;
		}

		private static NumericUpDown Field(Form form, string name)
		{
			return FormHost.ControlField<NumericUpDown>(form, "nud" + name);
		}

		private static string Shown(Form form, Character character, string name)
		{
			return Field(form, name).Value + " " + character.GetAttribute(name).Value;
		}
	}
}
