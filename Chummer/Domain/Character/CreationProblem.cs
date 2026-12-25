using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// A rule that keeps a character in creation from starting its career.
	/// </summary>
	public sealed class CreationProblem
	{
		internal CreationProblem(CreationRule eRule, decimal decExcess = 0, int intLimit = 0, IReadOnlyList<EquipmentPlace> lstItems = null)
		{
			Rule = eRule;
			Excess = decExcess;
			Limit = intLimit;
			Items = lstItems ?? new EquipmentPlace[0];
		}

		public CreationRule Rule { get; }

		/// <summary>
		/// How far the character is above the limit: points, Nuyen, Essence or a number of items.
		/// </summary>
		public decimal Excess { get; }

		/// <summary>
		/// The highest value allowed, 0 for a rule without a number of its own.
		/// </summary>
		public int Limit { get; }

		/// <summary>
		/// The items to choose from, more than the Excess if the character may keep some.
		/// </summary>
		public IReadOnlyList<EquipmentPlace> Items { get; }
	}
}
