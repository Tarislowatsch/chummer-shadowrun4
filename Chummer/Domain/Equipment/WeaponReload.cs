using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// What reloading a Weapon changed besides the Weapon.
	/// </summary>
	public sealed class WeaponReload
	{
		internal WeaponReload(IReadOnlyList<Gear> lstChanged, Gear objLeftOver)
		{
			Changed = lstChanged;
			LeftOver = objLeftOver;
		}

		/// <summary>
		/// Gear with another quantity than before.
		/// </summary>
		public IReadOnlyList<Gear> Changed { get; }

		/// <summary>
		/// New carried Gear: the rounds that were left of a Spare Clip. Null if there are none.
		/// </summary>
		public Gear LeftOver { get; }
	}
}
