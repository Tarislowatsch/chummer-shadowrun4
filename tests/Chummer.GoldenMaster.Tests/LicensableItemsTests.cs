using System.Linq;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What the dialog of a Fake License offers.
	[Collection(AppHost.Collection)]
	public class LicensableItemsTests
	{
		// The first entry is preselected: OK without a choice takes it.
		[Fact]
		public void TheKindsKeepTheirOrder()
		{
			Character character = new Character();
			foreach (string kind in new[] { "Vehicle", "Gear", "Weapon", "Armor", "Cyberware" })
				FinishProbe.Put(character, kind, "4R", kind);
			character.Gear.Add(new Commlink(character) { Name = "Commlink", Avail = "4R" });

			Assert.Equal(new[] { "Cyberware", "Armor", "Weapon", "Gear", "Commlink", "Vehicle" }, Offered(character));
		}

		[Theory]
		[InlineData("Cyberware/Cyberware")]
		[InlineData("Armor/ArmorMod")]
		[InlineData("Armor/Gear")]
		[InlineData("Weapon/WeaponMod", "Weapon/Accessory", "Weapon/Underbarrel",
			"Weapon/Underbarrel/WeaponMod", "Weapon/Underbarrel/Accessory")]
		[InlineData("Gear/Gear", "Gear/Gear/Gear")]
		[InlineData("Vehicle/VehicleMod", "Vehicle/VehicleMod/Weapon", "Vehicle/VehicleMod/Weapon/WeaponMod",
			"Vehicle/VehicleMod/Weapon/Accessory", "Vehicle/VehicleMod/Weapon/Underbarrel",
			"Vehicle/VehicleMod/Weapon/Underbarrel/WeaponMod", "Vehicle/VehicleMod/Weapon/Underbarrel/Accessory",
			"Vehicle/Gear", "Vehicle/Gear/Gear", "Vehicle/Gear/Gear/Gear")]
		public void PartsAreOffered(params string[] paths)
		{
			Assert.Equal(paths, Offered(WithItemsAt(paths)));
		}

		[Theory]
		[InlineData("Cyberware/Gear", "Cyberware/Cyberware/Gear")]
		[InlineData("Armor/Gear/Gear", "Armor/Gear/Gear/Gear")]
		[InlineData("Weapon/Accessory/Gear", "Weapon/Underbarrel/Underbarrel", "Weapon/Underbarrel/Accessory/Gear")]
		[InlineData("Vehicle/Weapon", "Vehicle/Weapon/WeaponMod", "Vehicle/Weapon/Accessory",
			"Vehicle/Weapon/Underbarrel", "Vehicle/VehicleMod/Cyberware", "Vehicle/VehicleMod/Cyberware/Cyberware",
			"Vehicle/VehicleMod/Weapon/Accessory/Gear")]
		public void PartsAtThesePlacesAreMissing(params string[] paths)
		{
			Assert.Empty(Offered(WithItemsAt(paths)));
		}

		[Fact]
		public void TheAccessoriesOfAWeaponComeBeforeItsMods()
		{
			Character character = new Character();
			object weapon = FinishProbe.Put(character, "Weapon", "4R", "Weapon");
			foreach (string kind in new[] { "Underbarrel", "Accessory", "WeaponMod" })
				FinishProbe.Add(character, weapon, kind, kind, "4R");

			Assert.Equal(new[] { "Weapon", "Accessory", "WeaponMod", "Underbarrel" }, Offered(character));
		}

		// Built-in weapons and armor mods are offered.
		[Fact]
		public void BuiltInPartsAreLeftOut()
		{
			Character character = new Character();
			foreach (string path in new[] { "Armor/ArmorMod", "Weapon/WeaponMod", "Weapon/Accessory",
				"Weapon/Underbarrel", "Vehicle/VehicleMod" })
				FinishProbe.Put(character, path, "4R", path, true);

			Assert.Equal(new[] { "Armor/ArmorMod", "Weapon/Underbarrel" }, Offered(character));
		}

		// - no upper limit: a license is bought in career mode as well
		// - forbidden items get no license
		[Fact]
		public void OnlyTheLetterOfTheAvailabilityCounts()
		{
			Character character = new Character();
			foreach (string avail in new[] { "0", "4", "4F", "1R", "30R", "30F" })
				FinishProbe.Put(character, "Gear", avail, avail);

			Assert.Equal(new[] { "1R", "30R" }, Offered(character));
		}

		[Fact]
		public void SurchargesAreOffered()
		{
			Assert.Equal(new[] { "+4R", "+4R with +2F", "+2R", "4R" }, OfferedSurcharges());
		}

		[Fact]
		public void SurchargesAreMissingInGerman()
		{
			Assert.Equal(new[] { "4R" },
				TranslatedLoad.InLanguage<Worker>("de", worker => worker.OfferedSurcharges()));
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] OfferedSurcharges()
			{
				return LicensableItemsTests.OfferedSurcharges();
			}
		}

		private static string[] OfferedSurcharges()
		{
			Character character = new Character();
			foreach (string avail in new[] { "+4", "+4R", "+4F" })
				FinishProbe.Put(character, "Gear", avail, avail);
			AddWithPart(character, "+4R", "+2F");
			AddWithPart(character, "+4", "+2R");
			FinishProbe.Put(character, "Gear", "4R", "4R");
			return Offered(character);
		}

		private static void AddWithPart(Character character, string avail, string partAvail)
		{
			object item = FinishProbe.Put(character, "Gear", avail, avail + " with " + partAvail);
			FinishProbe.Add(character, item, "Gear", partAvail, partAvail);
		}

		private static Character WithItemsAt(string[] paths)
		{
			Character character = new Character();
			foreach (string path in paths)
				FinishProbe.Put(character, path, "4R", path);
			return character;
		}

		private static string[] Offered(Character character)
		{
			string[] offered = null;
			FormHost.Result result = FormHost.Shared.Run("license", run =>
			{
				run.Answer = dialog =>
				{
					offered = FormHost.ControlField<ComboBox>(dialog, "cboAmmo").Items.Cast<ListItem>()
						.Select(item => item.Name).ToArray();
					// Left to the host, which cancels it.
					return false;
				};
				string picked;
				new FormSelectionPrompt().TryPickRestrictedItem(character, "", out picked);
				return picked;
			});
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();
			return offered;
		}
	}
}
