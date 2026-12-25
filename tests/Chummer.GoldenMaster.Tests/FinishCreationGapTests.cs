using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - rules that finishing a character once missed
	// - what is left when it is refused or cancelled
	// - small on purpose: the mutation job runs a changed class once per mutant
	[Collection(AppHost.Collection)]
	public class FinishCreationGapTests : FinishTestBase
	{
		private static readonly string Backup = BackupOf("FinishCreationGapTests");

		private static readonly string SaveFile = Path.Combine(AppHost.AppDirectory, "FinishCreationGapTests.chum");

		public FinishCreationGapTests() : base(Backup, SaveFile)
		{
		}

		// Each place holds an item above the limit.
		[Fact]
		public void ItemsAboveTheAvailabilityInRarePlaces()
		{
			string[] places =
			{
				"Weapon/Underbarrel", "Weapon/Underbarrel/WeaponMod",
				"Weapon/Underbarrel/Accessory", "Weapon/Underbarrel/Accessory/Gear",
				"Vehicle/VehicleMod/Weapon/Underbarrel", "Vehicle/VehicleMod/Weapon/Accessory/Gear",
				"Vehicle/VehicleMod/Cyberware", "Vehicle/VehicleMod/Cyberware/Cyberware",
				"Vehicle/VehicleMod/Cyberware/Gear",
				"Vehicle/Weapon", "Vehicle/Weapon/WeaponMod",
				"Vehicle/Weapon/Accessory", "Vehicle/Weapon/Underbarrel",
			};
			Dictionary<string, Action<Character>> cases = places.ToDictionary(place => place, place =>
				(Action<Character>)(character => FinishProbe.Put(character, place, "13R")));
			cases.Add("built-in underbarrel", character =>
				FinishProbe.Put(character, "Weapon/Underbarrel", "13R", included: true));
			cases.Add("part of a built-in underbarrel", character => FinishProbe.Add(character,
				FinishProbe.Put(character, "Weapon/Underbarrel", "13R", included: true), "WeaponMod", avail: "13R"));
			cases.Add("plugin of a loose surcharge", character =>
			{
				FinishProbe.Put(character, "Gear/Gear/Gear", "13R");
				character.Gear[0].Children[0].Avail = "+1";
			});

			FinishProbe.AssertComplaints(@"
Weapon/Underbarrel: above 12: Item
Weapon/Underbarrel/WeaponMod: above 12: Item
Weapon/Underbarrel/Accessory: above 12: Item
Weapon/Underbarrel/Accessory/Gear: above 12: Item
Vehicle/VehicleMod/Weapon/Underbarrel: above 12: Item
Vehicle/VehicleMod/Weapon/Accessory/Gear: above 12: Item
Vehicle/VehicleMod/Cyberware: above 12: Item
Vehicle/VehicleMod/Cyberware/Cyberware: above 12: Item
Vehicle/VehicleMod/Cyberware/Gear: above 12: Item
Vehicle/Weapon: above 12: Item
Vehicle/Weapon/WeaponMod: above 12: Item
Vehicle/Weapon/Accessory: above 12: Item
Vehicle/Weapon/Underbarrel: above 12: Item
built-in underbarrel:
part of a built-in underbarrel: above 12: Part
plugin of a loose surcharge: above 12: Item", cases);
		}

		[Fact]
		public void EnemiesAndNegativeQualities()
		{
			FinishProbe.AssertComplaints(@"
25 BP of enemies:
26 BP of enemies: You cannot gain more than 25 BP from Enemies.
35 BP together:
36 BP together: You cannot gain more than 35 BP from Negative Qualities.
36 BP of qualities: You cannot gain more than 35 BP from Negative Qualities.
both: You cannot gain more than 25 BP from Enemies.; You cannot gain more than 35 BP from Negative Qualities.", new Dictionary<string, Action<Character>>
			{
				{ "25 BP of enemies", character => AddEnemies(character, 25, 0) },
				{ "26 BP of enemies", character => AddEnemies(character, 26, 0) },
				{ "35 BP together", character => AddEnemies(character, 10, 25) },
				{ "36 BP together", character => AddEnemies(character, 10, 26) },
				{ "36 BP of qualities", character => AddEnemies(character, 0, 36) },
				{ "both", character => AddEnemies(character, 26, 36) },
			});
		}

		[Fact]
		public void EveryRuleBrokenAtOnce()
		{
			FinishProbe.AssertComplaints(@"
BP: 2 BP over allotted limit; You cannot gain more than 25 BP from Enemies.; You cannot gain more than 35 BP from Negative Qualities.; 100¥ over your Nuyen total; 0.01 over the Essence limit; No Technomancer Stream has been selected; above 12: Item; 1 items over their Capacity.
Karma: 2 Karma over allotted limit; You cannot gain more than 50 Karma from Enemies.; You cannot gain more than 70 Karma from Negative Qualities.; 100¥ over your Nuyen total; 0.01 over the Essence limit; No Technomancer Stream has been selected; above 12: Item; 1 items over their Capacity.", new[] { CharacterBuildMethod.BP, CharacterBuildMethod.Karma }
				.ToDictionary(method => method.ToString(), method => (Action<Character>)(character =>
				{
					NuyenBudgetTests.SetNuyen(character, method, -100);
					AddEnemies(character, 26, 36);
					FinishProbe.SetTechnomancer(character, "");
					Cyberware ware = FinishProbe.AddEssenceCost(character, "6", "13R");
					character.Options.EnforceCapacity = true;
					((Cyberware)FinishProbe.Add(character, ware, "Cyberware")).Capacity = "[1]";
					FinishProbe.SetRemainingPoints(character, -2);
				})));
		}

		// The budget is changed in the menu while the form is open.
		[Theory]
		[InlineData(0, "points: 1 BP over allotted limit")]
		[InlineData(400, "points:")]
		public void ABudgetChangedInTheOpenForm(int before, string expected)
		{
			FinishProbe.AssertComplaints(expected, new Dictionary<string, Action<Character>>
			{
				{ "points", character =>
				{
					if (before == 0)
						FinishProbe.SetRemainingPoints(character, -1);
					else
						character.BuildPoints = 0;
				} },
			}, character => character.BuildPoints = before);
		}

		// A stale status bar would contradict the message about points above the limit.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void TheStatusBarFollowsABudgetChangedInTheMenu(bool confirmed)
		{
			string expected = "";
			string seen = "";
			FormHost.Shared.OpenChecked(@"examples\Combat Mage.chum", (form, character) =>
			{
				int change = confirmed ? -20 : 0;
				expected = (character.BuildPoints + change) + ", "
					+ (new BuildPointCalculator(character).Calculate().Remaining + change)
					+ ", unsaved " + confirmed + ", starred " + confirmed;
				FormHost.Click(form, "mnuSpecialBPAvailLimit_Click");
				seen = FormHost.ControlField<ToolStripItem>(form, "tssBP").Text + ", "
					+ FormHost.ControlField<ToolStripItem>(form, "tssBPRemain").Text
					+ ", unsaved " + FormHost.IsDirty(form) + ", starred " + form.Text.EndsWith("*");
			}, dialog => confirmed && LowerBudget(dialog));

			Assert.Equal(expected, seen);
		}

		// Without a budget the status bar has no rest to show.
		[Fact]
		public void TheStatusBarShowsTheRestOnceThereIsABudget()
		{
			string seen = "";
			FormHost.Shared.OpenChecked(@"examples\Combat Mage.chum", (form, character) =>
			{
				ToolStripItem rest = FormHost.ControlField<ToolStripItem>(form, "tssBPRemain");
				seen = rest.Available + " ";
				FormHost.Click(form, "mnuSpecialBPAvailLimit_Click");
				seen += rest.Available + " " + FormHost.ControlField<ToolStripItem>(form, "tssBPRemainLabel").Available
					+ " " + FormHost.ControlField<ToolStripItem>(form, "tssBP").Text;
			}, LowerBudget, character => character.BuildPoints = 0);

			Assert.Equal("False True True 380", seen);
		}

		// The user changes only the budget.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void TheMenuKeepsWhetherTheRulesAreIgnored(bool ignored)
		{
			string seen = "";
			FormHost.Shared.OpenChecked(@"examples\Combat Mage.chum", (form, character) =>
			{
				character.IgnoreRules = ignored;
				FormHost.Click(form, "mnuSpecialBPAvailLimit_Click");
				seen = character.BuildPoints + " " + character.IgnoreRules;
			}, LowerBudget);

			Assert.Equal("380 " + ignored, seen);
		}

		// The fixture has 400 BP.
		private static bool LowerBudget(Form dialog)
		{
			return FormHost.Confirm<frmSelectBP>(dialog, () =>
				FormHost.ControlField<NumericUpDown>(dialog, "nudBP").Value = 380);
		}

		// - keep: No to losing Karma, asked without the save around it
		// - cancel: Cancel in the file dialog
		// - broken: Yes to the first question, but a rule is broken
		[Theory]
		[InlineData("keep", "Karma 77, Nuyen 88, lifestyles 0, Stealth whole, backup False, "
			+ "asked Extra Karma")]
		[InlineData("cancel", "Karma 77, Nuyen 88, lifestyles 0, Stealth whole, created False, ticked False, backup False, "
			+ "asked Confirm Created Status, Extra Karma, a file name")]
		[InlineData("finish", "Karma 5, Nuyen 10, lifestyles 1, Stealth broken, created True, ticked True, backup True, "
			+ "asked Confirm Created Status, Extra Karma, Starting Nuyen")]
		[InlineData("decline", "Karma 77, Nuyen 88, lifestyles 0, Stealth whole, created False, ticked False, backup False, "
			+ "saved False, asked Confirm Created Status")]
		[InlineData("broken", "Karma 77, Nuyen 88, lifestyles 0, Stealth whole, created False, ticked False, backup False, "
			+ "saved False, asked Confirm Created Status, Invalid Character")]
		public void WhatFinishingLeaves(string answer, string expected)
		{
			string left = "";
			bool refused = answer == "decline" || answer == "broken";
			int[] buttons = answer == "keep" || answer == "decline"
				? new[] { FormHost.IDNO } : new[] { FormHost.IDYES, FormHost.IDCANCEL };
			FinishProbe.Outcome outcome = FinishProbe.Finish(character =>
			{
				character.Alias = "FinishCreationGapTests";
				character.FileName = answer == "finish" || refused ? SaveFile : "";
				SetLeftovers(character);
				character.Skills.First(skill => skill.SkillGroup == "Stealth").Rating = 1;
				FinishProbe.SetRemainingPoints(character, answer == "broken" ? -1 : 6);
			}, form =>
			{
				FormHost.ControlField<CheckBox>(form, "chkCharacterCreated").Checked = true;
				if (answer == "keep")
					Assert.False(FinishProbe.Validate(form));
				else if (answer == "finish")
					Assert.True(((frmCreate)form).ConfirmSaveCreatedCharacter());
				else
					FormHost.Click(form, "mnuFileSave_Click");
			}, buttons, (form, character) => left =
				"Karma " + character.Karma + ", Nuyen " + character.Nuyen + ", lifestyles " + character.Lifestyles.Count
				+ ", Stealth " + (character.SkillGroups.Single(group => group.Name == "Stealth").Broken ? "broken" : "whole")
				+ (answer == "keep" ? "" : ", created " + character.Created
				+ ", ticked " + FormHost.ControlField<CheckBox>(form, "chkCharacterCreated").Checked));

			FinishProbe.AssertSame(expected, left + ", backup " + File.Exists(Backup)
				+ (refused ? ", saved " + File.Exists(SaveFile) : "")
				+ ", asked " + string.Join(", ", outcome.Dialogs.Select(Title)));
		}

		// The roll comes last: the user can no longer cancel there.
		[Fact]
		public void TheCharacterIsUntouchedUntilTheFileIsChosen()
		{
			string chosen = "";
			FinishProbe.Outcome outcome = FinishProbe.Finish(character =>
			{
				character.FileName = SaveFile;
				SetLeftovers(character);
				FinishProbe.SetRemainingPoints(character, 6);
			}, form =>
			{
				Character character = FormHost.ControlField<Character>(form, "_objCharacter");
				FormHost.ControlField<CheckBox>(form, "chkCharacterCreated").Checked = true;
				Assert.True(((frmCreate)form).ConfirmSaveCreatedCharacter(() =>
				{
					chosen = "Karma " + character.Karma + ", Nuyen " + character.Nuyen
						+ ", lifestyles " + character.Lifestyles.Count + ", backup " + File.Exists(Backup);
					return true;
				}));
			}, new[] { FormHost.IDYES });

			Assert.Equal("Karma 77, Nuyen 88, lifestyles 0, backup False", chosen);
			Assert.True(File.Exists(Backup));
			Assert.Equal("Starting Nuyen", Title(outcome.Dialogs.Last()));
		}

		// Without the tick on Created only the file dialog is left to cancel.
		[Fact]
		public void CancelInTheFileDialogSavesNothing()
		{
			string name = "";
			FinishProbe.Outcome outcome = FinishProbe.Finish(character => character.FileName = SaveFile,
				form => FormHost.Click(form, "mnuFileSaveAs_Click"), new[] { FormHost.IDCANCEL },
				(form, character) => name = character.FileName);

			Assert.Equal("a file name", Title(Assert.Single(outcome.Dialogs)));
			Assert.Equal(SaveFile, name);
			Assert.False(File.Exists(SaveFile));
		}

		private static void SetLeftovers(Character character)
		{
			character.Options.CreateBackupOnCareer = true;
			character.Options.KarmaCarryover = 5;
			character.Karma = 77;
			character.Nuyen = 88;
			character.BuildMethod = CharacterBuildMethod.Karma;
		}

		// Windows names the file dialog in its own language.
		private static string Title(string dialog)
		{
			string title = dialog.Split('\'')[1];
			return new[] { "Confirm Created Status", "Extra Karma", "Starting Nuyen", "Invalid Character" }.Contains(title)
				? title : "a file name";
		}

		private static void AddEnemies(Character character, int enemies, int qualities)
		{
			// Two enemies: one alone gives at most 20 BP.
			for (int left = enemies; left > 0; left -= 13)
				character.Contacts.Add(new Contact(character)
				{
					EntityType = ContactType.Enemy, Connection = Math.Min(left, 13) - 1, Loyalty = 1,
				});
			if (qualities > 0)
				character.Qualities.Add(new Quality(character)
					{ Name = "Probe", Type = QualityType.Negative, BP = -qualities });
			FinishProbe.SetRemainingPoints(character, 0);
		}
	}
}
