using System;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Chummer
{
	// - Chummer keeps settings, portraits for the sheet and backups in its own folder
	// - a warning, not a stop: opening and printing without a portrait still work
	public static class InstallFolder
	{
		// Not in GlobalOptions: no options dialog shows it.
		public const string SilencedValue = "readonlyfolderwarningoff";

		// - DeleteOnClose: a killed start leaves no probe behind
		// - a folder that denies deleting keeps the probe: a finally would not help either
		public static bool IsWritable(string folder)
		{
			string probe = Path.Combine(folder, "write-check-" + Guid.NewGuid().ToString("N") + ".tmp");
			try
			{
				using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1,
					FileOptions.DeleteOnClose))
				{
				}
				return true;
			}
			catch (Exception ex) when (ChummerRegistry.IsAccessFailure(ex))
			{
				return false;
			}
		}

		public static void WarnIfReadOnly()
		{
			string folder = Application.StartupPath;
			if (IsSilenced() || IsWritable(folder))
				return;
			string text = LanguageManager.Instance.GetString("Message_InstallFolderReadOnly");
			string title = LanguageManager.Instance.GetString("MessageTitle_InstallFolderReadOnly");
			DialogResult again = MessageBox.Show(text.Replace("{0}", folder), title, MessageBoxButtons.YesNo,
				MessageBoxIcon.Warning);
			if (again == DialogResult.No)
				Silence();
		}

		private static bool IsSilenced()
		{
			using (RegistryKey key = Registry.CurrentUser.OpenSubKey(ChummerRegistry.Key))
				return key != null && Convert.ToString(key.GetValue(SilencedValue)) == "True";
		}

		// A failed write only means the warning comes again at the next start.
		private static void Silence()
		{
			try
			{
				using (RegistryKey key = Registry.CurrentUser.CreateSubKey(ChummerRegistry.Key))
					key.SetValue(SilencedValue, "True");
			}
			catch (Exception ex) when (ChummerRegistry.IsAccessFailure(ex))
			{
			}
		}
	}
}
