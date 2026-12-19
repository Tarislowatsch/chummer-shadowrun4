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

			Assert.Contains("<sourceid>gears|gear|Sensor Functions|Microphone</sourceid>", PrintOf(character.Gear[0]));
		}

		private static string PrintOf(Gear gear)
		{
			using (StringWriter text = new StringWriter())
			{
				gear.Print(new XmlTextWriter(text), "");
				return text.ToString();
			}
		}

		[Fact]
		public void AnUnknownCategoryTakesTheFirstOfTheSameName()
		{
			Assert.Equal("gears|gear|Audio Enhancers|Microphone", CatalogKey.Of("gear.xml", "gears/gear", "Microphone", "Gone"));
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
