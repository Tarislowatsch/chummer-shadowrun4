using System;
using System.Drawing;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Totals of the creation form that no fixture reaches: every fixture has a budget and no house rule.
	[Collection(AppHost.Collection)]
	public class BuildPointTotalTests
	{
		private const string Fixture = @"examples\Combat Mage.chum";

		// - the limit is 35 BP or 70 Karma
		// - in Karma a quality counts double, the default of KarmaQuality
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 35, 0)]
		[InlineData(CharacterBuildMethod.BP, 36, 1)]
		[InlineData(CharacterBuildMethod.BP, 50, 15)]
		[InlineData(CharacterBuildMethod.Karma, 35, 0)]
		[InlineData(CharacterBuildMethod.Karma, 36, 2)]
		[InlineData(CharacterBuildMethod.Karma, 50, 30)]
		public void NegativeQualitiesAboveTheLimitAreNotRefunded(CharacterBuildMethod method, int worth, int lost)
		{
			Action<Character> probe = character =>
			{
				character.BuildMethod = method;
				character.Contacts.Clear();
				character.Qualities.Clear();
				character.Qualities.Add(new Quality(character) { Name = "Probe", Type = QualityType.Negative, BP = -worth });
			};

			int without = Remaining(probe);
			int with = Remaining(probe + (character => character.Options.ExceedNegativeQualitiesLimit = true));

			Assert.Equal(lost, without - with);
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, 20)]
		[InlineData(CharacterBuildMethod.Karma, false, 0)]
		[InlineData(CharacterBuildMethod.Karma, true, 60)]
		public void TheMetatypeLowersTheRest(CharacterBuildMethod method, bool houseRule, int cost)
		{
			Action<Character> probe = character =>
			{
				character.BuildMethod = method;
				character.Options.MetatypeCostsKarma = houseRule;
				character.Options.MetatypeCostsKarmaMultiplier = 3;
				character.MetatypeBP = 0;
			};

			Assert.Equal(cost, Remaining(probe) - Remaining(probe + (character => character.MetatypeBP = 20)));
		}

		// - without a budget the status bar shows what is spent, at least twice the attributes
		// - orange marks a total below that minimum
		[Theory]
		[InlineData(0, 370, false)]
		[InlineData(-300, 360, true)]
		public void WithoutABudgetTheSpentPointsShow(int quality, int expected, bool belowMinimum)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				ToolStripStatusLabel total = FormHost.ControlField<ToolStripStatusLabel>(form, "tssBP");
				Assert.Equal(expected.ToString(), total.Text);
				Assert.Equal(belowMinimum ? Color.OrangeRed : SystemColors.ControlText, total.ForeColor);
			}, loaded: character =>
			{
				character.BuildPoints = 0;
				character.Qualities.Add(new Quality(character) { Name = "Probe", Type = QualityType.Negative, BP = quality });
			});
		}

		private static int Remaining(Action<Character> loaded)
		{
			int remaining = 0;
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
				remaining = Convert.ToInt32(FormHost.ControlField<ToolStripStatusLabel>(form, "tssBPRemain").Text),
				loaded: loaded);
			return remaining;
		}
	}
}
