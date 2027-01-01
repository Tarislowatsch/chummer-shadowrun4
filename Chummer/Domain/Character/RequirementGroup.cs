using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// Requirements that belong together, and that the character does not meet.
	/// </summary>
	public sealed class RequirementGroup
	{
		internal RequirementGroup(bool blnAnyOf, IReadOnlyList<Requirement> lstMissing)
		{
			AnyOf = blnAnyOf;
			Missing = lstMissing;
		}

		/// <summary>
		/// Whether one of them is enough.
		/// </summary>
		public bool AnyOf { get; }

		public IReadOnlyList<Requirement> Missing { get; }
	}
}
