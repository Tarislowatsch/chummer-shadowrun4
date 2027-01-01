using System;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.Fixtures;
using static Chummer.GoldenMaster.Tests.FormHost;
using static Chummer.GoldenMaster.Tests.KarmaRaiseTests;
using static Chummer.GoldenMaster.Tests.LearnedItems;
using static Chummer.GoldenMaster.Tests.LearningForm;

namespace Chummer.GoldenMaster.Tests
{
	// - what a character may still learn, and the message when a rule forbids it
	// - maneuvers and advantages in creation: CreationLimitTests
	[Collection(AppHost.Collection)]
	public class LearningLimitTests
	{
		// Career mode keeps the limit even when the rules are ignored.
		[Theory]
		[InlineData(1, 1, false, false)]
		[InlineData(1, 2, false, true)]
		[InlineData(2, 3, false, false)]
		[InlineData(2, 4, false, true)]
		[InlineData(1, 2, true, true)]
		public void AManeuverInCareer(int rating, int maneuvers, bool ignoreRules, bool refused)
		{
			AssertAdding(Magician, form => FormHost.Click(form, "cmdAddManeuver_Click"), character =>
			{
				character.IgnoreRules = ignoreRules;
				AddMartialArtWithManeuvers(character, rating, maneuvers);
			}, "Title_SelectMartialArtManeuver", refused ? "MartialArtManeuverLimit" : null, "MartialArtManeuverLimit");
		}

		[Theory]
		[InlineData(2, 1, false, false)]
		[InlineData(2, 2, false, true)]
		[InlineData(2, 2, true, false)]
		public void AnAdvantageInCareer(int rating, int advantages, bool ignoreRules, bool refused)
		{
			AssertAdding(Magician, ClickAddAdvantage, character =>
			{
				character.IgnoreRules = ignoreRules;
				AddMartialArt(character, rating);
				SetAdvantages(character, character.MartialArts.Single(), advantages);
			}, "Title_SelectMartialArtAdvantage", refused ? "MartialArtAdvantageLimit" : null,
				"MartialArtAdvantageLimit", "Arnis De Mano");
		}

		[Theory]
		[InlineData(Magician, false)]
		[InlineData(MagicianInCreation, false)]
		[InlineData(MagicianInCreation, true)]
		public void TheAdvantageLimitShowsTheTranslatedArt(string fixture, bool lowersRating)
		{
			string text = TranslatedLoad.InLanguage<GermanForm>("de", worker => worker.AdvantageLimit(fixture, lowersRating)).Single();
			Assert.Contains(" Boxen ", " " + CreationLimitTests.Message(text).Replace(".", " ") + " ");
		}

		public sealed class GermanForm : LanguageWorker
		{
			public string[] AdvantageLimit(string fixture, bool lowersRating)
			{
				return FormHost.Shared.OpenChecked(fixture, (form, character) =>
				{
					if (lowersRating)
					{
						KarmaPurchaseTests.OpenAndPick(form, "treMartialArts", "Boxing");
						FormHost.ControlField<NumericUpDown>(form, "nudMartialArtsRating").Value = 1;
					}
					else
						ClickAddAdvantage(form);
				}, dialog => false, character =>
				{
					character.IgnoreRules = false;
					AddMartialArt(character, 2, "Boxing");
					SetAdvantages(character, character.MartialArts.Single(), 2);
				}).DialogTexts;
			}
		}

		// Ignored rules do not help a complex form that takes no options at all.
		[Theory]
		[InlineData(TechnomancerInCreation, "2", 1, false, null)]
		[InlineData(TechnomancerInCreation, "2", 2, false, "ConntAddComplexFormOptionLimit")]
		[InlineData(TechnomancerInCreation, "2", 2, true, null)]
		[InlineData(TechnomancerInCreation, "0", 0, false, "CannotAddComplexFormOption")]
		[InlineData(TechnomancerInCreation, "0", 0, true, "CannotAddComplexFormOption")]
		[InlineData(Technomancer, "2", 1, false, null)]
		[InlineData(Technomancer, "2", 2, false, "ConntAddComplexFormOptionLimit")]
		[InlineData(Technomancer, "2", 2, true, null)]
		[InlineData(Technomancer, "0", 0, false, "CannotAddComplexFormOption")]
		[InlineData(Technomancer, "0", 0, true, "CannotAddComplexFormOption")]
		public void AComplexFormOption(string fixture, string capacity, int options, bool ignoreRules, string refusal)
		{
			AssertAdding(fixture, ClickAddOption, character =>
			{
				character.IgnoreRules = ignoreRules;
				AddComplexForm(character, false);
				TechProgram program = character.TechPrograms.Single();
				program.Capacity = capacity;
				program.Options.AddRange(Enumerable.Range(0, options).Select(i => new TechProgramOption(character)));
			}, "Title_SelectProgramOption", refusal, "CannotAddComplexFormOption", capacity);
		}

		// Both ratings count from Resonance, a maximum of null means the complex form has none.
		[Theory]
		[InlineData(null, -2, true, true)]
		[InlineData(null, -1, true, false)]
		[InlineData(null, 0, false, false)]
		[InlineData(-1, -2, true, false)]
		[InlineData(-1, -1, false, false)]
		[InlineData(1, -1, true, false)]
		[InlineData(1, 0, false, false)]
		public void TheRatingOfAComplexForm(int? maximum, int rating, bool before, bool after)
		{
			AssertRaising(character =>
			{
				TechProgram program = character.TechPrograms.Single();
				int resonance = character.RES.TotalValue;
				program.MaxRating = maximum == null ? 0 : resonance + maximum.Value;
				program.Rating = resonance + rating;
				return program.InternalId;
			}, before, after);
		}

		[Theory]
		[InlineData(1, true, true)]
		[InlineData(2, true, false)]
		[InlineData(3, false, false)]
		public void TheRatingOfAnOption(int rating, bool before, bool after)
		{
			AssertRaising(character =>
			{
				TechProgramOption option = character.TechPrograms.Single().Options.Single();
				option.MaxRating = 3;
				option.Rating = rating;
				return option.InternalId;
			}, before, after);
		}

		private static void AssertRaising(Func<Character, string> prepare, bool before, bool after)
		{
			string id = null;
			FormHost.Shared.OpenChecked(Technomancer, (form, character) =>
			{
				Button raise = FormHost.ControlField<Button>(form, "cmdImproveComplexForm");
				KarmaPurchaseTests.OpenAndPick(form, "treComplexForms", id);
				Assert.Equal(before, raise.Enabled);
				if (!before)
					return;

				FormHost.Click(form, "cmdImproveComplexForm_Click");

				Assert.Equal(after, raise.Enabled);
			}, loaded: character =>
			{
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 1000;
				AddComplexForm(character, true);
				id = prepare(character);
			});
		}

		// - without a refusal the dialog for the choice opens
		// - refusal and title are the keys without their prefix
		private static void AssertAdding(string fixture, Action<Form> add, Action<Character> prepare,
			string choice, string refusal, string title, string value = "")
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) => add(form),
				dialog => false, character =>
				{
					character.Karma = 1000;
					prepare(character);
				});

			Assert.Equal(new[] { Title(refusal == null ? choice : "MessageTitle_" + title) }, result.DialogTitles);
			if (refusal != null)
				Assert.Equal(Text("Message_" + refusal, value), CreationLimitTests.Message(result.DialogTexts.Single()));
		}
	}
}
