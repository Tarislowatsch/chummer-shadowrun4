using System.IO;
using System.Linq;
using System.Windows.Forms;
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

			XmlNode print = Print(weapon);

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
			Assert.Equal("10(c) SA 0-5 100", Values(Print(weapon), Always));

			weapon.WeaponMods.Add(Mod(weapon, installed));

			Assert.Equal("15(c) SA/BF 0-10 150", Values(Print(weapon), Always));
		}

		[Theory]
		[InlineData(true, "5P - 1 +2 3")]
		[InlineData(false, "5P - 0 +0 0")]
		public void TheWeaponLeavesOutAnAccessoryThatIsSwitchedOff(bool installed, string values)
		{
			Weapon weapon = Gun();
			WeaponAccessory accessory = new WeaponAccessory(new Character()) { Parent = weapon };
			accessory.Create(Data(""), new TreeNode(), "Barrel");
			accessory.Installed = installed;
			weapon.WeaponAccessories.Add(accessory);

			XmlNode print = Print(weapon);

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

			XmlNode print = Print(weapon);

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

			Assert.Equal("7P 1 100", Values(Print(weapon), "damage", "rc", "cost"));
		}

		private static Weapon Gun()
		{
			Character character = new Character();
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
			mod.Create(Data("<dvbonus>2</dvbonus><apbonus>-1</apbonus><ammobonus>50</ammobonus><rangebonus>100</rangebonus><addmode>BF</addmode>"), new TreeNode());
			mod.Installed = installed;
			return mod;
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

		private static XmlNode Print(Weapon weapon)
		{
			using (StringWriter text = new StringWriter())
			{
				weapon.Print(new XmlTextWriter(text), "");
				XmlDocument document = new XmlDocument();
				document.LoadXml(text.ToString());
				return document.DocumentElement;
			}
		}
	}
}
