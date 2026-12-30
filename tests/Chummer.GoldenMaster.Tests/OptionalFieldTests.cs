using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - custom data may leave these fields out, or write something that is no number
	// - the item is created anyway, with the value it starts with
	[Collection(AppHost.Collection)]
	public class OptionalFieldTests
	{
		private static readonly string[] Written = { null, "", "x", "7" };

		// - in the order of Written
		// - parts of a weapon save some fields only if they differ from the default
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{ "weapon-accessories dicepool", "not saved, not saved, x, 7" },
			{ "weapons ammocategory", ", , x, 7" },
			{ "weapons conceal", "0, 0, 0, 7" },
			{ "weapons fullburst", "10, 10, 10, 7" },
			{ "weapons suppressive", "20, 20, 20, 7" },
			{ "weapon-mods accessorycostmultiplier", "not saved, not saved, not saved, 7" },
			{ "weapon-mods addmode", "not saved, not saved, x, 7" },
			{ "weapon-mods ammobonus", "not saved, not saved, not saved, 7" },
			{ "weapon-mods ammoreplace", "not saved, not saved, x, 7" },
			{ "weapon-mods apbonus", "0, 0, 0, 7" },
			{ "weapon-mods dicepool", "not saved, not saved, x, 7" },
			{ "weapon-mods dvbonus", "0, 0, 0, 7" },
			{ "weapon-mods fullburst", "0, 0, 0, 7" },
			{ "weapon-mods modcostmultiplier", "not saved, not saved, not saved, 7" },
			{ "weapon-mods rangebonus", "0, 0, 0, 7" },
			{ "weapon-mods suppressive", "0, 0, 0, 7" },
			{ "vehicle-mods firewall", "0, 0, 0, 7" },
			{ "vehicle-mods limit", ", , x, 7" },
			{ "vehicle-mods pilot", "0, 0, 0, 7" },
			{ "vehicle-mods response", "0, 0, 0, 7" },
			{ "vehicle-mods signal", "0, 0, 0, 7" },
			{ "vehicle-mods system", "0, 0, 0, 7" },
			{ "vehicles devicerating", "3, 3, 3, 7" },
			{ "commlink armorcapacity", ", , x, 7" },
			{ "commlink cost", ", , x, 7" },
			{ "gear armorcapacity", ", , x, 7" },
			{ "gear avail10", ", , x, 7" },
			{ "gear avail3", ", , x, 7" },
			{ "gear avail6", ", , x, 7" },
			{ "gear capacity", ", , x, 7" },
			{ "gear childavailmodifier", "not saved, not saved, not saved, 7" },
			{ "gear childcostmultiplier", "not saved, not saved, not saved, 7" },
			{ "gear cost", ", , x, 7" },
			{ "gear cost10", ", , x, 7" },
			{ "gear cost3", ", , x, 7" },
			{ "gear cost6", ", , x, 7" },
			{ "gear costfor", "not saved, not saved, not saved, 7" },
			{ "gear firewall", "0, 0, 0, 7" },
			{ "gear minrating", "0, 0, 0, 7" },
			{ "gear response", "0, 0, 0, 7" },
			{ "gear signal", "0, 0, 0, 7" },
			{ "gear system", "0, 0, 0, 7" },
			{ "operating system cost", ", , x, 7" },
		};

		[Theory]
		[InlineData("weapons", "Ares Predator IV", "ammocategory conceal fullburst suppressive")]
		[InlineData("weapon-mods", "Ammo Skip System", "ammobonus ammoreplace accessorycostmultiplier modcostmultiplier "
			+ "addmode fullburst suppressive dvbonus apbonus rangebonus dicepool")]
		[InlineData("weapon-accessories", "Bipod", "dicepool")]
		[InlineData("vehicles", "Dodge Scoot (Scooter)", "devicerating")]
		[InlineData("vehicle-mods", "Ammo Bins", "limit response system firewall signal pilot")]
		[InlineData("gear", "Medkit", "avail3 avail6 avail10 capacity armorcapacity costfor cost cost3 cost6 cost10 minrating "
			+ "signal response system firewall childcostmultiplier childavailmodifier")]
		[InlineData("commlink", "Hermes Ikon", "cost armorcapacity")]
		[InlineData("operating system", "Renraku Ichi", "cost")]
		public void AFieldThatIsNoValueKeepsTheDefault(string list, string name, string fields)
		{
			Dictionary<string, string> values = null;
			FormHost.Result result = FormHost.Shared.Run(list, run =>
			{
				values = fields.Split(' ').ToDictionary(field => list + " " + field, field => string.Join(", ",
					Written.Select(text => (Saved(list, With(CreateBaseline.Record(list == "commlink" || list == "operating system" ? "gear" : list, name), field, text))[field]?.InnerText ?? "not saved"))));
				return null;
			});

			Assert.Null(result.Error);
			PinnedLines.AssertEqual(list, Pinned.Where(entry => entry.Key.StartsWith(list + " "))
				.ToDictionary(entry => entry.Key, entry => entry.Value), values);
		}

		// The data itself is shared by all tests.
		private static XmlNode With(XmlNode record, string field, string text)
		{
			XmlNode copy = record.CloneNode(true);
			ProbeObjects.SetField(copy, field, text);
			return copy;
		}

		private static XmlNode Saved(string list, XmlNode record)
		{
			Character character = new Character();
			switch (list)
			{
				case "weapons":
					return ProbeObjects.Saved(ProbeObjects.NewWeapon(character, record, true).Save).DocumentElement;
				case "weapon-mods":
					return ProbeObjects.Saved(CreateBaseline.NewWeaponMod(record, character).Save).DocumentElement;
				case "weapon-accessories":
					return ProbeObjects.Saved(CreateBaseline.NewWeaponAccessory(record, character).Save).DocumentElement;
				case "vehicles":
					return ProbeObjects.Saved(CreateBaseline.NewVehicle(record, character).Save).DocumentElement;
				case "gear":
				case "commlink":
				case "operating system":
					// Only a holder saves its parts as what they are.
					Gear holder = new Gear(character);
					holder.Children.Add(list == "gear" ? ProbeObjects.NewGear(character, record)
						: CreateBaseline.NewGear(record, character, new TreeNode(), new List<Weapon>()));
					return ProbeObjects.Saved(holder.Save).DocumentElement["children"]["gear"];
				default:
					return ProbeObjects.Saved(CreateBaseline.NewVehicleMod(record, character).Save).DocumentElement;
			}
		}
	}
}
