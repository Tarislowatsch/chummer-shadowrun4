using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class WeaponAmmoPrintTests
	{
		private static readonly string[] Feeds =
		{
			"", "Energy", "Special", "b", "battery", "belt", "box", "c", "cy", "d", "external source", "m", "ml",
		};

		// A new form in the data must get its code in the contract.
		[Fact]
		public void EveryFeedOfTheDataIsInTheContract()
		{
			XmlNode[] options = XmlManager.Instance.Load("weapons.xml").SelectNodes("/chummer/weapons/weapon/ammo | /chummer/mods/mod/ammoreplace").Cast<XmlNode>()
				.Select(node => node.InnerText).Distinct()
				.SelectMany(ammo => Print(new Weapon(new Character()) { Ammo = ammo }).SelectNodes("ammooptions/ammooption").Cast<XmlNode>()).ToArray();

			Assert.Equal(Feeds, options.Select(option => option["feed"].InnerText).Distinct().OrderBy(feed => feed, StringComparer.Ordinal));
			Assert.All(options, option => Assert.True(option["rounds"].InnerText != ""
				|| new[] { "belt", "Energy", "external source", "Special" }.Contains(option["feed"].InnerText), option.OuterXml));
		}

		[Theory]
		[InlineData("0", "")]
		[InlineData("", "")]
		[InlineData("10", "1 10 ")]
		[InlineData("15(c)", "1 15 c")]
		[InlineData("2x50(d) or 2x100(d)", "2 50 d|2 100 d")]
		[InlineData("10(ml)x4", "4 10 ml")]
		[InlineData("2(m)/6(c)", "1 2 m|1 6 c")]
		[InlineData("50(box) or belt", "1 50 box|1  belt")]
		[InlineData("10(c) + Energy", "1 10 c|1  Energy")]
		[InlineData("10(battery) or external", "1 10 battery|1  external source")]
		[InlineData("external source", "1  external source")]
		public void TheAmmoSplitsIntoItsOptions(string ammo, string options)
		{
			Assert.Equal(options, Options(new Weapon(new Character()) { Ammo = ammo }));
		}

		[Fact]
		public void TheOptionsIncludeTheMods()
		{
			Character character = new Character();
			Weapon weapon = new Weapon(character) { Ammo = "40(c) or belt" };
			weapon.WeaponMods.Add(Mod(weapon, character, "name = \"Additional Clip\""));
			Assert.Equal("2 40 c|1  belt", Options(weapon));
			weapon.Ammo = "4x10(ml)";
			Assert.Equal("8 10 ml", Options(weapon));
			weapon.Ammo = "belt";
			Assert.Equal("2  belt", Options(weapon));

			weapon.WeaponMods.Add(Mod(weapon, character, "ammoreplace = \"100(d)\""));
			Assert.Equal("2 100 d", Options(weapon));
		}

		[Fact]
		public void TheOptionsStayEnglish()
		{
			Assert.Equal(new[] { "1 50 c|1 100 belt|1  external source" },
				TranslatedLoad.InLanguage<Worker>("de", worker => worker.Options()));
		}

		[Fact]
		public void EachSlotNamesItsGear()
		{
			Character character = new Character();
			Gear[] ammo = Enumerable.Range(0, 4).Select(index => new Gear(character) { Name = "Ammo " + index }).ToArray();
			character.Gear.AddRange(ammo.Take(3));
			Vehicle vehicle = new Vehicle(character);
			vehicle.Gear.Add(ammo[3]);
			character.Vehicles.Add(vehicle);
			Weapon weapon = Loaded(character, ammo);

			XmlNode print = Print(weapon);

			Assert.Equal(ammo.Select(gear => gear.InternalId), Slots(print));
			Assert.Equal(new[] { "10", "20", "30", "40" }, Slots(print, "remaining"));
			Assert.Equal("3", print["activeammoslot"].InnerText);
			Assert.Equal("Ammo 2", print["currentammo_english"].InnerText);
		}

		[Fact]
		public void ASlotWhoseGearIsGoneHasNoGuid()
		{
			Character character = new Character();
			Gear[] ammo = Enumerable.Range(0, 4).Select(index => new Gear(character) { Name = "Ammo " + index }).ToArray();
			character.Gear.Add(ammo[1]);

			XmlNode print = Print(Loaded(character, ammo));

			Assert.Equal(new[] { "", ammo[1].InternalId, "", "" }, Slots(print));
			Assert.Equal(new[] { "10", "20", "30", "40" }, Slots(print, "remaining"));
		}

		[Fact]
		public void EveryLoadedGearIsInThePrint()
		{
			int loaded = 0;
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				XmlDocument print = new XmlDocument();
				print.Load(Path.Combine(Baselines.Root, Fixtures.Baseline.Name, file));
				Dictionary<string, string> gear = print.SelectNodes("//gear[guid]").Cast<XmlNode>()
					.GroupBy(entry => entry["guid"].InnerText).ToDictionary(same => same.Key, same => same.First()["name_english"].InnerText);
				foreach (XmlNode slot in print.SelectNodes("//weapon/ammoslot1[. != '']/.."))
				{
					Assert.Equal(slot["ammoslot1_english"].InnerText, gear[slot["ammoslot1_guid"].InnerText]);
					loaded++;
				}
			}

			Assert.True(loaded > 50, "Only " + loaded + " weapons are loaded");
		}

		private static WeaponMod Mod(Weapon weapon, Character character, string condition)
		{
			WeaponMod mod = new WeaponMod(character) { Parent = weapon };
			mod.Create(XmlManager.Instance.Load("weapons.xml").SelectSingleNode("/chummer/mods/mod[" + condition + "]"));
			return mod;
		}

		// The third slot stays the active one.
		private static Weapon Loaded(Character character, Gear[] ammo)
		{
			Weapon weapon = new Weapon(character);
			foreach (int slot in new[] { 1, 2, 4, 3 })
			{
				weapon.ActiveAmmoSlot = slot;
				weapon.AmmoLoaded = ammo[slot - 1].InternalId;
				weapon.AmmoRemaining = slot * 10;
			}
			return weapon;
		}

		private static IEnumerable<string> Slots(XmlNode print, string field = "guid")
		{
			return Enumerable.Range(1, 4).Select(slot => print["ammoslot" + slot + "_" + field].InnerText);
		}

		private static string Options(Weapon weapon)
		{
			return string.Join("|", Print(weapon).SelectNodes("ammooptions/ammooption").Cast<XmlNode>()
				.Select(option => string.Join(" ", new[] { "count", "rounds", "feed" }.Select(field => option[field].InnerText))));
		}

		private static XmlNode Print(Weapon weapon)
		{
			weapon.RC = "0";
			using (StringWriter text = new StringWriter())
			{
				weapon.Print(new XmlTextWriter(text), "");
				XmlDocument document = new XmlDocument();
				document.LoadXml(text.ToString());
				return document.DocumentElement;
			}
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] Options()
			{
				return new[] { WeaponAmmoPrintTests.Options(new Weapon(new Character()) { Ammo = "50(c) or 100(belt) or external source" }) };
			}
		}
	}
}
