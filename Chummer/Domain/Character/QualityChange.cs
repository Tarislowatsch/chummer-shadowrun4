using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// What came to a character and what left it with a Quality or a Metatype.
	/// </summary>
	public sealed class QualityChange
	{
		/// <summary>
		/// The new Qualities, the one the user asked for first.
		/// </summary>
		public List<Quality> Qualities { get; } = new List<Quality>();

		/// <summary>
		/// The new Critter Powers.
		/// </summary>
		public List<CritterPower> CritterPowers { get; } = new List<CritterPower>();

		/// <summary>
		/// The new Weapons.
		/// </summary>
		public List<Weapon> Weapons { get; } = new List<Weapon>();

		/// <summary>
		/// InternalIds of the Qualities, Critter Powers and Weapons that left.
		/// </summary>
		public List<string> RemovedIds { get; } = new List<string>();

		/// <summary>
		/// The limits that took points from the Attributes, each one once.
		/// </summary>
		public List<CreationLimit> MetLimits { get; } = new List<CreationLimit>();
	}
}
