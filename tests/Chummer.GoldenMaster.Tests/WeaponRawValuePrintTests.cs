using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class WeaponRawValuePrintTests
	{
		[Theory]
		[InlineData("-4", "0", "", "-4 -4 0 0")]
		[InlineData("-4", "2", "<ap>-1</ap><rc>1</rc>", "-4 -5 2 5")]
		[InlineData("-", "(2)", "<ap>-1</ap><rc>1</rc>", "- -1 (2) 5")]
		[InlineData("-4", "-1", "<apreplace>-half</apreplace>", "-4 -half -1 1")]
		[InlineData("-4", "1(2)", "<rc>1</rc>", "-4 -4 1(2) 5")]
		[InlineData("-half", "0", "<ap>-1</ap>", "-half -half 0 2")]
		[InlineData("-2/-6", "0", "<apreplace>-half</apreplace>", "-2/-6 -2/-6 0 2")]
		public void TheRawValuesLeaveOutAmmunitionAndAccessories(string ap, string rc, string bonus, string values)
		{
			Assert.Equal(values, Print(ap, rc, bonus, "rawap", "ap_english", "rawrc", "rc"));
		}

		// The contract describes these rules: a tool repeats them when it switches the ammunition.
		[Theory]
		[InlineData("5P", "Ammo", "<ap>-1</ap>", "-6")]
		[InlineData("5P", "Ammo", "<apreplace>-half</apreplace>", "-half")]
		[InlineData("5P(f)", "Ammo", "<damagetype>P(f)</damagetype><ap>5</ap>", "-5")]
		[InlineData("5P(f)", "Ammo: Flechette", "<ap>-1</ap>", "-10")]
		[InlineData("5P(f)", "Ammo: Flechette", "<apreplace>-half</apreplace>", "-10")]
		public void TheAmmunitionChangesTheArmorPenetration(string damage, string ammo, string bonus, string ap)
		{
			Character character = new Character();
			Weapon weapon = Probe(character, "-4", bonus, ammo);
			weapon.Damage = damage;
			WeaponMod chambering = new WeaponMod(character) { Parent = weapon };
			chambering.Create(ProbeObjects.Data("weapons.xml", "/chummer/mods/mod", "High-Power Chambering"));
			weapon.WeaponMods.Add(chambering);

			Assert.Equal(ap, ProbeObjects.Printed(weapon)["ap_english"].InnerText);
		}

		[Fact]
		public void TheRawArmorPenetrationStaysEnglish()
		{
			string[] values = TranslatedLoad.InLanguage<Worker>("de", worker => worker.ArmorPenetration());

			Assert.Equal("-half", values[0]);
			Assert.NotEqual("-half", values[1]);
		}

		// A bonus comes with an accessory of recoil compensation 2.
		private static string Print(string ap, string rc, string bonus, params string[] fields)
		{
			Character character = new Character();
			Weapon weapon = Probe(character, ap, bonus);
			weapon.RC = rc;
			if (bonus != "")
				weapon.WeaponAccessories.Add(new WeaponAccessory(character) { Name = "Vent", Avail = "0", Cost = "0", RC = "2", Parent = weapon });
			XmlNode print = ProbeObjects.Printed(weapon);
			return string.Join(" ", fields.Select(field => print[field].InnerText));
		}

		private static Weapon Probe(Character character, string ap, string bonus, string ammo = "Ammo")
		{
			Weapon weapon = ProbeObjects.PlainWeapon(character, "Probe", "Heavy Pistols");
			weapon.AP = ap;
			if (bonus != "")
				weapon.AmmoLoaded = ProbeObjects.AddAmmo(character, ProbeObjects.Bonus(bonus), ammo).InternalId;
			return weapon;
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] ArmorPenetration()
			{
				return new[] { Print("-half", "0", "", "rawap"), Print("-half", "0", "", "ap") };
			}
		}
	}
}
