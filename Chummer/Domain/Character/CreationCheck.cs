using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// The rules a character in creation breaks, and what it has left over.
	/// </summary>
	public sealed class CreationCheck
	{
		private const decimal LeastEssence = 0.01m;

		private readonly List<CreationProblem> _lstProblems = new List<CreationProblem>();

		/// <param name="objCharacter">Character to check.</param>
		/// <param name="blnFreestyle">Whether the character is built without a budget of points.</param>
		public CreationCheck(Character objCharacter, bool blnFreestyle)
		{
			PointsLeft = new BuildPointCalculator(objCharacter).Calculate().Remaining;
			if (PointsLeft < 0 && !blnFreestyle)
				Add(CreationRule.Points, -PointsLeft);

			// The common limit holds for Negative Qualities alone, too.
			EnemyLimit objLimit = new EnemyLimit(objCharacter);
			if (objLimit.EnemiesOver > 0)
				Add(CreationRule.Enemies, objLimit.EnemiesOver, objLimit.EnemyMaximum);
			if (objLimit.TotalOver > 0)
				Add(CreationRule.NegativeQualities, objLimit.TotalOver, objLimit.TotalMaximum);

			NuyenLeft = new NuyenBudget(objCharacter).Remaining;
			if (NuyenLeft < 0)
				Add(CreationRule.Nuyen, -NuyenLeft);

			decimal decEssence = objCharacter.Essence;
			if (decEssence < LeastEssence && objCharacter.ESS.MetatypeMaximum > 0)
				Add(CreationRule.Essence, LeastEssence - decEssence);

			if (objCharacter.MagicianEnabled && objCharacter.MagicTradition == "")
				Add(CreationRule.Tradition);

			if (objCharacter.RESEnabled && objCharacter.TechnomancerStream == "")
				Add(CreationRule.Stream);

			IReadOnlyList<EquipmentPlace> lstRestricted = RestrictedItems.Of(objCharacter);
			int intAllowed = new ImprovementManager(objCharacter).ValueOf(Improvement.ImprovementType.RestrictedItemCount);
			if (lstRestricted.Count > intAllowed)
				Add(CreationRule.Availability, lstRestricted.Count - intAllowed, objCharacter.MaximumAvailability, lstRestricted);

			int intOverfilled = objCharacter.Options.EnforceCapacity ? OverfilledItems.Count(objCharacter) : 0;
			if (intOverfilled > 0)
				Add(CreationRule.Capacity, intOverfilled);

			Passed = objCharacter.IgnoreRules || _lstProblems.Count == 0;
		}

		/// <summary>
		/// BP or Karma left. Negative when the character spent too many.
		/// </summary>
		public int PointsLeft { get; }

		/// <summary>
		/// Nuyen left. Negative when the character spent too many.
		/// </summary>
		public long NuyenLeft { get; }

		public IReadOnlyList<CreationProblem> Problems
		{
			get { return _lstProblems; }
		}

		/// <summary>
		/// Whether the character may start its career. A character that ignores the rules always may.
		/// </summary>
		public bool Passed { get; }

		private void Add(CreationRule eRule, decimal decExcess = 0, int intLimit = 0, IReadOnlyList<EquipmentPlace> lstItems = null)
		{
			_lstProblems.Add(new CreationProblem(eRule, decExcess, intLimit, lstItems));
		}
	}
}
