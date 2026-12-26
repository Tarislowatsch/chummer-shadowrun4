using System.Linq;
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

		// - a kit's quality has to switch the attribute on before the kit sets it
		// - Street Samurai lost Essence: the kit's 5 is above the maximum
		[Theory]
		[InlineData("Weapon Specialist", "Combat Mage", "MAG", "5 5")]
		[InlineData("Weapon Specialist", "Resonance Prophet", "RES", "5 5")]
		[InlineData("Street Samurai", "Combat Mage", "MAG", "1 1")]
		[InlineData("Street Samurai", "Resonance Prophet", "RES", "1 1")]
		public void AKitSetsTheAttributeItsQualityAdds(string fixture, string kit, string name, string expected)
		{
			FormHost.Shared.OpenChecked(@"examples\" + fixture + ".chum", (form, character) =>
			{
				Assert.False(name == "MAG" ? character.MAGEnabled : character.RESEnabled);
				((frmCreate)form).AddPACKSKit();
				Assert.Equal(expected, Shown(form, character, name));
			}, dialog => FormHost.Confirm<frmSelectPACKSKit>(dialog,
				() => KitForm.Select(dialog, "Attribute Kits", kit)));
		}

		// Of 200 BP only 100 may go into attributes, the kit wants more.
		[Fact]
		public void AKitAboveTheAttributePointsIsCutWithAMessage()
		{
			int points = 0;
			FormHost.Result result = FormHost.Shared.OpenChecked(@"examples\Weapon Specialist.chum", (form, character) =>
			{
				character.BuildPoints = 200;
				((frmCreate)form).AddPACKSKit();
				points = new BuildPointCalculator(character).PrimaryAttributeBP();
				Assert.Equal("1 1", Shown(form, character, "WIL"));
			}, dialog => dialog is frmSelectPACKSKit && FormHost.Confirm<frmSelectPACKSKit>(dialog,
				() => KitForm.Select(dialog, "Attribute Kits", "Combat Mage")));

			Assert.Equal(100, points);
			Assert.Equal(3, result.DialogTexts.Count(text => text.StartsWith("'Attribute Rule'")));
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
