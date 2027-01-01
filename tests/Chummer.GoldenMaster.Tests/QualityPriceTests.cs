using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.Fixtures;
using static Chummer.GoldenMaster.Tests.FormHost;
using static Chummer.GoldenMaster.Tests.KarmaPurchaseTests;
using static Chummer.GoldenMaster.Tests.KarmaRaiseTests;
using static Chummer.GoldenMaster.Tests.LearnedItems;

namespace Chummer.GoldenMaster.Tests
{
	// What a quality costs in karma, as both character forms show and count it.
	[Collection(AppHost.Collection)]
	public class QualityPriceTests
	{
		[Theory]
		[InlineData(Magician)]
		[InlineData(Fixtures.MagicianInCreation)]
		public void TheShownPrice(string fixture)
		{
			Form choice = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				FormHost.Click(form, "cmdAddQuality_Click");
				OpenAndPick(form, "treQualities", character.Qualities.Single().InternalId);

				string price = (5 * QualityRate).ToString();
				Assert.Equal(price, FormHost.ControlField<Label>(choice, "lblBP").Text);
				Assert.Equal(price + " " + Title("String_Karma"), FormHost.ControlField<Label>(form, "lblQualityBP").Text);
			}, dialog =>
			{
				choice = dialog;
				return PickQuality(dialog, "Ambidextrous", "Positive");
			}, character =>
			{
				character.BuildMethod = CharacterBuildMethod.Karma;
				character.Options.KarmaQuality = QualityRate;
				character.Options.ExceedPositiveQualities = true;
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 5 * QualityRate;
				character.Qualities.Clear();
			});
		}

		// The limit is 70 karma: a martial art costs 15 per rating, the quality 15.
		[Theory]
		[InlineData(3, true)]
		[InlineData(4, false)]
		public void MartialArtsCountTowardsTheLimitInCreation(int rating, bool added)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixtures.MagicianInCreation, (form, character) =>
			{
				FormHost.Click(form, "cmdAddQuality_Click");
				Assert.Equal(added ? 1 : 0, character.Qualities.Count);
			}, dialog => PickQuality(dialog, "Ambidextrous", "Positive"), character =>
			{
				character.BuildMethod = CharacterBuildMethod.Karma;
				character.Options.KarmaQuality = 3;
				character.Qualities.Clear();
				AddMartialArt(character, rating);
			});
			Assert.Equal(!added, result.DialogTitles.Contains(Title("MessageTitle_PositiveQualityLimit")));
		}
	}
}
