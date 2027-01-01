using System;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// What the loaded rounds are enough for, if not for the whole attack.
	/// </summary>
	public enum FireLimit
	{
		None,
		OutOfAmmo,
		SingleShot,
		ShortenedShortBurst,
		ShortBurst,
		ShortenedLongBurst,
		NoFullBurst,
		NoSuppressiveFire,
	}

	/// <summary>
	/// Uses up the rounds loaded in a Weapon.
	/// </summary>
	public static class WeaponFire
	{
		private const int ShortBurstRounds = 3;
		private const int LongBurstRounds = 6;

		/// <summary>
		/// Whether the Weapon is loaded with rounds: a grenade is not.
		/// </summary>
		public static bool UsesRounds(Weapon objWeapon)
		{
			return WeaponLoader.SizesFor(objWeapon, null).Any(intRounds => intRounds > 0);
		}

		/// <summary>
		/// Whether the Weapon can fire that way at all.
		/// </summary>
		public static bool Allows(Weapon objWeapon, FireMode enmMode)
		{
			switch (enmMode)
			{
				case FireMode.SingleShot:
					// Melee Weapons with Ammo are considered to be Single Shot.
					return objWeapon.AllowMode("SS") || objWeapon.AllowMode("SA") || objWeapon.WeaponType == "Melee";
				case FireMode.ShortBurst:
					return objWeapon.AllowMode("BF") || objWeapon.AllowMode("FA");
				default:
					return objWeapon.AllowMode("FA");
			}
		}

		/// <summary>
		/// What the loaded rounds are enough for, None if nothing is missing.
		/// </summary>
		public static FireLimit LimitOf(Weapon objWeapon, FireMode enmMode)
		{
			int intLoaded = objWeapon.AmmoRemaining;
			if (intLoaded == 0)
				return FireLimit.OutOfAmmo;
			if (intLoaded >= RoundsOf(objWeapon, enmMode))
				return FireLimit.None;
			if (enmMode == FireMode.FullBurst)
				return FireLimit.NoFullBurst;
			if (enmMode == FireMode.SuppressiveFire)
				return FireLimit.NoSuppressiveFire;
			if (intLoaded == 1)
				return FireLimit.SingleShot;
			if (intLoaded == ShortBurstRounds)
				return FireLimit.ShortBurst;
			return intLoaded < ShortBurstRounds ? FireLimit.ShortenedShortBurst : FireLimit.ShortenedLongBurst;
		}

		/// <summary>
		/// Fire the Weapon, with the rounds that are left if they are not enough.
		/// </summary>
		public static void Fire(Weapon objWeapon, FireMode enmMode)
		{
			objWeapon.AmmoRemaining -= Math.Min(objWeapon.AmmoRemaining, RoundsOf(objWeapon, enmMode));
		}

		private static int RoundsOf(Weapon objWeapon, FireMode enmMode)
		{
			switch (enmMode)
			{
				case FireMode.SingleShot:
					return 1;
				case FireMode.ShortBurst:
					return ShortBurstRounds;
				case FireMode.LongBurst:
					return LongBurstRounds;
				case FireMode.FullBurst:
					return objWeapon.FullBurst;
				default:
					return objWeapon.Suppressive;
			}
		}
	}
}
