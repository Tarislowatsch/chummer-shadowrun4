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
			character.Options.RestrictRecoil = false;
			character.Options.StrengthAffectsRecoil = false;
			Weapon weapon = ProbeObjects.PlainWeapon(character, "Probe", "Heavy Pistols");
			weapon.AP = ap;
			weapon.RC = rc;
			if (bonus != "")
			{
				Gear ammo = new Gear(character) { Name = "Ammo", WeaponBonus = ProbeObjects.Bonus(bonus) };
				character.Gear.Add(ammo);
				weapon.AmmoLoaded = ammo.InternalId;
				weapon.WeaponAccessories.Add(new WeaponAccessory(character) { Name = "Vent", Avail = "0", Cost = "0", RC = "2", Parent = weapon });
			}
			XmlNode print = ProbeObjects.Saved(writer => weapon.Print(writer, "")).DocumentElement;
			return string.Join(" ", fields.Select(field => print[field].InnerText));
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
