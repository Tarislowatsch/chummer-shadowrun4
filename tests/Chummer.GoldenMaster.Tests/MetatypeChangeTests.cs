using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.KarmaPurchaseTests;

namespace Chummer.GoldenMaster.Tests
{
	// What a character keeps, loses and gains when its metatype changes in creation.
	[Collection(AppHost.Collection)]
	public class MetatypeChangeTests
	{
		// Human with 3 points in BOD and WIL.
		private const string Human = @"Contacts and Adventures\Bodyguard (Human).chum";

		private const string Shapeshifter = "Dual Natured, Regeneration, Sapience, "
			+ "Enhanced Senses (Hearing, Low Light Vision, Smell, Taste), Allergy (Silver, Severe), Vulnerability (Silver), "
			+ "Natural Weapon (Claws/Bite: DV STR/2 + 2, AP 0), ";

		private const string Listed = "Dual Natured, Enhanced Senses (Hearing, Low Light Vision, Smell, Taste), "
			+ "Natural Weapon (Claws/Bite: DV STR/2 + 2, AP 0), Regeneration, Sapience, {0}, "
			+ "Allergy (Silver, Severe), Vulnerability (Silver)";

		private const string TrollBonuses = "BallisticArmor , ImpactArmor , Reach ";

		// - case -> metatype, attributes, bonuses, tabs, qualities, powers, their new nodes, new weapons
		private static readonly Dictionary<string, string[]> Pinned = new Dictionary<string, string[]>
		{
			{ "another metatype", new[]
			{
				"Elf/ 30",
				"BOD 4, AGI 4, REA 3, STR 3, CHA 4, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"", "", "Low-Light Vision", "", "", "",
			} },
			{ "the same metatype", new[]
			{
				"Troll/ 40",
				"BOD 9, AGI 4, REA 3, STR 6, CHA 2, INT 4, LOG 2, WIL 4, EDG 3, MAG 0, RES 0",
				TrollBonuses, "", "Thermographic Vision", "", "", "",
			} },
			{ "the same metavariant of another metatype", new[]
			{
				"Wolf Shapeshifter/Human 55",
				"BOD 4, AGI 3, REA 3, STR 3, CHA 2, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"Attribute MAG, SpecialTab Critter", "MAG, critter", "Distinctive Style",
				Shapeshifter + "Shift (Human)", string.Format(Listed, "Shift (Human)"), "",
			} },
			{ "another shapeshifter", new[]
			{
				"Wolf Shapeshifter/Elf 75",
				"BOD 4, AGI 3, REA 3, STR 3, CHA 2, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"Attribute MAG, SpecialTab Critter", "MAG, critter", "Distinctive Style",
				"Fear (chosen), Sapience (chosen), " + Shapeshifter + "Shift (Elf)", string.Format(Listed, "Shift (Elf)"), "",
			} },
			{ "a shapeshifter without a choice", new[]
			{
				"Fox Shapeshifter/Human 50",
				"BOD 4, AGI 4, REA 4, STR 3, CHA 2, INT 4, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"Attribute MAG, SpecialTab Critter, Reach ", "MAG, critter", "Distinctive Style",
				Shapeshifter + "Shift (Human)", string.Format(Listed, "Shift (Human)"), "",
			} },
			{ "back from a shapeshifter", new[]
			{
				"Human/ 0",
				"BOD 4, AGI 3, REA 3, STR 3, CHA 2, INT 3, LOG 2, WIL 4, EDG 3, MAG 1, RES 1",
				"", "", "", "", "", "",
			} },
			{ "back from a natural weapon", new[]
			{
				"Human/ 0",
				"BOD 4, AGI 3, REA 3, STR 3, CHA 2, INT 3, LOG 2, WIL 4, EDG 3, MAG 1, RES 1",
				"", "", "", "", "", "",
			} },
			{ "an A.I.", new[]
			{
				"A.I./ 110",
				"BOD 0, AGI 0, REA 0, STR 0, CHA 2, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"", "", "Distinctive Style", "", "", "",
			} },
			{ "back from an A.I.", new[]
			{
				"Human/ 0",
				"BOD 1, AGI 1, REA 1, STR 1, CHA 2, INT 3, LOG 2, WIL 4, EDG 3, MAG 1, RES 1",
				"", "", "", "", "", "",
			} },
			{ "a free spirit", new[]
			{
				"Free Spirit/ 250",
				"BOD 2, AGI 2, REA 2, STR 2, CHA 2, INT 2, LOG 2, WIL 2, EDG 2, MAG 2, RES 0",
				"Attribute MAG, SpecialTab Critter, SpecialTab Magician, InitiativePass , BasicLifestyleCost ",
				"MAG, critter", "Magician, Distinctive Style",
				"Astral Form, Banishing Resistance, Immunity (Normal Weapons), Sapience, Spirit Pact",
				"Astral Form, Banishing Resistance, Immunity (Normal Weapons), Sapience, Spirit Pact", "",
			} },
			{ "points above the new maximum", new[]
			{
				"Troll/ 40",
				"BOD 8, AGI 3, REA 3, STR 7, CHA 4, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				TrollBonuses, "", "Thermographic Vision", "", "", "",
			} },
			{ "a power bought again", new[]
			{
				"Wolf Shapeshifter/Human 55",
				"BOD 4, AGI 3, REA 3, STR 3, CHA 2, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"Attribute MAG, SpecialTab Critter", "MAG, critter", "Distinctive Style",
				"Dual Natured (chosen), " + Shapeshifter + "Shift (Human)", "Dual Natured, " + string.Format(Listed, "Shift (Human)"), "",
			} },
		};

