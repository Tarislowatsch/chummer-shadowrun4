using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No fixture has a part that is switched off.
	[Collection(AppHost.Collection)]
	public class WeaponPartPrintTests
	{
		private const string Common = "<slots>1</slots><avail>0</avail><source>SR4</source><page>1</page><rc>1</rc><conceal>2</conceal><dicepool>3</dicepool>";

		private static readonly string[] Switched = { "damage", "ap", "rc", "conceal", "dicepool" };
		private static readonly string[] Always = { "ammo", "mode", "ranges/short", "cost" };

		[Theory]
		[InlineData(true, "7P -1 1 +2 3")]
		[InlineData(false, "5P - 0 +0 0")]
		public void TheWeaponLeavesOutAModThatIsSwitchedOff(bool installed, string values)
		{
			Weapon weapon = Gun();
			weapon.WeaponMods.Add(Mod(weapon, installed));

			XmlNode print = ProbeObjects.Printed(weapon);

			Assert.Equal(installed.ToString(), print.SelectSingleNode("mods/weaponmod/installed").InnerText);
			Assert.Equal(values, Values(print, Switched));
		}

		// The contract names these as the values that ignore the switch.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void SomeValuesCountAModThatIsSwitchedOff(bool installed)
		{
			Weapon weapon = Gun();
			Assert.Equal("10(c) SA 0-5 100", Values(ProbeObjects.Printed(weapon), Always));

			weapon.WeaponMods.Add(Mod(weapon, installed));

			Assert.Equal("15(c) SA/BF 0-10 150", Values(ProbeObjects.Printed(weapon), Always));
		}

		[Theory]
		[InlineData(true, "5P - 1 +2 3")]
		[InlineData(false, "5P - 0 +0 0")]
		public void TheWeaponLeavesOutAnAccessoryThatIsSwitchedOff(bool installed, string values)
		{
			Weapon weapon = Gun();
			AddAccessory(weapon, Data("")).Installed = installed;

			XmlNode print = ProbeObjects.Printed(weapon);

			Assert.Equal(installed.ToString(), print.SelectSingleNode("accessories/accessory/installed").InnerText);
			Assert.Equal(values + " 150", Values(print, Switched.Concat(new[] { "cost" }).ToArray()));
		}

		[Theory]
		[InlineData(true, "+4 200")]
		[InlineData(false, "+0 200")]
		public void TheWeaponLeavesOutAnUnderbarrelWeaponThatIsSwitchedOff(bool installed, string values)
		{
			Weapon weapon = Gun();
			Weapon underbarrel = Gun();
			underbarrel.Installed = installed;
			weapon.UnderbarrelWeapons.Add(underbarrel);

			XmlNode print = ProbeObjects.Printed(weapon);

			Assert.Equal(installed.ToString(), print.SelectSingleNode("underbarrel/weapon/installed").InnerText);
			Assert.Equal("True", print["installed"].InnerText);
			Assert.Equal(values, Values(print, "conceal", "cost"));
		}

		// Included parts count in the values, but not in the cost.
		[Fact]
		public void AnIncludedModCostsNothing()
		{
			Weapon weapon = Gun();
			WeaponMod mod = Mod(weapon, true);
			mod.IncludedInWeapon = true;
			weapon.WeaponMods.Add(mod);

			Assert.Equal("7P 1 100", Values(ProbeObjects.Printed(weapon), "damage", "rc", "cost"));
		}

		[Fact]
		public void ThePartsPrintTheirBonuses()
		{
			Weapon weapon = Gun();
			weapon.WeaponMods.Add(Mod(weapon, true));
			AddAccessory(weapon, Data("<rcgroup>2</rcgroup>"));

			XmlNode print = ProbeObjects.Printed(weapon);

			Assert.Equal("3 2 -1", Values(print, "mods/weaponmod/rcgroup", "mods/weaponmod/dvbonus", "mods/weaponmod/apbonus"));
			Assert.Equal("2", Values(print, "accessories/accessory/rcgroup"));
		}

		// The contract describes this rule: a tool repeats it when it switches a part.
		[Theory]
		[InlineData(true, "Stock", "Shock Pad", "2 2 1")]
		[InlineData(false, "Stock", "Shock Pad", "2 2 2")]
		[InlineData(true, "Foregrip", "Sling", "1 1 2")]
		[InlineData(true, "Gas-Vent 2 System", "Stock", "3 2 3")]
		public void OnlyTheBestPartOfARecoilGroupCounts(bool restrict, string first, string second, string values)
		{
			Character character = new Character();
			character.Options.RestrictRecoil = restrict;
			Weapon weapon = Gun(character);
			foreach (string name in new[] { first, second })
				AddAccessory(weapon, ProbeObjects.Data("weapons.xml", "/chummer/accessories/accessory", name));

			Assert.Equal(values, Values(ProbeObjects.Printed(weapon),
				"accessories/accessory[1]/rcgroup", "accessories/accessory[2]/rcgroup", "rc"));
		}

		[Fact]
		public void AModAndAnAccessoryShareARecoilGroup()
		{
			Weapon weapon = Gun();
			WeaponMod stock = new WeaponMod(new Character()) { Parent = weapon };
			stock.Create(ProbeObjects.Data("weapons.xml", "/chummer/mods/mod", "Folding Stock"));
			weapon.WeaponMods.Add(stock);
			AddAccessory(weapon, ProbeObjects.Data("weapons.xml", "/chummer/accessories/accessory", "Shock Pad"));

			Assert.Equal("2 2 1", Values(ProbeObjects.Printed(weapon), "mods/weaponmod/rcgroup", "accessories/accessory/rcgroup", "rc"));
		}

		// The contract names these as the cases in which the bonuses of a mod do not count.
		[Theory]
		[InlineData("5P", "<damage>1</damage><ap>-1</ap>", true, "8P -2")]
		[InlineData("5P", "<damage>1</damage><ap>-1</ap>", false, "6P -1")]
		[InlineData("5P", "<damagereplace>6S(e)</damagereplace><apreplace>-half</apreplace>", true, "6S(e) -half")]
		[InlineData("5P", "<damagereplace>6S(e)</damagereplace><apreplace>-half</apreplace>", false, "6S(e) -half")]
		[InlineData("Grenade", "<damage>1</damage>", true, "Grenade -1")]
		public void AmmunitionThatReplacesDropsTheBonusesOfAMod(string damage, string bonus, bool installed, string values)
		{
			Character character = new Character();
			Weapon weapon = Gun(character);
			weapon.Damage = damage;
			weapon.AmmoLoaded = ProbeObjects.AddAmmo(character, ProbeObjects.Bonus(bonus)).InternalId;
			weapon.WeaponMods.Add(Mod(weapon, installed));

			Assert.Equal(values, Values(ProbeObjects.Printed(weapon), "damage_english", "ap_english"));
		}

		private static Weapon Gun()
		{
			return Gun(new Character());
		}

		private static Weapon Gun(Character character)
		{
			// The shipped settings turn this house rule on: 2 more damage.
			character.Options.MoreLethalGameplay = false;
			return new Weapon(character)
			{
				Category = "Light Pistols", WeaponType = "Ranged", Damage = "5P", AP = "-", Mode = "SA", RC = "0", Ammo = "10(c)", Avail = "0", Cost = 100,
			};
		}

		private static WeaponMod Mod(Weapon weapon, bool installed)
		{
			WeaponMod mod = new WeaponMod(new Character()) { Parent = weapon };
			mod.Create(Data("<dvbonus>2</dvbonus><apbonus>-1</apbonus><ammobonus>50</ammobonus><rangebonus>100</rangebonus><addmode>BF</addmode><rcgroup>3</rcgroup>"));
			mod.Installed = installed;
			return mod;
		}

		private static WeaponAccessory AddAccessory(Weapon weapon, XmlNode data)
		{
			WeaponAccessory accessory = new WeaponAccessory(new Character()) { Parent = weapon };
			accessory.Create(data, "Barrel");
			weapon.WeaponAccessories.Add(accessory);
			return accessory;
		}

		private static XmlNode Data(string fields)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml("<part><name>Test</name><cost>50</cost>" + Common + fields + "</part>");
			return document.DocumentElement;
		}

		private static string Values(XmlNode print, params string[] fields)
		{
			return string.Join(" ", fields.Select(field => print.SelectSingleNode(field).InnerText));
		}
	}
}
