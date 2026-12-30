using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// The controls that fire and reload the selected Weapon.
	/// </summary>
	public sealed class AmmoPanel
	{
		private readonly IWin32Window _frmOwner;
		private readonly WeaponLoader _objLoader;
		private readonly IReadOnlyList<ToolStripMenuItem> _lstModes;
		private readonly Action<WeaponReload> _actReloaded;
		private readonly Action _actChanged;

		/// <param name="frmOwner">Form that owns the dialogs.</param>
		/// <param name="lstModes">A menu item for each FireMode, in their order.</param>
		/// <param name="actReloaded">Shows the Gear that reloading changed.</param>
		/// <param name="actChanged">Updates the form once the Weapon has changed.</param>
		public AmmoPanel(IWin32Window frmOwner, WeaponLoader objLoader, IReadOnlyList<ToolStripMenuItem> lstModes, Action<WeaponReload> actReloaded, Action actChanged)
		{
			_frmOwner = frmOwner;
			_objLoader = objLoader;
			_lstModes = lstModes;
			_actReloaded = actReloaded;
			_actChanged = actChanged;
		}

		/// <summary>
		/// Fire in the first mode the menu offers.
		/// </summary>
		public void Fire(Weapon objWeapon)
		{
			Fire(objWeapon, Enum.GetValues(typeof(FireMode)).Cast<FireMode>().First(enmMode => _lstModes[(int)enmMode].Enabled || enmMode == FireMode.LongBurst));
		}

		public void Fire(Weapon objWeapon, FireMode enmMode)
		{
			FireLimit enmLimit = WeaponFire.LimitOf(objWeapon, enmMode);
			if (enmLimit == FireLimit.OutOfAmmo)
			{
				ShowOutOfAmmo(LanguageManager.Instance.GetString("Message_OutOfAmmo"));
				return;
			}

			if (enmLimit == FireLimit.None || AcceptsLimit(enmLimit))
				WeaponFire.Fire(objWeapon, enmMode);
			_actChanged();
		}

		private static void ShowOutOfAmmo(string strMessage)
		{
			MessageBox.Show(strMessage, LanguageManager.Instance.GetString("MessageTitle_OutOfAmmo"), MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
		}

		private static bool AcceptsLimit(FireLimit enmLimit)
		{
			bool blnCanFire = enmLimit != FireLimit.NoFullBurst && enmLimit != FireLimit.NoSuppressiveFire;
			return MessageBox.Show(MessageFor(enmLimit), LanguageManager.Instance.GetString("MessageTitle_NotEnoughAmmo"),
				blnCanFire ? MessageBoxButtons.YesNo : MessageBoxButtons.OK, MessageBoxIcon.Exclamation) == DialogResult.Yes;
		}

		private static string MessageFor(FireLimit enmLimit)
		{
			switch (enmLimit)
			{
				case FireLimit.SingleShot:
					return LanguageManager.Instance.GetString("Message_NotEnoughAmmoSingleShot");
				case FireLimit.ShortenedShortBurst:
					return LanguageManager.Instance.GetString("Message_NotEnoughAmmoShortBurstShort");
				case FireLimit.ShortBurst:
					return LanguageManager.Instance.GetString("Message_NotEnoughAmmoShortBurst");
				case FireLimit.ShortenedLongBurst:
					return LanguageManager.Instance.GetString("Message_NotEnoughAmmoLongBurstShort");
				case FireLimit.NoFullBurst:
					return LanguageManager.Instance.GetString("Message_NotEnoughAmmoFullBurst");
				default:
					return LanguageManager.Instance.GetString("Message_NotEnoughAmmoSuppressiveFire");
			}
		}

		/// <param name="objVehicle">Vehicle that has the Weapon, null if the character carries it.</param>
		public void Reload(Weapon objWeapon, Vehicle objVehicle)
		{
			IReadOnlyList<Gear> lstAmmo = _objLoader.AmmunitionFor(objWeapon, objVehicle);
			if (lstAmmo.Count == 0)
			{
				ShowOutOfAmmo(LanguageManager.Instance.GetString("Message_OutOfAmmoType").Replace("{0}", objWeapon.DisplayAmmoCategory));
				return;
			}

			frmReload frmReloadWeapon = new frmReload();
			frmReloadWeapon.Ammo = lstAmmo.ToList();
			frmReloadWeapon.Count = WeaponLoader.SizesFor(objWeapon, objVehicle).Select(intRounds => intRounds.ToString()).ToList();
			frmReloadWeapon.ShowDialog(_frmOwner);
			if (frmReloadWeapon.DialogResult == DialogResult.Cancel)
				return;

			Gear objAmmo = lstAmmo.First(objGear => objGear.InternalId == frmReloadWeapon.SelectedAmmo);
			_actReloaded(_objLoader.Load(objWeapon, objVehicle, objAmmo, frmReloadWeapon.SelectedCount));
			_actChanged();
		}
	}
}
