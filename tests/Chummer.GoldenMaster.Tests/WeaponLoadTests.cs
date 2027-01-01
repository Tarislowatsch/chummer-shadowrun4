using System;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the de-DE prints run under en-us: no fixture loads a weapon under a translation
	[Collection(AppHost.Collection)]
	public class WeaponLoadTests
	{
		// - "<language> | <weapon> | range, name, page, category, ammunition" after a save with an empty range
		private static readonly string[] Pinned =
		{
			"en-us | Hammerli 620S | Heavy Pistols, Hammerli 620S, 317, Light Pistols, Light Pistols",
			"en-us | Ares Predator IV | , Ares Predator IV, 317, Heavy Pistols, Heavy Pistols",
			"en-us | Esprit RMM-6 | Missile Launchers, Esprit RMM-6, 173, Vehicle Weapons, Missile Launchers",
			"en-us | FA XM-407 | Missile Launchers, FA XM-407, 173, Vehicle Weapons, Grenade Launchers",
			"en-us | Unknown Blaster | , Unknown Blaster, 317, Unknown Pistols, Unknown Pistols",
			"en-us | Say \"Hi\" | , Say \"Hi\", 317, Say \"Pistols\", Say \"Pistols\"",
			"de | Hammerli 620S | Heavy Pistols, Hammerli 620S, 362, Leichte Pistolen, Leichte Pistolen",
			"de | Ares Predator IV | , Ares Predator IV, 362, Schwere Pistolen, Schwere Pistolen",
			"de | Esprit RMM-6 | Missile Launchers, Esprit RMM-6, 190, Fahrzeugwaffen, Raketenwerfer",
			"de | FA XM-407 | Missile Launchers, FA XM-407, 190, Fahrzeugwaffen, Granatwerfer",
			"de | Unknown Blaster | , Unknown Blaster, 317, Unknown Pistols, Unknown Pistols",
			"de | Say \"Hi\" | , Say \"Hi\", 317, Say \"Pistols\", Say \"Pistols\"",
		};

		[Fact]
		public void ALoadedWeaponTakesItsRangeAndTranslationFromTheData()
		{
			string[] lines = new Probe().Lines().Select(line => "en-us | " + line)
				.Concat(TranslatedLoad.InLanguage<Probe>("de", probe => probe.Lines())
					.Select(line => "de | " + line))
				.ToArray();

			PinnedLines.AssertEqual("Loaded weapons differ from the pin", Pinned, lines);
		}

		// A save from before the weapon named its ammunition holds an empty category.
		[Theory]
		[InlineData("Esprit RMM-6", "", "Missile Launchers")]
		[InlineData("Esprit RMM-6", "Own Launchers", "Own Launchers")]
		[InlineData("Ares Predator IV", "", "Heavy Pistols")]
		public void ALoadedWeaponTakesItsAmmunitionFromTheData(string name, string saved, string expected)
		{
			Character character = new Character();
			XmlDocument save = Saved(character, name);
			save.SelectSingleNode("weapon/ammocategory").InnerText = saved;

			Weapon loaded = new Weapon(character);
			loaded.Load(save.DocumentElement);

			Assert.Equal(expected, loaded.AmmoCategory);
		}

		private static XmlDocument Saved(Character character, string dataName)
		{
			XmlNode node = CatalogLookup.Find("weapons.xml", "weapons/weapon", dataName);
			return ProbeObjects.Saved(ProbeObjects.NewWeapon(character, node).Save);
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Lines()
			{
				return new[]
				{
					Loaded("Hammerli 620S", null, null),
					Loaded("Ares Predator IV", null, null),
					Loaded("Esprit RMM-6", null, null),
					Loaded("FA XM-407", null, null),
					// - a custom weapon gone from the data: neither the item nor its category resolves
					Loaded("Ares Predator IV", "Unknown Blaster", "Unknown Pistols"),
					// - custom data or an edited save may put a quote into a name
					Loaded("Ares Predator IV", "Say \"Hi\"", "Say \"Pistols\""),
				};
			}

			private static string Loaded(string dataName, string savedName, string savedCategory)
			{
				Character character = new Character();
				XmlDocument save = Saved(character, dataName);
				save.SelectSingleNode("weapon/range").InnerText = "";
				if (savedName != null)
					save.SelectSingleNode("weapon/name").InnerText = savedName;
				if (savedCategory != null)
					save.SelectSingleNode("weapon/category").InnerText = savedCategory;

				Weapon loaded = new Weapon(character);
				try
				{
					loaded.Load(save.DocumentElement);
				}
				catch (Exception exception)
				{
					return (savedName ?? dataName) + " | throws " + exception.GetType().Name;
				}

				string range = ProbeObjects.Saved(loaded.Save)
					.SelectSingleNode("weapon/range").InnerText;
				return (savedName ?? dataName) + " | " + range
					+ ", " + loaded.DisplayNameShort + ", " + loaded.Page + ", " + loaded.DisplayCategory + ", " + loaded.DisplayAmmoCategory;
			}
		}
	}
}
