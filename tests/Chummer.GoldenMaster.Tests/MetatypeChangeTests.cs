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

		// - case -> metatype, attributes, bonuses, tabs, qualities, critter powers, their list, new weapons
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
				"", "", "Thermographic Vision", "", "", "",
			} },
			{ "the same metavariant of another metatype", new[]
			{
				"Wolf Shapeshifter/Human 55",
				"BOD 4, AGI 3, REA 3, STR 3, CHA 2, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"", "", "Distinctive Style", "", "", "",
			} },
			{ "another shapeshifter", new[]
			{
				"Wolf Shapeshifter/Elf 75",
				"BOD 4, AGI 3, REA 3, STR 3, CHA 2, INT 3, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"Attribute MAG, SpecialTab Critter", "MAG, critter", "Distinctive Style",
				Shapeshifter + "Shift (Human), Fear, " + Shapeshifter + "Shift (Elf)", "", "",
			} },
			{ "a shapeshifter without a choice", new[]
			{
				"Fox Shapeshifter/Human 50",
				"BOD 4, AGI 4, REA 4, STR 3, CHA 2, INT 4, LOG 2, WIL 4, EDG 2, MAG 1, RES 1",
				"Attribute MAG, SpecialTab Critter, Reach ", "MAG, critter", "Distinctive Style",
				Shapeshifter + "Shift (Human)", "", "",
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
				"", "", "", "", "", "Fangs",
			} },
		};

		// - each step is category/metatype/metavariant, or a critter power the user picks
		// - a shapeshifter without a metavariant becomes a human one
		[Theory]
		[InlineData("another metatype", Human, "Metahuman/Elf/None")]
		[InlineData("the same metatype", Fixtures.TrollSamuraiInCreation, "Metahuman/Troll/None")]
		[InlineData("the same metavariant of another metatype", Human, "Shapeshifter/Fox Shapeshifter/Human", "Shapeshifter/Wolf Shapeshifter/Human")]
		[InlineData("another shapeshifter", Human, "Shapeshifter/Fox Shapeshifter/Human", "Fear", "Shapeshifter/Wolf Shapeshifter/Elf")]
		[InlineData("a shapeshifter without a choice", Human, "Shapeshifter/Fox Shapeshifter/None")]
		[InlineData("back from a shapeshifter", Human, "Shapeshifter/Fox Shapeshifter/Human", "Metahuman/Human/None")]
		[InlineData("back from a natural weapon", Human, "Metahuman/Ork/Hobgoblin", "Metahuman/Human/None")]
		public void AMetatypeReplacesTheOldOne(string name, string fixture, params string[] steps)
		{
			PinnedLines.AssertEqual(name, Pinned[name], Change(fixture, steps));
		}

		// Three points each in BOD and WIL, five in CHA: more than these metatypes allow.
		[Theory]
		[InlineData("Special/A.I./None")]
		[InlineData("Special/Free Spirit/None")]
		[InlineData("Metahuman/Troll/None")]
		public void PointsAboveTheNewMaximumCrash(string step)
		{
			Assert.Throws<ArgumentOutOfRangeException>(() => Change(Human, new[] { step }, character => character.CHA.Value = 6));
		}

		private static string[] Change(string fixture, string[] steps, Action<Character> prepare = null)
		{
			string[] state = null;
			string step = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string[] before = character.Weapons.Select(weapon => weapon.InternalId).ToArray();
				foreach (string next in steps)
				{
					step = next;
					if (step.Contains("/"))
						((frmCreate)form).ChangeMetatype();
					else
						CritterPower.Add(character, step);
				}
				state = State(form, character).Concat(new[]
				{
					Names(character.Weapons.Where(weapon => !before.Contains(weapon.InternalId)).Select(weapon => weapon.Name)),
				}).ToArray();
			}, answer: dialog => FormHost.Confirm<frmMetatype>(dialog, () =>
			{
				string[] chosen = step.Split('/');
				MetatypeForm.Select(dialog, chosen[0], chosen[1], chosen[2]);
			}), loaded: prepare);
			return state;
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
			yield return Names(character.CritterPowers.Select(power => power.DisplayName));
			yield return Names(FormHost.Entries(FormHost.ControlField<TreeView>(form, "treCritterPowers")).Select(node => node.Text));
		}
	}
}
