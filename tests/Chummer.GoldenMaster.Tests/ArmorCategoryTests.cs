using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class ArmorCategoryTests
	{
		// A custom armor can have a category the data does not list.
		[Fact]
		public void AnUnlistedCategoryKeepsItsNameInATranslation()
		{
			Assert.Equal(new[] { "Panzerung", "Homemade" },
				TranslatedLoad.InLanguage<Probe>("de", probe => probe.Categories()));
		}

		public sealed class Probe : LanguageWorker
		{
			public string[] Categories()
			{
				XmlNode listed = CreateBaseline.Record("armor", "Armor Jacket");
				XmlNode unlisted = listed.Clone();
				unlisted["category"].InnerText = "Homemade";
				return new[] { Category(listed), Category(unlisted) };
			}

			private static string Category(XmlNode node)
			{
				return CreateBaseline.NewArmor(node, new Character()).DisplayCategory;
			}
		}
	}
}
