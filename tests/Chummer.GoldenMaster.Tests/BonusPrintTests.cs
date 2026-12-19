using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class BonusPrintTests
	{
		private const string Bonus =
			"<bonus unique=\"a\"><selecttext /><specificskill precedence=\"2\"><name>Dodge</name><bonus>Rating div 2</bonus></specificskill></bonus>";

		private static readonly IReadOnlyDictionary<string, Action<Character, XmlNode, XmlTextWriter>> Prints =
			new Dictionary<string, Action<Character, XmlNode, XmlTextWriter>>(StringComparer.Ordinal)
			{
				{ "armor", (character, bonus, writer) => new Armor(character) { Avail = "0", Cost = 0, Bonus = bonus }.Print(writer) },
				{ "armormod", (character, bonus, writer) => new ArmorMod(character) { Avail = "0", Cost = "0", Bonus = bonus }.Print(writer, "") },
				{ "commlink", (character, bonus, writer) => new Commlink(character) { Bonus = bonus }.Print(writer, "") },
				{ "critterpower", (character, bonus, writer) => new CritterPower(character) { Bonus = bonus }.Print(writer) },
				{ "cyberware", (character, bonus, writer) => new Cyberware(character) { ESS = "0", Avail = "0", Cost = "0", Bonus = bonus }.Print(writer, "") },
				{ "gear", (character, bonus, writer) => new Gear(character) { Bonus = bonus }.Print(writer, "") },
				{ "metamagic", (character, bonus, writer) => new Metamagic(character) { Bonus = bonus }.Print(writer) },
				{ "operating system", (character, bonus, writer) => new OperatingSystem(character) { Bonus = bonus }.Print(writer, "") },
				{ "power", (character, bonus, writer) => new Power(character) { Bonus = bonus }.Print(writer) },
				{ "vehicle mod", (character, bonus, writer) => new VehicleMod(character) { Avail = "0", Cost = "0", Bonus = bonus }.Print(writer, "") },
			};

		public static TheoryData<string> Kinds()
		{
			TheoryData<string> kinds = new TheoryData<string>();
			foreach (string kind in Prints.Keys)
				kinds.Add(kind);
			return kinds;
		}

		[Theory]
		[MemberData(nameof(Kinds))]
		public void TheBonusIsPrintedUnchanged(string kind)
		{
			Assert.Equal(Bonus, Print(kind, Node(Bonus))["bonus"].OuterXml);
		}

		[Theory]
		[MemberData(nameof(Kinds))]
		public void AnEntryWithoutABonusHasNoBlock(string kind)
		{
			Assert.Null(Print(kind, null)["bonus"]);
			Assert.Null(Print(kind, Node("<bonus />"))["bonus"]);
		}

		[Fact]
		public void TheWeaponBonusAgreesWithTheFlatFields()
		{
			XmlNode[] blocks = XmlManager.Instance.Load("gear.xml").SelectNodes("/chummer/gears/gear/weaponbonus").Cast<XmlNode>().ToArray();

			Assert.NotEmpty(blocks);
			foreach (XmlNode block in blocks)
			{
				XmlNode print = Print(writer => new Gear(new Character()) { WeaponBonus = block }.Print(writer, ""));
				Assert.Equal(block.OuterXml, print["weaponbonus"].OuterXml);
				AssertFlatFieldsAgree(print);
			}
		}

		// A save can hold a block the data files have changed since.
		[Fact]
		public void TheWeaponBonusOfEveryFixtureAgreesWithTheFlatFields()
		{
			int found = 0;
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				XmlDocument print = new XmlDocument();
				print.Load(Path.Combine(Baselines.Root, Fixtures.Baseline.Name, file));
				foreach (XmlNode gear in print.SelectNodes("//gear[weaponbonus or weaponbonusap]"))
				{
					AssertFlatFieldsAgree(gear);
					found++;
				}
			}

			Assert.True(found > 50, "Only " + found + " gear entries change a weapon");
		}

		// - DV, AP, ChangeDamage and Damage of the exported ammunition
		// - the stylesheet reads the block, not the flat fields
		[Theory]
		[InlineData("<damage>1</damage><ap>-1</ap>", "1 -1  Bullets")]
		[InlineData("<damage>2</damage><damagetype>P(f)</damagetype><ap>5</ap>", "2 5 changeToPhysical FlechetteOnly")]
		[InlineData("<damagereplace>6S(e)</damagereplace><apreplace>-half</apreplace>", "6 0 changeToStun Electrical")]
		public void TheSquadManagerGetsTheWeaponBonus(string block, string expected)
		{
			Character character = Fixtures.Load(@"examples\Street Samurai.chum", new RecordingMugshotStore());
			character.Gear.Clear();
			character.Gear.Add(new Gear(character) { Name = "Ammo: Test", Category = "Ammunition", WeaponBonus = Node("<weaponbonus>" + block + "</weaponbonus>") });
			XmlDocument print = new XmlDocument();
			print.LoadXml(Fixtures.PrintLoaded(character));

			XmlDocument export = new XmlDocument();
			export.LoadXml(ExportStylesheet.Transform(Path.Combine(Fixtures.RepoRoot, "Chummer", "export", "Squad Manager.xsl"), print));

			Assert.Equal(expected, string.Join(" ", new[] { "DV", "AP", "ChangeDamage", "Damage" }.Select(field =>
				export.SelectSingleNode("//*[local-name() = 'Ammunition']/*[local-name() = '" + field + "']")?.InnerText)));
		}

		private static void AssertFlatFieldsAgree(XmlNode gear)
		{
			XmlNode block = gear["weaponbonus"];
			Assert.Equal(Text(block, "damagereplace") ?? Signed((Text(block, "damage") ?? "0") + Text(block, "damagetype")),
				gear["weaponbonusdamage_english"].InnerText);
			Assert.Equal(Text(block, "apreplace") ?? Signed(Text(block, "ap") ?? "0"), gear["weaponbonusap"].InnerText);
		}

		private static string Text(XmlNode block, string field)
		{
			return block[field]?.InnerText;
		}

		private static string Signed(string value)
		{
			return value.StartsWith("-", StringComparison.Ordinal) ? value : "+" + value;
		}

		private static XmlNode Node(string xml)
		{
			XmlDocument document = new XmlDocument();
			document.LoadXml(xml);
			return document.DocumentElement;
		}

		private static XmlNode Print(string kind, XmlNode bonus)
		{
			return Print(writer => Prints[kind](new Character(), bonus, writer));
		}

		private static XmlNode Print(Action<XmlTextWriter> print)
		{
			using (StringWriter text = new StringWriter())
			{
				print(new XmlTextWriter(text));
				return Node(text.ToString());
			}
		}
	}
}
