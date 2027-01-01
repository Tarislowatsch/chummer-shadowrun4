using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What the dialogs for qualities, metamagics, echoes and powers refuse, and the reasons they show.
	[Collection(AppHost.Collection)]
	public class RequirementDialogTests
	{
		private const string Accepted = "accepted";

		private static readonly Dictionary<string, Action<Character>> Characters = new Dictionary<string, Action<Character>>
		{
			{ "human", character => { } },
			{ "ork", character => character.Metatype = "Ork" },
			{ "oni", character => { character.Metatype = "Ork"; character.Metavariant = "Oni"; } },
			{ "mutant", character => character.MetatypeCategory = "Mutant Critters" },
			{ "adept", character => LearnedItems.AddQuality(character, "Adept") },
			{ "SURGE", character => LearnedItems.AddQuality(character, "Changeling (Class I SURGE)") },
			{ "metagenetic", character => LearnedItems.AddQuality(character, "Astral Sight") },
			{ "ignores rules", character =>
				{
					character.IgnoreRules = true;
					LearnedItems.AddQuality(character, "Adept");
					character.Qualities.Add(new Quality(character) { Name = Probe });
				} },
			{ "drake", character => LearnedItems.AddQuality(character, "Drake") },
			{ "adept drake", character => { LearnedItems.AddQuality(character, "Adept"); LearnedItems.AddQuality(character, "Drake"); } },
			{ "speaker", character => character.Qualities.Add(new Quality(character) { Name = "The Speaker's Way" }) },
			{ "free spirit", character => character.Metatype = "Free Spirit" },
			{ "invoker", character => Learn(character, "Invoking") },
			{ "blood mage", character => Learn(character, "Invoking", "Sacrifice") },
			{ "overclocker", character => Learn(character, "Resonance Link", "Overclocking") },
			{ "stranger", character => character.Qualities.Add(new Quality(character) { Name = "From a custom file" }) },
			{ "has it", character => character.Qualities.Add(new Quality(character) { Name = Probe }) },
			{ "499 karma", character => Earn(character, 499) },
			{ "500 karma", character => Earn(character, 500) },
			{ "essence 3", character => character.ESS.MetatypeMaximum = 3 },
			{ "essence 2.9", character => { character.ESS.MetatypeMaximum = 3; FinishProbe.AddEssenceCost(character, "0.1"); } },
			{ "pistols 2", character => SkillForms.Skill(character, "Pistols").Rating = 2 },
			{ "pistols 3", character => SkillForms.Skill(character, "Pistols").Rating = 3 },
			{ "body 4", character => character.BOD.Value = 4 },
			{ "body 3 + 2 resistance", character =>
				{
					character.BOD.Value = 3;
					character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.DamageResistance,
						"", "", 2, Improvement.ImprovementSource.Custom, Probe, true));
				} },
			{ "one per attribute", character =>
				{
					int value = 1;
					foreach (string code in BuildPointCalculator.AllAttributes)
						character.GetAttribute(code).Value = value++;
				} },
			{ "groups 3", character => SetGroups(character, 1) },
			{ "groups 4", character => SetGroups(character, 2) },
			{ "no firearms group", character =>
				{
					SetGroups(character, 2);
					character.SkillGroups.Remove(SkillForms.Group(character, "Firearms"));
				} },
			{ "notorious", character => { character.StreetCred = 1; character.Notoriety = 2; } },
			{ "known", character => { character.StreetCred = 2; character.Notoriety = 2; } },
			{ "implant", character => AddImplant(character, "Implant", "Left") },
			{ "two implants", character => { AddImplant(character, "Implant", "Left"); AddImplant(character, "Implant", "Right"); } },
			{ "implant in implant", character =>
				AddImplant(character, "Holder", "").Children.Add(new Cyberware(character) { Name = "Implant" }) },
		};

		// Its entry in the data gives way to the one under test.
		private const string Probe = "Aptitude";

		// "character | requirements" -> the message, or that the dialog closed with the quality.
		private static readonly Dictionary<string, string> Pinned = new Dictionary<string, string>
		{
			{ "499 karma | <required><allof><careerkarma>500</careerkarma></allof></required>", "'Quality Requirement' [OK] [ All of: \tAt least 500 Career Karma] -> OK" },
			{ "500 karma | <required><allof><careerkarma>500</careerkarma></allof></required>", "accepted" },
			{ "adept | <forbidden><oneof><metagenetic /></oneof></forbidden>", "accepted" },
			{ "adept | <forbidden><oneof><quality>Magician</quality><quality>Adept</quality></oneof></forbidden>", "'Quality Restriction' [OK] [ \tAdept] -> OK" },
			{ "adept | <required><allof><quality>Magician</quality><quality>Adept</quality></allof></required>", "'Quality Requirement' [OK] [ All of: \tMagician] -> OK" },
			{ "adept | <required><oneof><quality>Magician</quality><quality>Adept</quality></oneof></required>", "accepted" },
			{ "body 3 + 2 resistance | <required><allof><damageresistance>5</damageresistance></allof></required>", "accepted" },
			{ "body 3 + 2 resistance | <required><allof><damageresistance>6</damageresistance></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "body 4 | <required><allof><attribute><name>BOD</name></attribute></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "body 4 | <required><allof><attribute><name>BOD</name><total>4</total></attribute></allof></required>", "accepted" },
			{ "body 4 | <required><allof><attribute><name>BOD</name><total>5</total></attribute></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "essence 2.9 | <required><allof><ess>-3.0</ess></allof></required>", "accepted" },
			{ "essence 2.9 | <required><allof><ess>3.0</ess></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "essence 3 | <required><allof><ess>-3.0</ess></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "essence 3 | <required><allof><ess>3.0</ess></allof></required>", "accepted" },
			{ "groups 3 | <required><allof><skillgrouptotal><skillgroups>Athletics+Firearms</skillgroups><val>4</val></skillgrouptotal></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "groups 4 | <required><allof><skillgrouptotal><skillgroups>Athletics+Firearms</skillgroups><val>4</val></skillgrouptotal></allof></required>", "accepted" },
			{ "no firearms group | <required><allof><skillgrouptotal><skillgroups>Athletics+Firearms</skillgroups><val>4</val></skillgrouptotal></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "has it | ", "'Quality Limit' [OK] [This Quality cannot be taken more than once.] -> OK" },
			{ "has it | <limit>no</limit>", "accepted" },
			{ "human | <forbidden><oneof><quality>Adept</quality><metatype>Ork</metatype><metavariant>Oni</metavariant><metagenetic /></oneof></forbidden>", "accepted" },
			{ "human | <forbidden><oneof><unknown /></oneof></forbidden>", "accepted" },
			{ "human | <required><allof><inherited /></allof></required>", "'Quality Requirement' [OK] [ All of: \tMust be gained through Metatype] -> OK" },
			{ "human | <required><allof><quality>Adept</quality><metatypecategory>Mutant Critters</metatypecategory></allof></required>", "'Quality Requirement' [OK] [ All of: \tAdept \tMutant Critters] -> OK" },
			{ "human | <required><allof><unknown /></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "human | <required><oneof><quality>Adept</quality><metatype>Ork</metatype><metavariant>Oni</metavariant><inherited /></oneof></required>", "'Quality Requirement' [OK] [ One of: \tAdept \tOrk \tOni \tMust be gained through Metatype] -> OK" },
			{ "human | <required><oneof><quality>Adept</quality><metatypecategory>Mutant Critters</metatypecategory><metatype>A.I.</metatype></oneof></required>", "'Quality Requirement' [OK] [ One of: \tAdept \tMutant Critters \tA.I.] -> OK" },
			{ "human | <required><oneof><quality>None</quality><metatype>None</metatype><metatypecategory>None</metatypecategory></oneof></required>", "'Quality Requirement' [OK] [ One of: \tNone \tNone \tNone] -> OK" },
			{ "human | <required><oneof><unknown /></oneof></required>", "'Quality Requirement' [OK] [ One of:] -> OK" },
			{ "ignores rules | <forbidden><oneof><quality>Adept</quality></oneof></forbidden>", "accepted" },
			{ "implant in implant | <required><allof><cyberwares><cyberwareplugin>Implant</cyberwareplugin><count>1</count></cyberwares></allof></required>", "accepted" },
			{ "implant | <required><allof><cyberwares><bioware>Impl</bioware><count>1</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "implant | <required><allof><cyberwares><bioware>Implant</bioware><count>1</count></cyberwares></allof></required>", "accepted" },
			{ "implant | <required><allof><cyberwares><biowarecontains select=\"Left\">Impl</biowarecontains><count>1</count></cyberwares></allof></required>", "accepted" },
			{ "implant | <required><allof><cyberwares><biowarecontains select=\"Right\">Impl</biowarecontains><count>1</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "implant | <required><allof><cyberwares><cyberware select=\"Left\">Implant</cyberware><count>1</count></cyberwares></allof></required>", "accepted" },
			{ "implant | <required><allof><cyberwares><cyberware select=\"Right\">Implant</cyberware><count>1</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "implant | <required><allof><cyberwares><cyberware>Impl</cyberware><count>1</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "implant | <required><allof><cyberwares><cyberware>Implant</cyberware><count>1</count></cyberwares></allof></required>", "accepted" },
			{ "implant | <required><allof><cyberwares><cyberware>Implant</cyberware><count>2</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "implant | <required><allof><cyberwares><cyberwarecontains select=\"Right\">Impl</cyberwarecontains><count>1</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "implant | <required><allof><cyberwares><cyberwarecontains>Impl</cyberwarecontains><count>1</count></cyberwares></allof></required>", "accepted" },
			{ "implant | <required><allof><cyberwares><cyberwarecontains>Impl</cyberwarecontains><cyberwarecontains>Impl</cyberwarecontains><count>2</count></cyberwares></allof></required>", "accepted" },
			{ "implant | <required><allof><cyberwares><cyberwareplugin>Implant</cyberwareplugin><count>1</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "known | <required><allof><streetcredvsnotoriety /></allof></required>", "accepted" },
			{ "metagenetic | <forbidden><oneof><metagenetic /></oneof></forbidden>", "'Quality Restriction' [OK] [ \tAstral Sight] -> OK" },
			{ "mutant | <forbidden><oneof><metatypecategory>Mutant Critters</metatypecategory></oneof></forbidden>", "'Quality Restriction' [OK] [ \tMutant Critters] -> OK" },
			{ "mutant | <required><oneof><metatypecategory>Mutant Critters</metatypecategory></oneof></required>", "accepted" },
			{ "notorious | <required><allof><streetcredvsnotoriety /></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "oni | <forbidden><oneof><metatype>Ork</metatype><metavariant>Oni</metavariant></oneof></forbidden>", "'Quality Restriction' [OK] [ \tOrk \tOni] -> OK" },
			{ "oni | <required><allof><metatype>Ork</metatype><metavariant>Oni</metavariant></allof></required>", "accepted" },
			{ "oni | <required><oneof><metavariant>Oni</metavariant></oneof></required>", "accepted" },
			{ "ork | <required><allof><metatype>Ork</metatype><metavariant>Oni</metavariant></allof></required>", "'Quality Requirement' [OK] [ All of: \tOni] -> OK" },
			{ "ork | <required><oneof><metatype>Elf</metatype><metatype>Ork</metatype></oneof></required>", "accepted" },
			{ "ork | <required><oneof><metatype>Ork</metatype></oneof><allof><metavariant>Oni</metavariant></allof></required>", "'Quality Requirement' [OK] [ All of: \tOni] -> OK" },
			{ "pistols 2 | <required><allof><skill><name>Pistols</name><val>3</val></skill></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "pistols 3 | <required><allof><skill><name>Pistols</name><val>3</val></skill></allof></required>", "accepted" },
			{ "two implants | <required><allof><cyberwares><cyberware select=\"Right\">Implant</cyberware><count>1</count></cyberwares></allof></required>", "accepted" },
			{ "two implants | <required><allof><cyberwares><cyberware>Implant</cyberware><count>2</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
			{ "two implants | <required><allof><cyberwares><cyberwarecategory>Cyberlimb</cyberwarecategory><count>2</count></cyberwares></allof></required>", "accepted" },
			{ "two implants | <required><allof><cyberwares><cyberwarecategory>Eyeware</cyberwarecategory><count>1</count></cyberwares></allof></required>", "'Quality Requirement' [OK] [ All of:] -> OK" },
		};

		private static readonly string[] Cases =
		{
			"has it | ",
			"has it | <limit>no</limit>",
			"ignores rules | <forbidden><oneof><quality>Adept</quality></oneof></forbidden>",
			"human | <forbidden><oneof><quality>Adept</quality><metatype>Ork</metatype><metavariant>Oni</metavariant><metagenetic /></oneof></forbidden>",
			"adept | <forbidden><oneof><quality>Magician</quality><quality>Adept</quality></oneof></forbidden>",
			"oni | <forbidden><oneof><metatype>Ork</metatype><metavariant>Oni</metavariant></oneof></forbidden>",
			"mutant | <forbidden><oneof><metatypecategory>Mutant Critters</metatypecategory></oneof></forbidden>",
			"adept | <forbidden><oneof><metagenetic /></oneof></forbidden>",
			"metagenetic | <forbidden><oneof><metagenetic /></oneof></forbidden>",
			Any("human", "<quality>Adept</quality><metatype>Ork</metatype><metavariant>Oni</metavariant><inherited />"),
			Any("human", "<quality>Adept</quality><metatypecategory>Mutant Critters</metatypecategory><metatype>A.I.</metatype>"),
			Any("adept", "<quality>Magician</quality><quality>Adept</quality>"),
			Any("ork", "<metatype>Elf</metatype><metatype>Ork</metatype>"),
			Any("mutant", "<metatypecategory>Mutant Critters</metatypecategory>"),
			Any("oni", "<metavariant>Oni</metavariant>"),
			All("adept", "<quality>Magician</quality><quality>Adept</quality>"),
			All("ork", "<metatype>Ork</metatype><metavariant>Oni</metavariant>"),
			All("oni", "<metatype>Ork</metatype><metavariant>Oni</metavariant>"),
			All("human", "<quality>Adept</quality><metatypecategory>Mutant Critters</metatypecategory>"),
			All("human", "<inherited />"),
			All("human", "<unknown />"),
			Any("human", "<unknown />"),
			Any("human", "<quality>None</quality><metatype>None</metatype><metatypecategory>None</metatypecategory>"),
			"human | <forbidden><oneof><unknown /></oneof></forbidden>",
			"ork | <required><oneof><metatype>Ork</metatype></oneof><allof><metavariant>Oni</metavariant></allof></required>",
			All("499 karma", "<careerkarma>500</careerkarma>"),
			All("500 karma", "<careerkarma>500</careerkarma>"),
			All("essence 3", "<ess>-3.0</ess>"),
			All("essence 2.9", "<ess>-3.0</ess>"),
			All("essence 3", "<ess>3.0</ess>"),
			All("essence 2.9", "<ess>3.0</ess>"),
			All("pistols 2", "<skill><name>Pistols</name><val>3</val></skill>"),
			All("pistols 3", "<skill><name>Pistols</name><val>3</val></skill>"),
			All("body 4", "<attribute><name>BOD</name><total>4</total></attribute>"),
			All("body 4", "<attribute><name>BOD</name><total>5</total></attribute>"),
			All("body 4", "<attribute><name>BOD</name></attribute>"),
			All("body 3 + 2 resistance", "<damageresistance>5</damageresistance>"),
			All("body 3 + 2 resistance", "<damageresistance>6</damageresistance>"),
			All("groups 3", "<skillgrouptotal><skillgroups>Athletics+Firearms</skillgroups><val>4</val></skillgrouptotal>"),
			All("groups 4", "<skillgrouptotal><skillgroups>Athletics+Firearms</skillgroups><val>4</val></skillgrouptotal>"),
			All("no firearms group", "<skillgrouptotal><skillgroups>Athletics+Firearms</skillgroups><val>4</val></skillgrouptotal>"),
			All("notorious", "<streetcredvsnotoriety />"),
			All("known", "<streetcredvsnotoriety />"),
			All("implant", Implants(1, "<cyberware>Implant</cyberware>")),
			All("implant", Implants(2, "<cyberware>Implant</cyberware>")),
			All("two implants", Implants(2, "<cyberware>Implant</cyberware>")),
			All("implant", Implants(1, "<cyberware select=\"Left\">Implant</cyberware>")),
			All("implant", Implants(1, "<cyberware select=\"Right\">Implant</cyberware>")),
			All("two implants", Implants(1, "<cyberware select=\"Right\">Implant</cyberware>")),
			All("implant", Implants(1, "<cyberware>Impl</cyberware>")),
			All("implant", Implants(1, "<bioware>Implant</bioware>")),
			All("implant", Implants(1, "<bioware>Impl</bioware>")),
			All("implant", Implants(1, "<cyberwarecontains>Impl</cyberwarecontains>")),
			All("implant", Implants(1, "<cyberwarecontains select=\"Right\">Impl</cyberwarecontains>")),
			All("implant", Implants(2, "<cyberwarecontains>Impl</cyberwarecontains><cyberwarecontains>Impl</cyberwarecontains>")),
			All("implant", Implants(1, "<biowarecontains select=\"Left\">Impl</biowarecontains>")),
			All("implant", Implants(1, "<biowarecontains select=\"Right\">Impl</biowarecontains>")),
			All("implant", Implants(1, "<cyberwareplugin>Implant</cyberwareplugin>")),
			All("implant in implant", Implants(1, "<cyberwareplugin>Implant</cyberwareplugin>")),
			All("two implants", Implants(2, "<cyberwarecategory>Cyberlimb</cyberwarecategory>")),
			All("two implants", Implants(1, "<cyberwarecategory>Eyeware</cyberwarecategory>")),
		};

		private static string Any(string character, string conditions)
		{
			return character + " | <required><oneof>" + conditions + "</oneof></required>";
		}

		private static string All(string character, string conditions)
		{
			return character + " | <required><allof>" + conditions + "</allof></required>";
		}

		private static string Implants(int count, string names)
		{
			return "<cyberwares>" + names + "<count>" + count + "</count></cyberwares>";
		}

		[Fact]
		public void TheQualityDialogChecksEveryKindOfRequirement()
		{
			PinnedLines.AssertEqual("Answers of the quality dialog differ from the pin", Pinned,
				Cases.ToDictionary(entry => entry, entry => Ask(entry)));
		}

		// Each attribute has its own value: a swapped one changes the total.
		[Theory]
		[InlineData("BOD", 1)]
		[InlineData("AGI", 2)]
		[InlineData("REA", 3)]
		[InlineData("STR", 4)]
		[InlineData("CHA", 5)]
		[InlineData("INT", 6)]
		[InlineData("LOG", 7)]
		[InlineData("WIL", 8)]
		[InlineData("EDG", 9)]
		[InlineData("MAG", 10)]
		[InlineData("RES", 11)]
		[InlineData("WIL+INT", 14)]
		public void ATotalCountsTheGivenAttributes(string attributes, int total)
		{
			Assert.Equal(Accepted, Ask(Total(attributes, total)));
			Assert.NotEqual(Accepted, Ask(Total(attributes, total + 1)));
		}

		private static string Total(string attributes, int total)
		{
			return All("one per attribute", "<attributetotal><attributes>" + attributes + "</attributes><val>" + total
				+ "</val></attributetotal>");
		}

		[Fact]
		public void AQualityFromAMissingCustomFileIsNotMetagenetic()
		{
			Assert.Equal(Accepted, Ask("stranger | <forbidden><oneof><metagenetic /></oneof></forbidden>"));
		}

		// The quality a swap gives up does not stand in the way of the new one.
		[Theory]
		[InlineData("Adept", Accepted)]
		[InlineData("Magician", "Quality Restriction")]
		public void ASwapIgnoresTheOldQuality(string ignored, string expected)
		{
			string answer = Ask("adept | <forbidden><oneof><quality>Adept</quality></oneof></forbidden>",
				form => form.IgnoreQuality = ignored);

			Assert.Contains(expected, answer);
		}

		// The box for metagenetic qualities shows up for those who may have them.
		[Theory]
		[InlineData("human", false)]
		[InlineData("SURGE", true)]
		[InlineData("mutant", true)]
		public void TheListOffersWhatTheCharacterMayHave(string character, bool metagenetic)
		{
			using (frmSelectQuality form = new frmSelectQuality(NewCharacter(character)))
			{
				string offer = Show(form, () =>
				{
					FormHost.ControlField<ComboBox>(form, "cboCategory").SelectedValue = "Positive";
					FormHost.ControlField<TextBox>(form, "txtSearch").Text = "360-degree";
					return string.Join(",", FormHost.ListItems(FormHost.ControlField<ListBox>(form, "lstQualities")).Select(item => item.Value))
						+ "|" + FormHost.ControlField<CheckBox>(form, "chkMetagenetic").Visible;
				});
				Assert.Equal((metagenetic ? "360-degree Eyesight" : "") + "|" + metagenetic, offer);
			}
		}

		private static readonly Dictionary<string, string> PinnedMagic = new Dictionary<string, string>
		{
			{ "adept | metamagic | Dragonspeech", "'Metamagic Requirement' [OK] [ All of: \tDrake] -> OK" },
			{ "blood mage | metamagic | Invoking Blood Spirits", "accepted" },
			{ "drake | metamagic | Dragonspeech", "accepted" },
			{ "free spirit | metamagic | Free Spirit Power Point", "accepted" },
			{ "human | echo | Mesh Reality", "'Echo Requirement' [OK] [ All of: \tMultiprocessing] -> OK" },
			{ "human | metamagic | Dragonspeech", "'Metamagic Requirement' [OK] [ All of: \tDrake] -> OK" },
			{ "human | metamagic | Free Spirit Power Point", "'Metamagic Requirement' [OK] [ All of: \tFree Spirit] -> OK" },
			{ "human | metamagic | Patronage", "accepted" },
			{ "human | metamagic | Shielding", "accepted" },
			{ "human | power | Confidence Man", "'Power Requirement' [OK] [ \tThe Speaker's Way] -> OK" },
			{ "human | power | Cool Resolve", "accepted" },
			{ "human | power | Natural Survivors (Street Skills)", "'Power Requirement' [OK] [ \tThe Totem's Way] -> OK" },
			{ "ignores rules | metamagic | Dragonspeech", "accepted" },
			{ "ignores rules | power | Confidence Man", "'Power Requirement' [OK] [ \tThe Speaker's Way] -> OK" },
			{ "invoker | metamagic | Invoking Blood Spirits", "'Metamagic Requirement' [OK] [ All of: \tSacrifice] -> OK" },
			{ "overclocker | echo | Mesh Reality", "'Echo Requirement' [OK] [ All of: \tMultiprocessing] -> OK" },
			{ "overclocker | echo | Resonance Exchange", "'Echo Requirement' [OK] [ All of: \tWidget Crafting] -> OK" },
			{ "speaker | power | Confidence Man", "accepted" },
		};

		// The oneof of Patronage is not checked.
		[Fact]
		public void MetamagicsEchoesAndPowersNeedWhatTheDataAsks()
		{
			string[] cases =
			{
				"human | metamagic | Shielding", "human | metamagic | Patronage", "ignores rules | metamagic | Dragonspeech",
				"human | metamagic | Dragonspeech", "adept | metamagic | Dragonspeech", "drake | metamagic | Dragonspeech",
				"human | metamagic | Free Spirit Power Point", "free spirit | metamagic | Free Spirit Power Point",
				"invoker | metamagic | Invoking Blood Spirits", "blood mage | metamagic | Invoking Blood Spirits",
				"human | echo | Mesh Reality", "overclocker | echo | Mesh Reality", "overclocker | echo | Resonance Exchange",
				"human | power | Cool Resolve", "human | power | Confidence Man", "speaker | power | Confidence Man",
				"human | power | Natural Survivors (Street Skills)", "ignores rules | power | Confidence Man",
			};
			PinnedLines.AssertEqual("Answers of the magic dialogs differ from the pin", PinnedMagic,
				cases.ToDictionary(entry => entry, entry => AskMagic(entry)));
		}

		// No power in the data has both kinds.
		[Theory]
		[InlineData("adept", false)]
		[InlineData("drake", false)]
		[InlineData("adept drake", true)]
		public void APowerNeedsBothKindsOfRequirements(string kind, bool passed)
		{
			XmlDocument power = new XmlDocument();
			power.LoadXml("<power><required><allof><quality>Adept</quality></allof><oneof><quality>Drake</quality></oneof></required></power>");

			Assert.Equal(passed, RequirementCheck.OfPower(NewCharacter(kind), power.DocumentElement).Passed);
		}

		// The list of metamagics leaves out what the OK button would refuse.
		[Theory]
		[InlineData("human", false)]
		[InlineData("drake", true)]
		public void TheMetamagicListOffersWhatTheCharacterMayLearn(string character, bool offered)
		{
			using (frmSelectMetamagic form = new frmSelectMetamagic(NewCharacter(character)))
				Assert.Equal(offered.ToString(), Show(form, () =>
					FormHost.ListItems(FormHost.ControlField<ListBox>(form, "lstMetamagic")).Any(item => item.Value == "Dragonspeech").ToString()));
		}

		[Fact]
		public void TheReasonsAreTranslated()
		{
			PinnedLines.AssertEqual("German reasons differ from the pin", new[]
			{
				"'Gabenvoraussetzung' [OK] [ Eins von: \tAdept \tOrk \tMutierte Critter \tOni] -> OK",
				"'Gaben Restriktion' [OK] [ \tAdept] -> OK",
				"'Gaben Restriktion' [OK] [ \tOrk] -> OK",
				"'Metamagische Voraussetzung' [OK] [ Alle von: \tFreier Geist] -> OK",
				"'Echo Anforderungen' [OK] [ Alle von: \tSimultanverarbeitung] -> OK",
				"'Kraft Anforderungen' [OK] [ \tDer Weg des Sprechers] -> OK",
			}, TranslatedLoad.InLanguage<German>("de", worker => worker.Reasons()));
		}

		public sealed class German : LanguageWorker
		{
			public string[] Reasons()
			{
				return new[]
				{
					Ask(Any("human", "<quality>Adept</quality><metatype>Ork</metatype><metatypecategory>Mutant Critters</metatypecategory><metavariant>Oni</metavariant>")),
					Ask("adept | <forbidden><oneof><quality>Adept</quality></oneof></forbidden>"),
					Ask("oni | <forbidden><oneof><metatype>Ork</metatype></oneof></forbidden>"),
					AskMagic("human | metamagic | Free Spirit Power Point"),
					AskMagic("human | echo | Mesh Reality"),
					AskMagic("human | power | Confidence Man"),
				};
			}
		}

		private static string AskMagic(string entry)
		{
			string[] parts = entry.Split(new[] { " | " }, StringSplitOptions.None);
			Character character = NewCharacter(parts[0]);
			bool power = parts[1] == "power";
			using (Form form = power ? (Form)new frmSelectPower(character) : new frmSelectMetamagic(character)
				{ WindowMode = parts[1] == "echo" ? frmSelectMetamagic.Mode.Echo : frmSelectMetamagic.Mode.Metamagic })
			{
				return Show(form, () =>
				{
					if (!power)
						FormHost.ControlField<CheckBox>(form, "chkLimitList").Checked = false;
					return Confirm(form, power ? "lstPowers" : "lstMetamagic", parts[2]);
				});
			}
		}

		private static string Confirm(Form form, string list, string name)
		{
			FormHost.Choose(form, list, name);
			FormHost.Click(form, "cmdOK_Click");
			return form.DialogResult == DialogResult.OK ? Accepted : "";
		}

		private static string Ask(string entry, Action<frmSelectQuality> prepare = null)
		{
			string[] parts = entry.Split(new[] { " | " }, StringSplitOptions.None);
			XmlDocument data = (XmlDocument)XmlManager.Instance.Load("qualities.xml").Clone();
			data.SelectSingleNode("/chummer/qualities/quality[name = \"" + Probe + "\"]").InnerXml = "<name>" + Probe + "</name><category>Positive</category><bp>5</bp><source>SR4</source><page>1</page>" + parts[1];

			using (frmSelectQuality form = new frmSelectQuality(NewCharacter(parts[0])))
			{
				return Show(form, () =>
				{
					prepare?.Invoke(form);
					FormHost.SetField(form, "_objXmlDocument", data);
					FormHost.ControlField<CheckBox>(form, "chkLimitList").Checked = false;
					FormHost.ControlField<ComboBox>(form, "cboCategory").SelectedValue = "Positive";
					return Confirm(form, "lstQualities", Probe);
				});
			}
		}

		// The same sentence in every refusal.
		private static readonly string[] Intros =
		{
			"Message_SelectQuality_QualityRequirement", "Message_SelectQuality_QualityRestriction",
			"Message_SelectMetamagic_MetamagicRequirement", "Message_SelectMetamagic_EchoRequirement",
			"Message_SelectPower_PowerRequirement",
		};

		// What the body returns and the messages it causes.
		private static string Show(Form form, Func<string> body)
		{
			FormHost.Result result = FormHost.Shared.Run(form.Name, run =>
			{
				FormHost.ShowQuietly(form, run);
				return body();
			}).Checked();
			return Intros.Aggregate(result.Output + string.Join(" ", result.DialogTexts),
				(text, key) => text.Replace(FormHost.Title(key), ""));
		}

		private static Character NewCharacter(string kind)
		{
			Character character = new Character { Metatype = "Human", MetatypeCategory = "Metahuman" };
			character.ESS.MetatypeMaximum = 6;
			character.Options.Books.AddRange(new[] { "SM", "UN", "WA", "RC" }.Except(character.Options.Books).ToArray());
			Characters[kind](character);
			return character;
		}

		private static void Learn(Character character, params string[] names)
		{
			character.Metamagics.AddRange(names.Select(name => new Metamagic(character) { Name = name }));
		}

		private static void Earn(Character character, int karma)
		{
			Expenses.Book(character, ExpenseType.Karma, karma, "", DateTime.Today, null);
		}

		private static void SetGroups(Character character, int firearms)
		{
			SkillForms.Group(character, "Athletics").Rating = 2;
			SkillForms.Group(character, "Firearms").Rating = firearms;
			SkillForms.Group(character, "Outdoors").Rating = 4;
		}

		private static Cyberware AddImplant(Character character, string name, string location)
		{
			Cyberware implant = new Cyberware(character) { Name = name, Location = location, Category = "Cyberlimb", ESS = "0" };
			character.Cyberware.Add(implant);
			return implant;
		}
	}
}