		// - each step is category/metatype/metavariant, or a critter power the user picks
		// - a shapeshifter without a metavariant becomes a human one
		// - a picked power stays, even one the old metatype had as well
		[Theory]
		[InlineData("another metatype", Human, "Metahuman/Elf/None")]
		[InlineData("the same metatype", Fixtures.TrollSamuraiInCreation, "Metahuman/Troll/None")]
		[InlineData("the same metavariant of another metatype", Human, "Shapeshifter/Fox Shapeshifter/Human", "Shapeshifter/Wolf Shapeshifter/Human")]
		[InlineData("another shapeshifter", Human, "Shapeshifter/Fox Shapeshifter/Human", "Fear", "Sapience", "Shapeshifter/Wolf Shapeshifter/Elf")]
		[InlineData("a shapeshifter without a choice", Human, "Shapeshifter/Fox Shapeshifter/None")]
		[InlineData("back from a shapeshifter", Human, "Shapeshifter/Fox Shapeshifter/Human", "Metahuman/Human/None")]
		[InlineData("back from a natural weapon", Human, "Metahuman/Ork/Hobgoblin", "Metahuman/Human/None")]
		[InlineData("an A.I.", Human, "Special/A.I./None")]
		[InlineData("back from an A.I.", Human, "Special/A.I./None", "Metahuman/Human/None")]
		[InlineData("a free spirit", Human, "Special/Free Spirit/None")]
		[InlineData("a power bought again", Human, "Shapeshifter/Fox Shapeshifter/Human", "-Dual Natured", "Dual Natured", "Shapeshifter/Wolf Shapeshifter/Human")]
		[InlineData("points above the new maximum", Human, "CHA 6", "Metahuman/Troll/None")]
		public void AMetatypeReplacesTheOldOne(string name, string fixture, params string[] steps)
		{
			PinnedLines.AssertEqual(name, Pinned[name], Change(fixture, steps, out FormHost.Result _));
		}

