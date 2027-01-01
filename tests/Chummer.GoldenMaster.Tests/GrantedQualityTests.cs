using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.LearnedItems;
using static Chummer.GoldenMaster.Tests.LearningForm;

namespace Chummer.GoldenMaster.Tests
{
	// What a quality brings along, and what of it stays once the quality is gone.
	[Collection(AppHost.Collection)]
	public class GrantedQualityTests
	{
		private const string Creation = Fixtures.MagicianInCreation;
		private const string Career = Fixtures.Magician;
		private const string Kit = "kit";

		// - "+X" adds, "-X" deletes, "X > Y" swaps, "undo" takes the last karma entry back
		// - a bare name is there from the start, "kit X & Y" adds a PACKS kit with both
		// - after the steps: the qualities, then the number of critter powers
		public static readonly TheoryData<string, string, string> Histories = new TheoryData<string, string, string>
		{
			{ Creation, "+Infected: Ghoul", "Infected: Ghoul, Distinctive Style | 6" },
			{ Creation, "+Infected: Ghoul, -Infected: Ghoul", " | 0" },
			{ Creation, "Distinctive Style, +Infected: Ghoul, -Infected: Ghoul", "Distinctive Style | 0" },
			{ Creation, "+Infected: Ghoul, +Carrier, -Infected: Ghoul", "Distinctive Style, Carrier | 0" },
			{ Creation, "kit Infected: Ghoul", "Infected: Ghoul, Distinctive Style | 6" },
			{ Creation, "kit Infected: Ghoul, -Infected: Ghoul", " | 0" },
			{ Creation, "kit Infected: Ghoul & Distinctive Style, -Infected: Ghoul", " | 0" },
			{ Creation, "kit Distinctive Style & Infected: Ghoul, -Infected: Ghoul", " | 0" },
			{ Creation, "+Infected: Ghoul, kit Distinctive Style", "Infected: Ghoul, Distinctive Style | 6" },
			{ Creation, "+Infected: Ghoul, -Distinctive Style, kit Distinctive Style", "Infected: Ghoul, Distinctive Style | 6" },
			{ Creation, "kit Toughness & Distinctive Style", "Toughness, Distinctive Style | 0" },
			{ Career, "+Infected: Ghoul", "Infected: Ghoul, Distinctive Style | 6" },
			{ Career, "+Infected: Ghoul, -Infected: Ghoul", " | 0" },
			{ Career, "+Infected: Ghoul, undo", " | 0" },
			{ Career, "Distinctive Style, +Infected: Ghoul, undo", "Distinctive Style | 0" },
			{ Career, "+Infected: Ghoul, Infected: Ghoul > Toughness", "Toughness | 0" },
			{ Career, "Toughness, Toughness > Infected: Ghoul", "Infected: Ghoul, Distinctive Style | 6" },
			{ Career, "+Carrier, -Carrier", " | 0" },
			{ Career, "+Carrier, -Carrier, undo", "Carrier, Distinctive Style | 0" },
			{ Career, "+Infected: Ghoul, -Distinctive Style, undo", "Infected: Ghoul, Distinctive Style | 6" },
			{ Career, "+Infected: Ghoul, -Distinctive Style, undo, -Infected: Ghoul", " | 0" },
			{ Career, "Distinctive Style, +Infected: Ghoul, -Distinctive Style, undo, -Infected: Ghoul", "Distinctive Style | 0" },
			{ Career, "+Carrier, -Distinctive Style, -Carrier, undo, undo", "Carrier, Distinctive Style | 0" },
			{ Career, "+Carrier, -Distinctive Style, -Carrier, undo, undo, -Carrier", " | 0" },
			{ Career, "+Infected: Ghoul, +Carrier, -Infected: Ghoul", "Distinctive Style, Carrier | 0" },
			{ Career, "+Infected: Ghoul, +Drake, -Infected: Ghoul", "Distinctive Style, Drake | 1" },
			{ Career, "+Infected: Ghoul, +Carrier, -Infected: Ghoul, -Carrier", " | 0" },
			{ Career, "+Infected: Ghoul, Infected: Ghoul > Drake", "Drake, Distinctive Style | 1" },
		};

