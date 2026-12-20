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
		public EnemyLimit(Character objCharacter, int intNewPoints = 0)
		{
			bool blnKarma = objCharacter.BuildMethod == CharacterBuildMethod.Karma;
			int intCost = blnKarma ? objCharacter.Options.KarmaQuality : 1;
			EnemyMaximum = blnKarma ? 50 : 25;
			TotalMaximum = blnKarma ? 70 : 35;

			if (objCharacter.IgnoreRules)
				return;

			// A free Enemy gives no points, so it does not use up the limit.
			int intPoints = intNewPoints;
			foreach (Contact objContact in objCharacter.Contacts)
			{
				if (objContact.EntityType == ContactType.Enemy && !objContact.Free)
					intPoints += objContact.Points;
			}
			EnemiesOver = PointsAbove(intPoints, EnemyMaximum, intCost);

			if (objCharacter.Options.ExceedNegativeQualities)
				return;

			// The BP of a Negative Quality are negative.
			intPoints += new ImprovementManager(objCharacter).ValueOf(Improvement.ImprovementType.FreeNegativeQualities);
			foreach (Quality objQuality in objCharacter.Qualities)
			{
				if (objQuality.Type == QualityType.Negative && objQuality.ContributeToLimit)
					intPoints -= objQuality.BP;
			}
			TotalOver = PointsAbove(intPoints, TotalMaximum, intCost);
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

		// Rounds up: a rating point that only partly fits has to go.
		private static int PointsAbove(int intPoints, int intMaximum, int intCost)
		{
			int intOver = intPoints * intCost - intMaximum;
			return intOver > 0 ? (intOver + intCost - 1) / intCost : 0;
		}
	}
}
