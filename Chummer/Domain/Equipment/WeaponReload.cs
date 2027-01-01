using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// What reloading a Weapon changed besides the Weapon.
	/// </summary>
	public sealed class WeaponReload
	{
		internal WeaponReload(IReadOnlyList<Gear> lstChanged, Gear objLeftOver, Gear objStack, Gear objOpened)
		{
			Changed = lstChanged;
			LeftOver = objLeftOver;
			Stack = objStack;
			Opened = objOpened;
		}

		/// <summary>
		/// Gear with another quantity than before.
		/// </summary>
		public IReadOnlyList<Gear> Changed { get; }

		/// <summary>
		/// New carried Gear: the rounds that were left of a Spare Clip. Null if there are none.
		/// </summary>
		public Gear LeftOver { get; }

		/// <summary>
		/// The Spare Clips or drums that Opened comes from. Null if no stack was opened.
		/// </summary>
		public Gear Stack { get; }

		/// <summary>
		/// New carried Gear: the one of the Stack that lost some of its rounds. Null if no stack was opened.
		/// </summary>
		public Gear Opened { get; }
	}
}
