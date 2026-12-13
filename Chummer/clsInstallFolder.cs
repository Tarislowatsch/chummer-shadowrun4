using System;
using System.IO;
using System.Security;
using System.Windows.Forms;

namespace Chummer
{
	// - Chummer keeps settings, portraits for the sheet and backups in its own folder
	// - a warning, not a stop: opening and printing without a portrait still work
	public static class InstallFolder
	{
		// DeleteOnClose: the probe is gone even if the process dies right after.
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
			catch (Exception ex)
				when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
			{
				return false;
			}
		}

		public static void WarnIfReadOnly()
		{
			string folder = Application.StartupPath;
			if (IsWritable(folder))
				return;
			string text = LanguageManager.Instance.GetString("Message_InstallFolderReadOnly");
			string title = LanguageManager.Instance.GetString("MessageTitle_InstallFolderReadOnly");
			MessageBox.Show(string.Format(text, folder), title, MessageBoxButtons.OK,
				MessageBoxIcon.Warning);
		}
	}
}
