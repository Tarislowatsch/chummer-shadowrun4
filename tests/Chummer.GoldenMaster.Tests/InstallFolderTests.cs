using System;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class InstallFolderTests : IDisposable
	{
		private const string ChummerKey = @"Software\Chummer";

		private readonly string folder = Scratch.Fresh(nameof(InstallFolderTests));

		// A No from an earlier test would silence the warning.
		public InstallFolderTests()
		{
			ClearChummerKey();
		}

		public void Dispose()
		{
			ClearChummerKey();
		}

		// - DeleteSubKey takes only an empty key: a real HKCU\Software is never empty
		// - AppHostTests expects the sandbox without Software
		private static void ClearChummerKey()
		{
			Registry.CurrentUser.DeleteSubKeyTree(ChummerKey, false);
			Registry.CurrentUser.DeleteSubKey("Software", false);
		}

		private static string StoredSilence()
		{
			using (RegistryKey key = Registry.CurrentUser.OpenSubKey(ChummerKey))
				return key?.GetValue(InstallFolder.SilencedValue) as string;
		}

		// What an unpacked ZIP below Program Files gives a user: reading, but no new files.
		private void DenyCreatingFiles()
		{
			DirectoryInfo directory = new DirectoryInfo(folder);
			DirectorySecurity acl = directory.GetAccessControl();
			acl.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User,
				FileSystemRights.CreateFiles, AccessControlType.Deny));
			directory.SetAccessControl(acl);
		}

		// Main loads the language first: its English strings come from the StartupPath.
		private FormHost.Result WarnFrom(string startupPath, params int[] buttons)
		{
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, null);
			AppHost.SetStartupPath(startupPath);
			try
			{
				return FormHost.Shared.Run(nameof(InstallFolder.WarnIfReadOnly), result =>
				{
					if (buttons.Length > 0)
						result.Buttons = buttons;
					InstallFolder.WarnIfReadOnly();
					return null;
				});
			}
			finally
			{
				AppHost.RedirectStartupPath();
			}
		}

		[Fact]
		public void AWritableFolderIsWritableAndKeepsNoProbe()
		{
			Assert.True(InstallFolder.IsWritable(folder));
			Assert.Empty(Directory.GetFileSystemEntries(folder));
		}

		[Fact]
		public void AFolderWithoutTheRightToCreateFilesIsNotWritable()
		{
			DenyCreatingFiles();

			Assert.False(InstallFolder.IsWritable(folder));
		}

		[Fact]
		public void AMissingFolderIsNotWritable()
		{
			Assert.False(InstallFolder.IsWritable(Path.Combine(folder, "missing")));
		}

		[Fact]
		public void AWritableStartupPathShowsNoWarning()
		{
			FormHost.Result result = WarnFrom(folder);

			Assert.Null(result.Error);
			Assert.Empty(result.DialogTitles);
		}

		// - the test host's own folder is writable: only the StartupPath can make this warn
		// - button labels follow the Windows language: the text is compared without them
		[Fact]
		public void AReadOnlyStartupPathWarnsAndYesKeepsTheWarning()
		{
			AppHost.CreateVolatileCurrentUserKey(ChummerKey);
			DenyCreatingFiles();

			FormHost.Result result = WarnFrom(folder, FormHost.IDYES);

			Assert.Null(result.Error);
			Assert.Equal(new[] { "Folder Not Writable" }, result.DialogTitles);
			string expected = "[Chummer cannot write to its folder: " + folder
				+ "  Saving the options, printing a character with a portrait"
				+ " and the backup before Career Mode will fail."
				+ " Move the Chummer folder to a place you can write to, for example into Documents."
				+ "  Show this warning again at the next start?]";
			Assert.Contains(expected, Assert.Single(result.DialogTexts));
			Assert.Null(StoredSilence());
		}

		[Fact]
		public void NoTurnsTheWarningOffForTheNextStart()
		{
			AppHost.CreateVolatileCurrentUserKey(ChummerKey);
			DenyCreatingFiles();

			FormHost.Result first = WarnFrom(folder);
			FormHost.Result second = WarnFrom(folder);

			Assert.Null(first.Error);
			Assert.Single(first.DialogTitles);
			Assert.Equal("True", StoredSilence());
			Assert.Null(second.Error);
			Assert.Empty(second.DialogTitles);
		}

		// - the sandbox refuses a new Chummer key, as a locked-down HKCU would
		// - the start goes on: the warning only comes again
		[Fact]
		public void ANoThatCannotBeSavedStillLetsTheStartGoOn()
		{
			DenyCreatingFiles();

			FormHost.Result first = WarnFrom(folder);
			FormHost.Result second = WarnFrom(folder);

			Assert.Null(first.Error);
			Assert.Null(second.Error);
			Assert.Equal(2, first.DialogTitles.Concat(second.DialogTitles).Count());
		}
	}
}
