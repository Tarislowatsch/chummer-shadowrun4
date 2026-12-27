using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Buying off a removable metatype quality in creation, through the form's Delete button.
	[Collection(AppHost.Collection)]
	public class QualityBuyOffTests
	{
		private const string Fixture = @"examples\Combat Mage.chum";
		private const string Removable = "Uneducated";

		private sealed class Outcome
		{
			public int OriginalBonuses;
			public Quality Replacement;
			public int ReplacementBonuses;
		}

		[Fact]
		public void TheReplacementIsAHiddenSelectedQuality()
		{
			Quality replacement = BuyOff().Replacement;

			Assert.Equal(QualitySource.Selected, replacement.OriginSource);
			Assert.False(replacement.AllowPrint);
			Assert.False(replacement.ContributeToLimit);
		}

		[Fact]
		public void TheReplacementGrantsNoBonus()
		{
			Outcome outcome = BuyOff();

			Assert.True(outcome.OriginalBonuses > 0);
			Assert.Equal(0, outcome.ReplacementBonuses);
		}

		[Fact]
		public void BuyingOffKeepsTheBonusInTheDataFile()
		{
			BuyOff();

			Assert.NotNull(KarmaUndoTests.Data("qualities.xml", "/chummer/qualities/quality", Removable)["bonus"]["notoriety"]);
		}

		private static Outcome BuyOff()
		{
			Outcome outcome = new Outcome();
			Quality original = null;
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				TreeView qualities = FormHost.ControlField<TreeView>(form, "treQualities");
				qualities.SelectedNode = qualities.Nodes.Cast<TreeNode>()
					.SelectMany(parent => parent.Nodes.Cast<TreeNode>())
					.Single(node => node.Tag.ToString() == original.InternalId);
				outcome.OriginalBonuses = BonusesOf(character, original);
				FormHost.Click(form, "cmdDeleteQuality_Click");

				outcome.Replacement = character.Qualities.Single(quality => quality.Name == Removable);
				outcome.ReplacementBonuses = BonusesOf(character, outcome.Replacement);
			}, loaded: character =>
			{
				character.Options.ConfirmDelete = false;
				original = KarmaUndoTests.AddQuality(character, Removable, QualitySource.MetatypeRemovable);
			});

			Assert.NotSame(original, outcome.Replacement);
			return outcome;
		}

		private static int BonusesOf(Character character, Quality quality)
		{
			return character.Improvements.Count(improvement =>
				improvement.ImproveSource == Improvement.ImprovementSource.Quality
				&& improvement.SourceName == quality.InternalId);
		}
	}
}