		// - the fixture Human ignores the rules, the step "rules" switches them on
		// - BOD 6 and CHA 4 of a human are both at the maximum of a troll
		// - CHA 4 costs a troll 15 BP more, half of 370 BP does not cover that
		// - CHA 6 falls to 4 before the points are counted, half of 392 BP covers that
		[Theory]
		[InlineData("BOD 9, AGI 3, REA 3, STR 7, CHA 4, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
			"You cannot have more than one Attribute at its maximum value during character creation.",
			Human, "BuildPoints 1000", "BOD 6", "CHA 4", "rules", "Metahuman/Troll/None")]
		[InlineData("BOD 7, AGI 3, REA 3, STR 7, CHA 4, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
			"You cannot spend more than 185 BP on Attributes.",
			Human, "rules", "CHA 4", "BuildPoints 370", "Metahuman/Troll/None")]
		[InlineData("BOD 8, AGI 3, REA 3, STR 7, CHA 4, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1", "",
			Human, "CHA 6", "BuildPoints 392", "rules", "Metahuman/Troll/None")]
		[InlineData("BOD 10, AGI 3, REA 3, STR 7, CHA 3, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
			"You cannot have more than one Attribute at its maximum value during character creation.",
			Human, "BuildPoints 1000", "BOD 6", "CHA 6", "rules", "Metahuman/Troll/None")]
		[InlineData("BOD 10, AGI 3, REA 3, STR 7, CHA 4, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1", "",
			Human, "BOD 6", "CHA 4", "Metahuman/Troll/None")]
		[InlineData("BOD 4, AGI 4, REA 5, STR 4, CHA 3, INT 4, LOG 5, WIL 5, EDG 3, MAG 6, RES 0", "",
			Fixtures.MagicianInCreation, "Special/Free Spirit/None")]
		public void TheRulesHoldForTheKeptPoints(string attributes, string limit, string fixture, params string[] steps)
		{
			string[] state = Change(fixture, steps, out FormHost.Result result);

			string rule = limit == "" ? "" : "'Attribute Rule' [OK] [" + limit + "] -> OK";
			PinnedLines.AssertEqual(string.Join(", ", steps), new[] { attributes, rule },
				new[] { state[1], string.Join(" | ", result.DialogTexts.Where(text => text.StartsWith("'Attribute Rule'"))) });
		}

		// - minimum/maximum/augmented maximum and the value, at Force 5
		// - each critter has its own rule for the limits
		[Theory]
		[InlineData("Spirit of Air", "BOD 1/6/6 3, CHA 2/8/8 5, WIL 2/8/8 5, MAG 2/8/8 5, RES 1/3/3 1, INI 13/13/13 13, ESS 1/6/6 6")]
		[InlineData("Ally Spirit", "BOD 5/5/5 5, CHA 5/5/5 5, WIL 5/5/5 5, MAG 5/5/5 5, RES 1/6/6 1, INI 5/5/5 5, ESS 1/6/6 6")]
		[InlineData("Spike Sprite", "BOD 0/0/0 0, CHA 2/8/8 5, WIL 0/0/0 0, MAG 1/3/3 1, RES 2/8/8 5, INI 10/10/10 10, ESS 1/1/1 1")]
		[InlineData("Blood Dog", "BOD 1/4/4 1, CHA 3/6/6 3, WIL 3/6/6 3, MAG 1/3/3 1, RES 1/3/3 1, INI 2/5/5 2, ESS 1/4/4 4")]
		public void ACritterGetsTheLimitsOfItsAttributes(string name, string expected)
		{
			Character character = new Character();

			new MetatypeEditor(character).Assign(new MetatypeChoice("critters.xml", name) { Force = 5 });

			PinnedLines.AssertEqual(name, new[] { expected }, new[] { Names(new[] { "BOD", "CHA", "WIL", "MAG", "RES", "INI", "ESS" }
				.Select(character.GetAttribute).Select(attribute => attribute.Abbrev + " " + attribute.MetatypeMinimum + "/"
					+ attribute.MetatypeMaximum + "/" + attribute.MetatypeAugmentedMaximum + " " + attribute.Value)) });
		}

