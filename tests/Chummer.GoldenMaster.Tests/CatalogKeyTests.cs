using System;
using System.IO;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CatalogKeyTests
	{
		[Theory]
		[InlineData("Vision Enhancers", "gears|gear|Vision Enhancers|Glasses")]
		// An old save holds the category the data had then.
		[InlineData("Vision Sensors and Imaging Devices", "gears|gear|Vision Enhancers|Glasses")]
		public void TheCategoryComesFromTheData(string category, string key)
		{
			Assert.Equal(key, CatalogKey.Of("gear.xml", "gears/gear", "Glasses", category));
		}

		[Theory]
		[InlineData("Audio Enhancers")]
		[InlineData("Sensor Functions")]
		public void TheCategoryDecidesBetweenTwoOfTheSameName(string category)
		{
			Assert.Equal("gears|gear|" + category + "|Microphone",
				CatalogKey.Of("gear.xml", "gears/gear", "Microphone", category));
		}

		// In the fixtures, every gear with such a name is of the first category.
		[Fact]
		public void APrintedGearPassesItsCategory()
		{
			Character character = new Character();
			character.Gear.Add(new Gear(character) { Name = "Microphone", Category = "Sensor Functions" });

			Assert.Contains("<sourceid>gears|gear|Sensor Functions|Microphone</sourceid>",
				PrintOf(writer => character.Gear[0].Print(writer, "")));
		}

		// Create adds the choice to the name.
		[Theory]
		[InlineData(Improvement.ImprovementSource.Metamagic, "Attunement (Animal)", "metamagics|metamagic||Attunement (Animal)")]
		[InlineData(Improvement.ImprovementSource.Metamagic, "Attunement (Animal) (Cat)", "metamagics|metamagic||Attunement (Animal)")]
		[InlineData(Improvement.ImprovementSource.Metamagic, "Empower Animal (Cat (black))", "metamagics|metamagic||Empower Animal")]
		[InlineData(Improvement.ImprovementSource.Metamagic, "No Such Metamagic (Cat)", "")]
		[InlineData(Improvement.ImprovementSource.Echo, "Sprite Link (Data Sprite)", "echoes|echo||Sprite Link")]
		public void AMetamagicIsFoundWithoutItsChoice(Improvement.ImprovementSource source, string name, string key)
		{
			Metamagic metamagic = new Metamagic(new Character()) { Name = name, SourceType = source };

			Assert.Equal(key, KeyOf(metamagic.Print));
		}

		[Theory]
		[InlineData("Aerodynamic")]
		[InlineData("Aerodynamisch")]
		public void AnAerodynamicGrenadeIsFoundInEveryLanguage(string suffix)
		{
			Character character = new Character();
			string name = "Grenade: Smoke (2050) (" + suffix + ")";
			Gear gear = new Gear(character) { Name = name, Category = "Ammunition" };
			Weapon weapon = NewWeapon(name, "Gear");
			weapon.SetRange("Aerodynamic Grenades");

			Assert.Equal("gears|gear|Ammunition|Grenade: Smoke (2050)", KeyOf(writer => gear.Print(writer, "")));
			Assert.Equal("weapons|weapon|Gear|Grenade: Smoke (2050)", KeyOf(writer => weapon.Print(writer, "")));
		}

		[Theory]
		[InlineData("Cyberware Blades", "SR4", "1", "weapons|weapon|Cyberware Blades|Spur")]
		[InlineData("Cyberware", "SR4", "345", "weapons|weapon|Cyberware Blades|Spur")]
		[InlineData("Cyberware", "SR4", "", "weapons|weapon|Cyberware Blades|Spur")]
		// A natural weapon has the source and page of its power.
		[InlineData("Critter", "SR4", "294", "")]
		[InlineData("Critter", "RC", "345", "")]
		public void ANaturalWeaponNamedLikeAnotherHasNoKey(string category, string source, string page, string key)
		{
			Weapon weapon = NewWeapon("Spur", category);
			weapon.Source = source;
			weapon.Page = page;

			Assert.Equal(key, KeyOf(writer => weapon.Print(writer, "")));
		}

		// With the values its print reads, as frmNaturalWeapon sets them.
		private static Weapon NewWeapon(string name, string category)
		{
			return new Weapon(new Character())
				{ Name = name, Category = category, WeaponType = "Melee", Damage = "1P", AP = "0", Mode = "0", RC = "0", Avail = "0" };
		}

		[Theory]
		[InlineData("Manabolt", "Combat", "SR4", "204", "spells|spell|Combat|Manabolt")]
		[InlineData("Manabolt", "Combat", "SR4", "159", "spells|spell|Combat|Manabolt")]
		[InlineData("Manabolt", "Combat", "SM", "159", "")]
		[InlineData("Manabolt", "Combat", "SM", "1", "")]
		[InlineData("Manabolt", "Health", "SR4", "204", "")]
		[InlineData("Firewater", "Combat", "SM", "1", "spells|spell|Combat|Firewater")]
		[InlineData("Firewater", "Combat", "SM", "159", "")]
		public void ASpellOfTheUsersOwnHasNoKey(string name, string category, string source, string page, string key)
		{
			Spell spell = new Spell(new Character()) { Name = name, Category = category, Source = source, Page = page };

			Assert.Equal(key, KeyOf(spell.Print));
		}

		[Theory]
		[InlineData("", "lifestyles|lifestyle||Middle")]
		[InlineData("Middle", "")]
		public void ALifestyleTheUserBuiltHasNoKey(string aspect, string key)
		{
			Lifestyle lifestyle = new Lifestyle(new Character())
				{ Name = "Middle", Comforts = aspect, Entertainment = aspect, Necessities = aspect, Neighborhood = aspect, Security = aspect };

			Assert.Equal(key, KeyOf(lifestyle.Print));
		}

		private static string KeyOf(Action<XmlTextWriter> print)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml(PrintOf(print));
			return document.DocumentElement["sourceid"].InnerText;
		}

		private static string PrintOf(Action<XmlTextWriter> print)
		{
			using (StringWriter text = new StringWriter())
			{
				print(new XmlTextWriter(text));
				return text.ToString();
			}
		}

		[Fact]
		public void AnUnknownCategoryDoesNotGuessBetweenTwoOfTheSameName()
		{
			Assert.Equal("", CatalogKey.Of("gear.xml", "gears/gear", "Microphone", "Gone"));
		}

		[Fact]
		public void AnEntryWithoutCategoryKeepsTheEmptyPart()
		{
			Assert.Equal("powers|power||Astral Perception",
				CatalogKey.Of("powers.xml", "powers/power", "Astral Perception"));
		}

		[Fact]
		public void ANestedEntryStartsWithTheKeyAroundIt()
		{
			Assert.Equal("metatypes|metatype|Metahuman|Elf|metavariant|Dryad",
				CatalogKey.Of("metatypes.xml", "metatypes/metatype[name = \"Elf\"]/metavariants/metavariant", "Dryad"));
		}

		[Theory]
		[InlineData("No Such Gear")]
		[InlineData("a\"b'c")]
		[InlineData("")]
		public void ANameTheDataLacksHasNoKey(string name)
		{
			Assert.Equal("", CatalogKey.Of("gear.xml", "gears/gear", name));
		}
	}
}