		[Theory]
		[MemberData(nameof(Histories))]
		public void WhatAQualityLeaves(string fixture, string steps, string expected)
		{
			string[] history = steps.Split(new[] { ", " }, StringSplitOptions.None);
			string wanted = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				foreach (string step in history.Where(IsAction))
				{
					if (step.StartsWith("+") || step.Contains(" > "))
						wanted = step.Split('>').Last().TrimStart('+', ' ');
					// The list selects the neighbour of a power that goes: it must not ask for one that is gone.
					if (character.CritterPowers.Count > 0)
						KarmaPurchaseTests.OpenAndPick(form, "treCritterPowers", character.CritterPowers[0].InternalId);
					Act(form, character, step);
					AssertShown(form, "treQualities", character.Qualities.Select(quality => quality.InternalId));
					AssertShown(form, "treCritterPowers", character.CritterPowers.Select(power => power.InternalId));
				}
				Assert.Equal(expected, string.Join(", ", QualityNames(character)) + " | " + character.CritterPowers.Count);
				AssertNoStrayBonus(character);
			}, dialog => FormHost.Confirm<frmSelectPACKSKit>(dialog, () => KitForm.Select(dialog, "Attribute Kits", Kit))
				|| FormHost.EnterText(dialog) || KarmaPurchaseTests.PickQuality(dialog, wanted, Kind(wanted)), character =>
			{
				character.IgnoreRules = true;
				character.Options.ConfirmDelete = false;
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 1000;
				character.Qualities.Clear();
				character.Improvements.RemoveAll(improvement => improvement.ImproveSource == Improvement.ImprovementSource.Quality);
				foreach (string name in history.Where(step => !IsAction(step)))
					AddQuality(character, name);
			}, new[] { FormHost.IDYES });
		}

		// A save from before the mark does not say where the quality came from: it stays.
		[Theory]
		[InlineData(true, "")]
		[InlineData(false, "Distinctive Style")]
		public void ASaveRemembersWhatBroughtAQualityAlong(bool marked, string expected)
		{
			Character character = Fixtures.Load(Career, new RecordingMugshotStore());
			character.Qualities.Clear();
			QualityEditor editor = new QualityEditor(character, new ImprovementManager(character));
			editor.Add(editor.Prepare("Changeling (Class I SURGE)"));
			if (!marked)
				character.Qualities[1].GrantedBy = "";

			Character loaded = Fixtures.SaveAndLoad(character, Path.Combine(Scratch.Fresh("GrantedQuality"), "saved.chum"));
			new QualityEditor(loaded, new ImprovementManager(loaded)).Remove(loaded.Qualities[0]);

			Assert.Equal(expected, string.Join(", ", QualityNames(loaded)));
		}

		[Fact]
		public void TheUndoInASaveRemembersWhatBroughtTheQualityAlong()
		{
			Character character = Fixtures.Load(Career, new RecordingMugshotStore());
			character.Karma = 1000;
			character.Qualities.Clear();
			character.ExpenseEntries.Clear();
			QualityEditor editor = new QualityEditor(character, new ImprovementManager(character));
			Quality granted = editor.Add(editor.Prepare("Changeling (Class I SURGE)")).Qualities[1];
			Assert.True(KarmaPurchase.TryRemoveQuality(character, granted));
			editor.Remove(granted);

			Character loaded = Fixtures.SaveAndLoad(character, Path.Combine(Scratch.Fresh("GrantedQuality"), "undo.chum"));
			KarmaUndo.TakeBack(loaded, new ImprovementManager(loaded), loaded.ExpenseEntries.Single());

			Assert.Equal(new[] { "", loaded.Qualities[0].InternalId }, loaded.Qualities.Select(quality => quality.GrantedBy));
		}

		[Fact]
		public void AQualityTheDataNoLongerHasDoesNotComeBack()
		{
			Character character = new Character();

			QualityChange change = new QualityEditor(character, new ImprovementManager(character)).Restore("From a custom file", "");

			Assert.Empty(change.Qualities);
			Assert.Empty(character.Qualities);
		}

		private static bool IsAction(string step)
		{
			return step == "undo" || step.StartsWith(Kit) || step.StartsWith("+") || step.StartsWith("-") || step.Contains(" > ");
		}

		private static void Act(Form form, Character character, string step)
		{
			if (step == "undo")
				Expenses.UndoLastExpense(form, character);
			else if (step.StartsWith(Kit))
				AddKit(form, step.Substring(Kit.Length).Split('&').Select(name => name.Trim()));
			else if (step.StartsWith("+"))
				FormHost.Click(form, "cmdAddQuality_Click");
			else if (step.StartsWith("-"))
				BuyOff(form, IdOf(character, step.Substring(1)));
			else
				Swap(form, IdOf(character, step.Substring(0, step.IndexOf(" > ", StringComparison.Ordinal))));
		}

		private static void AddKit(Form form, IEnumerable<string> names)
		{
			string qualities = string.Concat(names.Select(name =>
				"<" + Kind(name).ToLowerInvariant() + "><quality>" + name + "</quality></" + Kind(name).ToLowerInvariant() + ">"));
			KitForm.With("<pack><name>" + Kit + "</name><category>Attribute Kits</category><qualities>" + qualities + "</qualities></pack>",
				added => ((frmCreate)form).AddPACKSKit());
		}

		private static string IdOf(Character character, string name)
		{
			return character.Qualities.Single(quality => quality.Name == name).InternalId;
		}

		private static string Kind(string name)
		{
			return ProbeObjects.Data("qualities.xml", "/chummer/qualities/quality", name)["category"].InnerText;
		}

		private static void AssertShown(Form form, string tree, IEnumerable<string> ids)
		{
			Assert.Equal(ids.OrderBy(id => id), FormHost.EntryIds(form, tree).OrderBy(id => id));
		}

		private static void AssertNoStrayBonus(Character character)
		{
			Assert.All(character.Improvements.Where(improvement => improvement.ImproveSource == Improvement.ImprovementSource.Quality),
				improvement => Assert.Contains(character.Qualities, quality => quality.InternalId == improvement.SourceName));
		}
	}
}
