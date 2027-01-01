using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// What an undone karma expense changed on the character.
	/// </summary>
	public sealed class KarmaUndoResult
	{
		/// <summary>
		/// InternalIds of what left the character, except with a Quality.
		/// </summary>
		public List<string> RemovedIds { get; } = new List<string>();

		/// <summary>
		/// What came or went with a Quality, null if the expense was for something else.
		/// </summary>
		public QualityChange QualityChange { get; internal set; }
	}
}
