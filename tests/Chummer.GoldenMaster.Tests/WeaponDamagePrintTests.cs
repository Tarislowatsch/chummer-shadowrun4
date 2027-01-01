using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class WeaponDamagePrintTests
	{
		private static readonly string[] Fields =
			{ "parsed", "value", "type", "element", "flechette", "falloff", "strengthbased", "strengthoffset" };

		// Digits folded to N.
		private static readonly string[] FormsWithoutParts =
		{
			"(Nm Radius)", "As Drug/Toxin", "Chemical", "Chemical (Nm Radius)", "Grenade", "Missile", "Mortar",
			"N mines (NDN m)", "N mines (NDN meters)", "NP (-Nm Radius)", "NP (Nm Radius)", "NP (Nm radius)",
			"NP/NP (-N/m)", "NP/NP (N/-N/m)", "NP/NS(e) (N/-N/m)", "NS (Nm Radius)", "Nm Radius", "Nm radius",
			"Rocket", "Special", "Toxin/Grenade", "Toxin/NP(f)", "as chemical (Nm Radius)", "as grenade",
			"as missile", "as round", "chemical", "medium drone", "mini-drone", "missile", "small drone", "special",
		};

		// A new form in the data must be parsed or named here.
		[Fact]
		public void EveryDamageOfTheDataHasPartsOrIsNamed()
		{
			string[] damages = XmlManager.Instance.Load("weapons.xml").SelectNodes("/chummer/weapons/weapon/damage")
				.Cast<XmlNode>().Select(node => node.InnerText).Distinct().ToArray();

			Assert.Equal(FormsWithoutParts, damages.Where(damage => Print(damage)["damagedata"]["parsed"].InnerText == "False")
				.Select(damage => Regex.Replace(damage, @"\d+", "N")).Distinct().OrderBy(form => form, StringComparer.Ordinal));
		}

		[Theory]
		[InlineData("5P", "True|5|P||False||False|")]
		[InlineData("8S", "True|8|S||False||False|")]
		[InlineData("0", "True|0|||False||False|")]
		[InlineData("6S(e)", "True|6|S|ELECTRICITY|False||False|")]
		[InlineData("12(e)", "True|12||ELECTRICITY|False||False|")]
		[InlineData("9P(f)", "True|9|P||True||False|")]
		[InlineData("16P (-4/m)", "True|16|P||False|-4|False|")]
		[InlineData("12P(f) (-1/m)", "True|12|P||True|-1|False|")]
		[InlineData("(STR/2)P", "True|3|P||False||True|0")]
		[InlineData("(STR/2+3)P", "True|6|P||False||True|3")]
		[InlineData("(STR/2)+2S", "True|5|S||False||True|2")]
		[InlineData("(STR/2)-1P", "True|2|P||False||True|-1")]
		[InlineData("(STR/2+1)P or S", "True|4|P or S||False||True|1")]
		[InlineData("(min(STR,3)+2)P", "True|5|P||False||True|")]
		[InlineData("Grenade", "False||||False||False|")]
		[InlineData("6S (10m Radius)", "False||||False||False|")]
		[InlineData("Toxin/7P(f)", "False||||False||False|")]
		public void TheDamageSplitsIntoItsParts(string damage, string parts)
		{
			Assert.Equal(parts, Parts(Print(damage)));
		}

		// The calculation divides the values: the parts must not pass that on.
		[Theory]
		[InlineData("16P/20P (-1/m)", "1P (-1/m)")]
		[InlineData("8P/12S(e) (0/-4/m)", "1S(e) (0/-4/m)")]
		[InlineData("8P(f)/4P", "2P(f)")]
		public void TwoDamageValuesHaveNoParts(string damage, string calculated)
		{
			XmlNode print = Print(damage);

			Assert.Equal(calculated, print["damage_english"].InnerText);
			Assert.Equal("False||||False||False|", Parts(print));
		}

		[Theory]
		[InlineData("<damage>-1</damage><damagetype>S</damagetype>", "True|4|S||False||False|")]
		[InlineData("<damage>-7</damage>", "True|-2|P||False||False|")]
		[InlineData("<damagereplace>6S(e)</damagereplace>", "True|6|S|ELECTRICITY|False||False|")]
		[InlineData("<damagetype>P(f)</damagetype>", "True|5|P||True||False|")]
		public void ThePartsIncludeTheLoadedAmmunition(string bonus, string parts)
		{
			Character character = new Character();
			Gear ammo = new Gear(character) { Name = "Ammo", WeaponBonus = ProbeObjects.Bonus(bonus) };
			character.Gear.Add(ammo);

			Assert.Equal(parts, Parts(Print("5P", character, ammo.InternalId)));
		}

		[Fact]
		public void ThePartsStayEnglish()
		{
			Assert.Equal(new[] { "6G(e)", "True|6|S|ELECTRICITY|False||False|" },
				TranslatedLoad.InLanguage<Worker>("de", worker => worker.Damage()));
		}

		private static string Parts(XmlNode print)
		{
			return string.Join("|", Fields.Select(field => print["damagedata"][field].InnerText));
		}

		private static XmlNode Print(string damage)
		{
			return Print(damage, new Character(), Guid.Empty.ToString());
		}

		private static XmlNode Print(string damage, Character character, string ammo)
		{
			character.Options.MoreLethalGameplay = false;
			character.STR.Value = 5;
			Weapon weapon = ProbeObjects.PlainWeapon(character, "Probe", "Blades");
			weapon.Damage = damage;
			weapon.AmmoLoaded = ammo;
			return ProbeObjects.Saved(writer => weapon.Print(writer, "")).DocumentElement;
		}

		public sealed class Worker : LanguageWorker
		{
			public string[] Damage()
			{
				XmlNode print = Print("6S(e)");
				return new[] { print["damage"].InnerText, Parts(print) };
			}
		}
	}
}