		// Each quality with its choice and its source, then the bonuses of all of them.
		[Theory]
		[InlineData("metatypes.xml", "Metahuman", "Troll", "Minotaur",
			"Goring Horns () Metatype", "Metagenetic Improvement (BOD) Metatype", "Thermographic Vision () Metatype",
			"Distinctive Style () Metatype", "Attribute BOD")]
		[InlineData("metatypes.xml", "Metahuman", "Elf", "Night One",
			"Keen-Eared () Metatype", "Low-Light Vision () Metatype", "Allergy (Common, Mild) (Sunlight) Metatype",
			"Distinctive Style () Metatype", "Nocturnal () Metatype", "Unusual Hair () Metatype", "Text Sunlight")]
		[InlineData("metatypes.xml", "Sapient Critter", "Centaur", "None",
			"Distinctive Style () Metatype", "Uncouth () MetatypeRemovable", "Uneducated () MetatypeRemovable",
			"Uncouth ", "Notoriety ", "Uneducated ", "Notoriety ")]
		[InlineData("critters.xml", "Protosapients", "Cyberwerewolf", "None",
			"Authority () Metatype", "Codivore () Metatype", "Designer () Metatype", "Intuitive Hacking (Exploit) Metatype",
			"Persnickety Renter (Cyberware) Metatype", "POKEr () Metatype", "Real World Naivete () Metatype",
			"Text Exploit", "Text Cyberware")]
		[InlineData("critters.xml", "Spirits", "Free Spirit", "None",
			"Magician () Metatype", "Distinctive Style () Metatype", "Attribute MAG", "SpecialTab Magician")]
		public void ANewCharacterGetsTheQualitiesOfItsMetatype(string file, string category, string metatype, string metavariant,
			params string[] expected)
		{
			Character character = new Character();

			MetatypeForm.Choose(character, file, category, metatype, metavariant);

			PinnedLines.AssertEqual(metatype + " " + metavariant, expected, character.Qualities
				.Select(quality => quality.Name + " (" + quality.Extra + ") " + quality.OriginSource)
				.Concat(character.Improvements.Where(bonus => bonus.ImproveSource == Improvement.ImprovementSource.Quality)
					.Select(bonus => bonus.ImproveType + " " + bonus.ImprovedName)));
		}

		[Theory]
		[InlineData("Metahuman/Ork/Hobgoblin", "Ork (Hobgoblin) | RC 49 | Runner's Companion page 49 | 20 BP | BOD True")]
		[InlineData("Special/A.I./None", "A.I. | RC 88 | Runner's Companion page 88 | 110 BP | BOD False")]
		public void TheWindowShowsTheNewMetatype(string metatype, string expected)
		{
			string shown = null;
			FormHost.Shared.OpenChecked(Human, (form, character) =>
			{
				((frmCreate)form).ChangeMetatype();
				shown = string.Join(" | ", FormHost.ControlField<Label>(form, "lblMetatype").Text,
					FormHost.ControlField<Label>(form, "lblMetatypeSource").Text,
					KarmaTooltipTests.Tooltip(form, "lblMetatypeSource"), FormHost.ControlField<Label>(form, "lblMetatypeBP").Text,
					"BOD " + FormHost.ControlField<NumericUpDown>(form, "nudBOD").Enabled);
			}, answer: dialog => ChooseMetatype(dialog, metatype));

			PinnedLines.AssertEqual(metatype, new[] { expected }, new[] { shown });
		}

		[Theory]
		[InlineData("Human", "", "Dormant Metagenetics (Human)", QualitySource.Selected, true)]
		[InlineData("Human", "", "Dormant Metagenetics (Human)", QualitySource.Metatype, false)]
		[InlineData("Human", "", "Dormant Metagenetics (Human)", QualitySource.MetatypeRemovable, false)]
		[InlineData("A.I.", "", "Authority", QualitySource.Selected, true)]
		[InlineData("Human", "", "Authority", QualitySource.Selected, false)]
		[InlineData("Ork", "Hobgoblin", "Beak", QualitySource.Selected, true)]
		[InlineData("Human", "", "From a custom file", QualitySource.Selected, false)]
		public void AChosenQualityTiesACharacterToItsMetatype(string metatype, string metavariant, string quality,
			QualitySource source, bool tied)
		{
			Character character = new Character { Metatype = metatype, Metavariant = metavariant };
			character.Qualities.Add(new Quality(character) { Name = quality, OriginSource = source });

			Assert.Equal(tied ? character.Qualities : new List<Quality>(), new MetatypeEditor(character).QualitiesTiedToMetatype());
		}

