using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - what the Squad Manager export takes from the print
	[Collection(AppHost.Collection)]
	public class SquadManagerTests
	{
		private const string TwoLoadedWeapons = @"10 Mercs\180th Independent Air Regiment\Airbase Security Officer.xml";
		private const string WithContacts = @"examples\Street Samurai.xml";

		// - one pass over all prints: every one of them runs the stylesheet
		[Fact]
		public void EveryPrintKeepsItsSkillsAndItsLoadedAmmunition()
		{
			int grouped = 0;
			int loaded = 0;
			foreach (string file in Baselines.Files(Fixtures.Baseline))
			{
				XmlDocument print = PrintContractTests.Read(file);
				XmlDocument export = PrintContractTests.ToSquadManager(print);

				string[] skills = SkillsOf(print);
				Assert.True(skills.SequenceEqual(ExportedSkills(export)), file + ": " + string.Join(", ", skills)
					+ "\nexported: " + string.Join(", ", ExportedSkills(export)));
				string[] weapons = LoadedWeaponsOf(print);
				Assert.True(weapons.SequenceEqual(ExportedLoads(export)), file + ": " + string.Join(", ", weapons)
					+ "\nexported: " + string.Join(", ", ExportedLoads(export)));
				Assert.Empty(export.SelectNodes("//text()[. = 'NaN']"));

				grouped += Nodes(export, "/Shadowrun/Character/Skills/Skill/Group/Skill").Count();
				loaded += weapons.Length;
			}

			Assert.True(grouped > 1500, "Only " + grouped + " grouped skills");
			Assert.True(loaded > 50, "Only " + loaded + " loaded weapons");
		}

		// - the rounds in a weapon count for the ammunition, in whatever slot they are
		[Fact]
		public void TheAmountHasTheRoundsOfEverySlot()
		{
			XmlDocument print = PrintContractTests.Read(TwoLoadedWeapons);
			XmlNode weapon = print.SelectNodes("//weapons/weapon[ammoslot1_guid != '']")[0];
			string guid = weapon["ammoslot1_guid"].InnerText;
			XmlNode ammo = print.SelectSingleNode("/characters/character/gears/gear[guid = '" + guid + "']");
			ammo["qty"].InnerText = "100";
			foreach (XmlNode other in print.SelectNodes("//weapons/weapon[ammoslot1_guid = '" + guid + "']"))
				other["ammoslot1_guid"].InnerText = "";
			weapon["activeammoslot"].InnerText = "3";
			for (int slot = 1; slot <= 4; slot++)
			{
				weapon["ammoslot" + slot + "_guid"].InnerText = guid;
				weapon["ammoslot" + slot + "_remaining"].InnerText = slot.ToString();
			}

			XmlDocument export = PrintContractTests.ToSquadManager(print);

			string id = IdOf(guid);
			Assert.Equal("110", Nodes(export, "//Ammunition").Single(node => node.Attributes["id"].Value == id)["Amount"].InnerText);
			Assert.Equal(new[] { "3" }, Nodes(export, "//AmmunitionLoaded").Where(node => node.InnerText == id)
				.Select(node => node.Attributes["remaining"].Value));
		}

		[Theory]
		[InlineData("3", "3", null)]
		[InlineData("3 (2)", "3", "5")]
		public void AContactHasItsGroupValueApart(string printed, string connection, string modified)
		{
			XmlDocument print = PrintContractTests.Read(WithContacts);
			print.SelectSingleNode("//contacts/contact/connection").InnerText = printed;

			XmlNode contact = Nodes(PrintContractTests.ToSquadManager(print), "//Contact").First();

			Assert.Equal(connection, contact.Attributes["connection"].Value);
			Assert.Equal(modified, contact.Attributes["modifiedConnection"]?.Value);
		}

		// - "name rating", with the group in front for a grouped skill
		private static string[] SkillsOf(XmlDocument print)
		{
			return print.SelectNodes("/characters/character/skills/skill[rating > 0]").Cast<XmlNode>()
				.Where(skill => skill["skillcategory_english"].InnerText.EndsWith("Active"))
				.Select(skill => (skill["grouped"].InnerText == "True" ? skill["skillgroup"].InnerText + "/" : "")
					+ skill["name"].InnerText + " " + skill["rating"].InnerText)
				.OrderBy(skill => skill, StringComparer.Ordinal).ToArray();
		}

		private static string[] ExportedSkills(XmlDocument export)
		{
			return Nodes(export, "/Shadowrun/Character/Skills/Skill").SelectMany(skill => skill["Group"] == null
					? new[] { NameOf(skill) + " " + skill["Rank"].InnerText }
					: skill["Group"].ChildNodes.Cast<XmlNode>()
						.Select(member => NameOf(skill) + "/" + NameOf(member) + " " + skill["Rank"].InnerText))
				.OrderBy(skill => skill, StringComparer.Ordinal).ToArray();
		}

		// - "weapon: ammunition remaining", only for ammunition the export lists
		private static string[] LoadedWeaponsOf(XmlDocument print)
		{
			Dictionary<string, string> ammunition = print.SelectNodes("/characters/character/gears/gear").Cast<XmlNode>()
				.Where(gear => gear["name_english"].InnerText.StartsWith("Ammo:"))
				.ToDictionary(gear => gear["guid"].InnerText, gear => gear["name_english"].InnerText.Substring(6));
			return print.SelectNodes("/characters/character/weapons/weapon[type != 'Melee' and category_english != 'Gear']")
				.Cast<XmlNode>()
				.Where(weapon => ammunition.ContainsKey(weapon["ammoslot1_guid"].InnerText))
				.Select(weapon => weapon["name"].InnerText + ": " + ammunition[weapon["ammoslot1_guid"].InnerText]
					+ " " + weapon["ammoslot1_remaining"].InnerText).ToArray();
		}

		// - Single: the id of a loaded weapon names exactly one ammunition
		private static string[] ExportedLoads(XmlDocument export)
		{
			return Nodes(export, "//AmmunitionLoaded").Select(load => NameOf(load.ParentNode) + ": "
				+ NameOf(Nodes(export, "//Ammunition").Single(ammo => ammo.Attributes["id"].Value == load.InnerText))
				+ " " + load.Attributes["remaining"].Value).ToArray();
		}

		// - the digits the export makes of the first part of a guid
		private static string IdOf(string guid)
		{
			return string.Concat(guid.Split('-')[0].Select(digit =>
				char.IsDigit(digit) ? digit : (char)('1' + char.ToLowerInvariant(digit) - 'a')));
		}

		private static string NameOf(XmlNode node)
		{
			return (node.Attributes["name"] ?? node.Attributes["Name"]).Value;
		}

		// - the export has a default namespace, the paths here leave it out
		private static IEnumerable<XmlNode> Nodes(XmlDocument export, string path)
		{
			XmlNamespaceManager names = new XmlNamespaceManager(export.NameTable);
			names.AddNamespace("s", export.DocumentElement.NamespaceURI);
			return export.SelectNodes(Regex.Replace(path, "(?<=/)(?=[A-Z])", "s:"), names)
				.Cast<XmlNode>();
		}
	}
}
