using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What an initiation or submersion grade gives.
	internal static class GradeBonuses
	{
		internal static int Grade(Character character)
		{
			return character.MAGEnabled ? character.InitiateGrade : character.SubmersionGrade;
		}

		internal static int Maximum(Character character)
		{
			return character.MAGEnabled ? character.MAG.TotalMaximum : character.RES.TotalMaximum;
		}

		internal static bool IsGradeBonus(Improvement improvement)
		{
			return improvement.ImproveSource == Improvement.ImprovementSource.Initiation
				|| improvement.ImproveSource == Improvement.ImprovementSource.Submersion;
		}

		internal static void Follow(Character character, Metamagic echo)
		{
			ImprovementManager manager = new ImprovementManager(character);
			manager.RemoveImprovements(echo.SourceType, echo.InternalId);
			manager.CreateImprovements(echo.SourceType, echo.InternalId, echo.Bonus, false,
				Grade(character), echo.DisplayNameShort);
			manager.Commit();
		}

		// The follower's bonus is the grade itself.
		internal static void AssertFollows(Character character, Metamagic follower)
		{
			Improvement granted = character.Improvements.Single(entry => entry.SourceName == follower.InternalId);
			Assert.Equal(follower.SourceType, granted.ImproveSource);
			Assert.Equal(Grade(character), granted.Value);
		}
	}
}
