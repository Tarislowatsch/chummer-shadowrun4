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
		private readonly Func<WeaponHolder> _funcSelected;
		private readonly IReadOnlyList<Control> _lstButtons;
		private readonly Label _lblRemaining;
		private readonly ComboBox _cboSlots;
		private readonly IReadOnlyList<ToolStripMenuItem> _lstModes;
		private readonly Action<WeaponReload> _actReloaded;
		private readonly Action _actChanged;
		private bool _blnFilling;

		/// <param name="frmOwner">Form that owns the dialogs.</param>
		/// <param name="funcSelected">Finds the Weapon the user has selected.</param>
		/// <param name="lstButtons">Buttons that need a Weapon with rounds.</param>
		/// <param name="lblRemaining">Shows the rounds in the active slot.</param>
		/// <param name="cboSlots">Lists the slots of the Weapon.</param>
		/// <param name="lstModes">A menu item for each FireMode, in their order.</param>
		/// <param name="actReloaded">Shows the Gear that reloading changed.</param>
		/// <param name="actChanged">Updates the form once the Weapon has changed.</param>
		public AmmoPanel(IWin32Window frmOwner, WeaponLoader objLoader, Func<WeaponHolder> funcSelected, IReadOnlyList<Control> lstButtons, Label lblRemaining,
			ComboBox cboSlots, IReadOnlyList<ToolStripMenuItem> lstModes, Action<WeaponReload> actReloaded, Action actChanged)
		{
			_frmOwner = frmOwner;
			_objLoader = objLoader;
			_funcSelected = funcSelected;
			_lstButtons = lstButtons;
			_lblRemaining = lblRemaining;
			_cboSlots = cboSlots;
			_lstModes = lstModes;
			_actReloaded = actReloaded;
			_actChanged = actChanged;
		}

		private void Enable(bool blnEnabled)
		{
			foreach (Control objControl in _lstButtons.Append(_cboSlots))
				objControl.Enabled = blnEnabled;
		}

		/// <summary>
		/// Offer what the selected Weapon can do, nothing if there is none.
		/// </summary>
		public void Show()
		{
			WeaponHolder objSelected = _funcSelected();
			Weapon objWeapon = objSelected.Weapon;
			bool blnUsesRounds = objWeapon != null && WeaponFire.UsesRounds(objWeapon);
			// Only once: a button that goes off in between loses the focus.
			Enable(blnUsesRounds);
			if (!blnUsesRounds)
			{
				_lblRemaining.Text = "";
				return;
			}

			_lblRemaining.Text = objWeapon.AmmoRemaining.ToString();
			for (int i = 0; i < _lstModes.Count; i++)
				_lstModes[i].Enabled = WeaponFire.Allows(objWeapon, (FireMode)i);
			_lstModes[(int)FireMode.FullBurst].Text = LanguageManager.Instance.GetString("String_FullBurst").Replace("{0}", objWeapon.FullBurst.ToString());
			_lstModes[(int)FireMode.SuppressiveFire].Text = LanguageManager.Instance.GetString("String_SuppressiveFire").Replace("{0}", objWeapon.Suppressive.ToString());

			_blnFilling = true;
			_cboSlots.ValueMember = "Value";
			_cboSlots.DisplayMember = "Name";
			_cboSlots.DataSource = _objLoader.SlotsOf(objWeapon, objSelected.Vehicle);
			_cboSlots.SelectedValue = objWeapon.ActiveAmmoSlot.ToString();
			if (_cboSlots.SelectedIndex == -1)
				_cboSlots.SelectedIndex = 0;
			_blnFilling = false;
		}

		/// <summary>
		/// Fire from the slot the user chose in the list.
		/// </summary>
		public void ChooseSlot()
		{
			Weapon objWeapon = _funcSelected().Weapon;
			if (_blnFilling || objWeapon == null)
				return;
			objWeapon.ActiveAmmoSlot = Convert.ToInt32(_cboSlots.SelectedValue);
			_actChanged();
		}

		/// <summary>
		/// Fire in the first mode the menu offers.
		/// </summary>
		public void Fire()
		{
			Fire(Enum.GetValues(typeof(FireMode)).Cast<FireMode>().First(enmMode => _lstModes[(int)enmMode].Enabled || enmMode == FireMode.LongBurst));
		}

		public void Fire(FireMode enmMode)
		{
			Weapon objWeapon = _funcSelected().Weapon;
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

		public void Reload()
		{
			WeaponHolder objSelected = _funcSelected();
			Weapon objWeapon = objSelected.Weapon;
			Vehicle objVehicle = objSelected.Vehicle;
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
