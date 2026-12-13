using System;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class GetterBaselineTests
	{
		private const string TwoPieces = @"examples\Covert Ops Specialist.chum";
		private const string OnePiece = @"examples\Drone Rigger.chum";
		private const string StrongerThanBody =
			@"Horizon Adventures\Fistful of Credsticks\Cain.chum";
		private const string WeakerThanBody = @"examples\Smuggler.chum";
		private const string NoOption = null;

		[Theory]
		[MemberData(nameof(Fixtures.Characters), MemberType = typeof(Fixtures))]
		public void EveryFixtureMatchesItsGetterBaseline(string relativePath)
		{
			string getters = Fixtures.InCulture(Fixtures.Baseline,
				() => GetterBaseline.Of(Fixtures.Load(relativePath, new RecordingMugshotStore())));
			string baseline = Baselines.PathFor(Baselines.GetterRoot, relativePath,
				Fixtures.Baseline);
			Baselines.AssertMatches(baseline, getters);
		}

		// - no fixture turns these options on: each case switches one on after loading
		// - the case without an option is the value the getter baseline holds
		[Theory]
		[InlineData(TwoPieces, NoOption, "-5 | -3")]
		[InlineData(TwoPieces, "IgnoreArmorEncumbrance", "0 | 0")]
		[InlineData(TwoPieces, "NoSingleArmorEncumbrance", "-5 | -3")]
		[InlineData(OnePiece, NoOption, "-1 | 0")]
		[InlineData(OnePiece, "NoSingleArmorEncumbrance", "0 | 0")]
		[InlineData(StrongerThanBody, NoOption, "-1 | 0")]
		[InlineData(StrongerThanBody, "AlternateArmorEncumbrance", "0 | 0")]
		[InlineData(WeakerThanBody, NoOption, "-1 | 0")]
		[InlineData(WeakerThanBody, "AlternateArmorEncumbrance", "-1 | -1")]
		public void AnEncumbranceOptionChangesThePenalty(string relativePath, string option,
			string expected)
		{
			string penalty = Fixtures.InCulture(Fixtures.Baseline, () =>
			{
				Character character = Fixtures.Load(relativePath, new RecordingMugshotStore());
				SwitchOn(character.Options, option);
				return character.BallisticArmorEncumbrance + " | "
					+ character.ImpactArmorEncumbrance;
			});
			Assert.Equal(expected, penalty);
		}

		private static void SwitchOn(CharacterOptions options, string option)
		{
			switch (option)
			{
				case NoOption:
					return;
				case "IgnoreArmorEncumbrance":
					options.IgnoreArmorEncumbrance = true;
					return;
				case "NoSingleArmorEncumbrance":
					options.NoSingleArmorEncumbrance = true;
					return;
				case "AlternateArmorEncumbrance":
					options.AlternateArmorEncumbrance = true;
					return;
				default:
					throw new ArgumentException("Unknown option " + option + ".", nameof(option));
			}
		}
	}
}
