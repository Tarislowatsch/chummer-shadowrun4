using System;
using System.Collections.Generic;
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

		// - "+X" adds, "-X" deletes, "X > Y" swaps, "undo" takes the last karma entry back, a bare name is there from the start
		// - after the steps: the qualities, then the number of critter powers
		public static readonly TheoryData<string, string, string> Histories = new TheoryData<string, string, string>
		{
			{ Creation, "+Infected: Ghoul", "Infected: Ghoul, Distinctive Style | 6" },
			{ Creation, "+Infected: Ghoul, -Infected: Ghoul", "Distinctive Style | 0" },
			{ Creation, "Distinctive Style, +Infected: Ghoul, -Infected: Ghoul", "Distinctive Style | 0" },
			{ Creation, "+Infected: Ghoul, +Carrier, -Infected: Ghoul", "Distinctive Style, Carrier | 0" },
			{ Career, "+Infected: Ghoul", "Infected: Ghoul, Distinctive Style | 6" },
			{ Career, "+Infected: Ghoul, -Infected: Ghoul", "Distinctive Style | 0" },
			{ Career, "+Infected: Ghoul, undo", "Distinctive Style | 0" },
			{ Career, "Distinctive Style, +Infected: Ghoul, undo", "Distinctive Style | 0" },
			{ Career, "+Infected: Ghoul, Infected: Ghoul > Toughness", "Distinctive Style, Toughness | 0" },
			{ Career, "Toughness, Toughness > Infected: Ghoul", "Distinctive Style, Infected: Ghoul | 0" },
			{ Career, "+Carrier, -Carrier", "Distinctive Style | 0" },
			{ Career, "+Carrier, -Carrier, undo", "Distinctive Style, Carrier | 0" },
			{ Career, "+Infected: Ghoul, +Carrier, -Infected: Ghoul", "Distinctive Style, Carrier | 0" },
			{ Career, "+Infected: Ghoul, +Drake, -Infected: Ghoul", "Distinctive Style, Drake | 7" },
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
					Act(form, character, step);
					AssertShown(form, "treQualities", character.Qualities.Select(quality => quality.InternalId));
					AssertShown(form, "treCritterPowers", character.CritterPowers.Select(power => power.InternalId));
				}
				Assert.Equal(expected, string.Join(", ", QualityNames(character)) + " | " + character.CritterPowers.Count);
				AssertNoStrayBonus(character);
			}, dialog => KarmaPurchaseTests.PickQuality(dialog, wanted, Kind(wanted)) || FormHost.EnterText(dialog), character =>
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

		private static bool IsAction(string step)
		{
			return step == "undo" || step.StartsWith("+") || step.StartsWith("-") || step.Contains(" > ");
		}

		private static void Act(Form form, Character character, string step)
		{
			if (step == "undo")
				Expenses.UndoLastExpense(form, character);
			else if (step.StartsWith("+"))
				FormHost.Click(form, "cmdAddQuality_Click");
			else if (step.StartsWith("-"))
				BuyOff(form, IdOf(character, step.Substring(1)));
			else
				Swap(form, IdOf(character, step.Substring(0, step.IndexOf(" > ", StringComparison.Ordinal))));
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
			Assert.Equal(ids.OrderBy(id => id), FormHost.ControlField<TreeView>(form, tree).Nodes.Cast<TreeNode>()
				.SelectMany(kind => kind.Nodes.Cast<TreeNode>()).Select(node => (string)node.Tag).OrderBy(id => id));
		}

		private static void AssertNoStrayBonus(Character character)
		{
			Assert.All(character.Improvements.Where(improvement => improvement.ImproveSource == Improvement.ImprovementSource.Quality),
				improvement => Assert.Contains(character.Qualities, quality => quality.InternalId == improvement.SourceName));
		}
	}
}