		[Theory]
		[InlineData("Dormant Metagenetics (Human)", "MessageTitle_CannotChangeMetatype")]
		[InlineData("Ambidextrous", "Title_Metatype")]
		public void ATiedOrCancelledChangeLeavesTheCharacterAlone(string quality, string title)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Human, (form, character) =>
			{
				string[] before = State(form, character).ToArray();
				((frmCreate)form).ChangeMetatype();
				Assert.Equal(before, State(form, character));
			}, answer: dialog => dialog is frmMetatype && FormHost.CancelIfLeftOpen(dialog),
				loaded: character => character.Qualities.Add(new Quality(character) { Name = quality }));

			Assert.Equal(FormHost.Title(title), string.Join(" | ", result.DialogTitles));
			Assert.Equal(title.StartsWith("Message"), string.Concat(result.DialogTexts).Contains(quality));
		}

		private static string[] Change(string fixture, string[] steps, out FormHost.Result result)
		{
			string[] state = null;
			string step = null;
			result = FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string[] before = character.Weapons.Select(weapon => weapon.InternalId).ToArray();
				foreach (string next in steps)
				{
					step = next;
					if (step.Contains("/"))
						((frmCreate)form).ChangeMetatype();
					else if (step == "rules")
						character.IgnoreRules = false;
					else if (step.StartsWith("BuildPoints "))
						character.BuildPoints = int.Parse(step.Substring(12));
					else if (BuildPointCalculator.AllAttributes.Contains(step.Split(' ')[0]))
						FormHost.ControlField<NumericUpDown>(form, "nud" + step.Split(' ')[0]).Value = int.Parse(step.Split(' ')[1]);
					else if (step.StartsWith("-"))
						character.CritterPowers.RemoveAll(power => power.Name == step.Substring(1));
					else
						CritterPower.Add(character, step);
				}
				state = State(form, character).Concat(new[]
				{
					Names(character.Weapons.Where(weapon => !before.Contains(weapon.InternalId)).Select(weapon => weapon.Name)),
				}).ToArray();
			}, answer: dialog => ChooseMetatype(dialog, step));
			return state;
		}

		private static bool ChooseMetatype(Form dialog, string metatype)
		{
			return FormHost.Confirm<frmMetatype>(dialog, () =>
			{
				string[] chosen = metatype.Split('/');
				MetatypeForm.Select(dialog, chosen[0], chosen[1], chosen[2]);
			});
		}

		private static IEnumerable<string> State(Form form, Character character)
		{
			yield return character.Metatype + "/" + character.Metavariant + " " + character.MetatypeBP;
			yield return string.Join(", ", BuildPointCalculator.AllAttributes
				.Select(attribute => attribute + " " + character.GetAttribute(attribute).Value));
			yield return Names(character.Improvements
				.Where(bonus => bonus.ImproveSource == Improvement.ImprovementSource.Metatype
					|| bonus.ImproveSource == Improvement.ImprovementSource.Metavariant)
				.Select(bonus => bonus.ImproveType + " " + bonus.ImprovedName));
			yield return Names(new[] { character.MAGEnabled ? "MAG" : "", character.CritterEnabled ? "critter" : "" }
				.Where(enabled => enabled != ""));
			yield return Names(character.Qualities
				.Where(quality => quality.OriginSource != QualitySource.Selected).Select(quality => quality.DisplayName));
			yield return Names(character.CritterPowers.Select(power => power.DisplayName + (power.CountTowardsLimit ? " (chosen)" : "")));
			yield return Names(FormHost.Entries(FormHost.ControlField<TreeView>(form, "treCritterPowers")).Select(node => node.Text));
		}
	}
}
