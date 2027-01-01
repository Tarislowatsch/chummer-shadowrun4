using System;

namespace Chummer
{
	/// <summary>
	/// How far a character in creation is above the limits for Enemies and Negative Qualities.
	/// </summary>
	public sealed class EnemyLimit
	{
		/// <param name="objCharacter">Character to check.</param>
		/// <param name="intNewPoints">Points of an Enemy that is about to be added.</param>
		/// <param name="intNewQualityPoints">BP that a Negative Quality about to be added gives.</param>
		public EnemyLimit(Character objCharacter, int intNewPoints = 0, int intNewQualityPoints = 0)
		{
			bool blnKarma = objCharacter.BuildMethod == CharacterBuildMethod.Karma;
			int intEnemyCost = objCharacter.ContactCost;
			EnemyMaximum = blnKarma ? 50 : 25;
			TotalMaximum = blnKarma ? 70 : 35;

			if (objCharacter.IgnoreRules)
				return;

			// A free Enemy gives no points, so it does not use up the limit.
			int intEnemies = (intNewPoints + objCharacter.EnemyPoints) * intEnemyCost;
			EnemiesOver = PointsAbove(intEnemies, EnemyMaximum, intEnemyCost);

			if (objCharacter.Options.ExceedNegativeQualities)
				return;

			// The BP of a Negative Quality are negative.
			int intPoints = intNewQualityPoints + new ImprovementManager(objCharacter).ValueOf(Improvement.ImprovementType.FreeNegativeQualities);
			foreach (Quality objQuality in objCharacter.Qualities)
			{
				if (objQuality.Type == QualityType.Negative && objQuality.ContributeToLimit)
					intPoints -= objQuality.BP;
			}
			int intQualities = intPoints * (blnKarma ? objCharacter.Options.KarmaQuality : 1);
			TotalOver = PointsAbove(intEnemies + intQualities, TotalMaximum, intEnemyCost);
		}

		/// <summary>
		/// BP or Karma that Enemies may give.
		/// </summary>
		public int EnemyMaximum { get; private set; }

		/// <summary>
		/// BP or Karma that Enemies and Negative Qualities may give together.
		/// </summary>
		public int TotalMaximum { get; private set; }

		/// <summary>
		/// Rating points the Enemies are above their own limit.
		/// </summary>
		public int EnemiesOver { get; private set; }

		/// <summary>
		/// Rating points the Enemies and Negative Qualities are above their common limit.
		/// </summary>
		public int TotalOver { get; private set; }

		/// <summary>
		/// Rating points that have to go to meet both limits.
		/// </summary>
		public int PointsOver
		{
			get { return Math.Max(EnemiesOver, TotalOver); }
		}

		// - rounds up: a rating point that only partly fits has to go
		// - a house rule can set the cost to 0: the qualities alone can still be above the limit
		private static int PointsAbove(int intTotal, int intMaximum, int intCost)
		{
			int intDivisor = Math.Max(1, intCost);
			return Math.Max(0, intTotal - intMaximum + intDivisor - 1) / intDivisor;
		}
	}
}
