using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CopyTests
	{
		// No weapon of the character has an accessory: the search for gear has nothing to look through.
		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation)]
		[InlineData(KarmaRaiseTests.Magician)]
		public void AWeaponModIsNotCopiedAsGear(string fixture)
		{
			WithOwnClipboard(() =>
			{
				XmlDocument before = new XmlDocument();
				GlobalOptions.Instance.Clipboard = before;
				FormHost.Shared.OpenChecked(fixture, (form, character) =>
				{
					KarmaPurchaseTests.OpenAndPick(form, "treWeapons", character.Weapons.Single().WeaponMods.First().InternalId);

					// The career form never disables it.
					Assert.Equal(form is frmCareer, FormHost.ControlField<ToolStripMenuItem>(form, "mnuEditCopy").Enabled);
					FormHost.Click(form, "mnuEditCopy_Click");
				}, null, CarryPredator);

				Assert.Same(before, GlobalOptions.Instance.Clipboard);
			});
		}

		[Theory]
		[InlineData("Mechanical Arm", true)]
		[InlineData("Weapon Mount (Normal, External, Fixed, Remote)", true)]
		[InlineData("Improved Takeoff and Landing Level 2", false)]
		public void AWeaponIsPastedOnlyIntoAModThatTakesWeapons(string name, bool taken)
		{
			WithOwnClipboard(() => FormHost.Shared.OpenChecked(DeleteButtonTests.MagicianInCreation, (form, character) =>
			{
				VehicleMod mod = character.Vehicles.Single().Mods.Single(entry => entry.Name == name);
				KarmaPurchaseTests.OpenAndPick(form, "treWeapons", character.Weapons.Single().InternalId);
				FormHost.Click(form, "mnuEditCopy_Click");

				KarmaPurchaseTests.OpenAndPick(form, "treVehicles", mod.InternalId);
				FormHost.Click(form, "mnuEditPaste_Click");

				Assert.Equal(taken, FormHost.ControlField<ToolStripMenuItem>(form, "mnuEditPaste").Enabled);
				Assert.Equal(taken ? new[] { "Ares Predator IV" } : new string[0], mod.Weapons.Select(weapon => weapon.Name));
			}, null, character =>
			{
				CarryPredator(character);
				character.Vehicles.Clear();
				character.Vehicles.Add(CreateBaseline.NewVehicle(CreateBaseline.Record("vehicles", "Ford LEBD-1 (Medium)"), character));
			}));
		}

		// - moved gear has its weapon in the vehicle, that of older saves can still be with the character
		// - gear bought for a vehicle refers to a weapon that is nowhere
		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation)]
		[InlineData(KarmaRaiseTests.Magician)]
		public void GearInAVehicleIsCopiedWithItsWeapon(string fixture)
		{
			Dictionary<string, string> copied = new Dictionary<string, string>();
			WithOwnClipboard(() => FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				foreach (Gear gear in character.Vehicles.Single().Gear)
				{
					GlobalOptions.Instance.Clipboard = new XmlDocument();
					KarmaPurchaseTests.OpenAndPick(form, "treVehicles", gear.InternalId);
					FormHost.Click(form, "mnuEditCopy_Click");
					copied.Add(gear.Name, string.Join(", ", GlobalOptions.Instance.Clipboard.SelectNodes("/character/*/name").Cast<XmlNode>()
						.Select(name => name.InnerText)));
				}
			}, null, character =>
			{
				Vehicle van = CreateBaseline.NewVehicle(CreateBaseline.Record("vehicles", "Dodge Scoot (Scooter)"), character);
				character.Vehicles.Clear();
				character.Vehicles.Add(van);
				van.Gear.Clear();
				van.Gear.Add(ProbeObjects.NewGear(character, "stowed", van.Weapons));
				van.Gear.Add(ProbeObjects.NewGear(character, "shared", character.Weapons));
				van.Gear.Add(ProbeObjects.NewGear(character, "bought", new List<Weapon>()));
				van.Gear.Add(ProbeObjects.NewGear(character, "plain", null));
			}));

			Assert.Equal(new Dictionary<string, string>
			{
				{ "stowed", "stowed, stowed weapon" },
				{ "shared", "shared, shared weapon" },
				{ "bought", "bought" },
				{ "plain", "plain" },
			}, copied);
		}

		private static void CarryPredator(Character character)
		{
			character.Weapons.Clear();
			character.Weapons.Add(ProbeObjects.NewWeapon(character, CreateBaseline.Record("weapons", "Ares Predator IV"), true));
		}

		private static void WithOwnClipboard(Action test)
		{
			ClipboardContentType kind = GlobalOptions.Instance.ClipboardContentType;
			XmlDocument content = GlobalOptions.Instance.Clipboard;
			try
			{
				test();
			}
			finally
			{
				GlobalOptions.Instance.ClipboardContentType = kind;
				GlobalOptions.Instance.Clipboard = content;
			}
		}
	}
}
