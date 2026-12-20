using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class MagicPrintTests
	{
		// levels, maxlevel, way of the adept, geas: rating = totalpoints
		[Theory]
		[InlineData(true, 0, false, false, "True 0 False False: 4 = 2")]
		[InlineData(true, 6, true, false, "True 6 True False: 4 = 1.5")]
		[InlineData(true, 0, false, true, "True 0 False True: 4 = 1.5")]
		[InlineData(false, 0, true, true, "False 0 True True: 0 = 0.25")]
		public void APowerPrintsWhatItsPointsAreMadeOf(bool levels, int maximum, bool way, bool geas, string expected)
		{
			Power power = new Power(new Character())
			{
				Name = "Custom", PointsPerLevel = 0.5m, Rating = levels ? 4 : 1,
				LevelsEnabled = levels, MaxLevels = maximum, DiscountedAdeptWay = way, DiscountedGeas = geas,
			};

			XmlNode print = Fixtures.InCulture(Fixtures.Baseline, () => ProbeObjects.Saved(power.Print).DocumentElement);

			Assert.Equal(expected, Texts(print, "levels", "maxlevel", "discountadeptway", "discountgeas") + ": "
				+ print["rating"].InnerText + " = " + Number(print, "totalpoints").ToString("0.##", CultureInfo.InvariantCulture));
		}

		// The flag of a focus in the stack says nothing about the stack.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AStackPrintsItsOwnBond(bool bonded)
		{
			Character character = new Character();
			Gear item = new Gear(character);
			StackedFocus stack = new StackedFocus(character) { Bonded = bonded, GearId = item.InternalId };
			stack.Gear.Add(new Gear(character) { Name = "First", Category = "Foci", MaxRating = 6, Rating = 3, Bonded = !bonded });
			stack.Gear.Add(new Gear(character) { Name = "Second", Category = "Foci", MaxRating = 6, Rating = 1, Bonded = !bonded });

			XmlNode print = ProbeObjects.Saved(stack.Print).DocumentElement;

			Assert.Equal(stack.InternalId + " " + item.InternalId + " " + bonded + " 4", Texts(print, "guid", "gearguid", "bonded", "rating"));
			Assert.Equal(new[] { "First 3 " + stack.InternalId, "Second 1 " + stack.InternalId },
				print.SelectNodes("gears/gear").Cast<XmlNode>().Select(gear => Texts(gear, "name_english", "rating", "parentguid")));
		}

		[Fact]
		public void AFocusWithoutItsGearIsNotPrinted()
		{
			Character character = Fixtures.Load(@"examples\Combat Mage.chum", new RecordingMugshotStore());
			character.Foci.Clear();
			Gear bag = new Gear(character) { Name = "Bag" };
			Gear nested = new Gear(character) { Name = "Nested" };
			Gear stacked = new Gear(character) { Name = "Stacked" };
			bag.Children.Add(nested);
			character.Gear.Add(bag);
			character.Gear.Add(stacked);
			string gone = Guid.NewGuid().ToString();
			foreach (string gear in new[] { bag.InternalId, gone, nested.InternalId })
				character.Foci.Add(new Focus { GearId = gear });
			foreach (string gear in new[] { gone, stacked.InternalId })
				character.StackedFoci.Add(new StackedFocus(character) { GearId = gear });

			XmlDocument print = new XmlDocument();
			print.LoadXml(Fixtures.PrintLoaded(character));

			Assert.Equal(new[] { "focus " + bag.InternalId, "focus " + nested.InternalId, "stackedfocus " + stacked.InternalId },
				print.SelectNodes("/characters/character/foci/*").Cast<XmlNode>().Select(focus => focus.Name + " " + focus["gearguid"].InnerText));
		}

		// - the rules of docs/EXPORT-FORMAT.md, on every print baseline
		// - the one exception raises an attribute above its maximum
		[Fact]
		public void TheRulesOfTheContractHoldForEveryFixture()
		{
			int powers = 0;
			int foci = 0;
			int stacks = 0;
			List<string> dearer = new List<string>();
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				XmlDocument print = new XmlDocument();
				print.Load(Path.Combine(Baselines.Root, Fixtures.Baseline.Name, file));
				XmlNode character = print.SelectSingleNode("/characters/character");

				foreach (XmlNode power in character.SelectNodes("powers/power"))
				{
					decimal rating = power["levels"].InnerText == "True" ? Number(power, "rating") : 1;
					decimal discount = 0.25m * new[] { "discountadeptway", "discountgeas" }.Count(field => power[field].InnerText == "True");
					if (rating * Number(power, "pointsperlevel") * (1 - discount) != Number(power, "totalpoints"))
						dearer.Add(power["name_english"].InnerText);
					powers++;
				}

				foreach (XmlNode focus in character.SelectNodes("foci/focus"))
				{
					Assert.Equal("True " + focus["rating"].InnerText, Texts(GearOf(focus), "bonded", "rating"));
					foci++;
				}

				foreach (XmlNode stack in character.SelectNodes("foci/stackedfocus"))
				{
					XmlNode[] gears = stack.SelectNodes("gears/gear").Cast<XmlNode>().ToArray();
					Assert.Equal("Stacked Focus False", Texts(GearOf(stack), "category_english", "bonded"));
					Assert.Equal(Number(GearOf(stack), "cost"), gears.Sum(gear => Number(gear, "cost")));
					Assert.Equal(Number(stack, "rating"), gears.Sum(gear => Number(gear, "rating")));
					stacks++;
				}
			}

			Assert.Equal(new[] { "Improved Physical Attribute" }, dearer);
			Assert.True(powers > 100 && foci > 20 && stacks > 0, powers + " powers, " + foci + " foci, " + stacks + " stacks");
		}

		private static XmlNode GearOf(XmlNode focus)
		{
			return focus.SelectSingleNode("../../gears//gear[guid = '" + focus["gearguid"].InnerText + "']");
		}

		private static decimal Number(XmlNode parent, string field)
		{
			return decimal.Parse(parent[field].InnerText, CultureInfo.InvariantCulture);
		}

		private static string Texts(XmlNode parent, params string[] fields)
		{
			return string.Join(" ", fields.Select(field => parent[field].InnerText));
		}
	}
}
