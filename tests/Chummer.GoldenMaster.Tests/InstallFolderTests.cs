using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class InstallFolderTests
	{
		private readonly string folder = Scratch.Fresh(nameof(InstallFolderTests));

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
		private FormHost.Result WarnFrom(string startupPath)
		{
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, null);
			AppHost.SetStartupPath(startupPath);
			try
			{
				return FormHost.Shared.Run(nameof(InstallFolder.WarnIfReadOnly), result =>
				{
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

		// The test host's own folder is writable: only the StartupPath can make this warn.
		[Fact]
		public void AReadOnlyStartupPathWarnsOnceAndNamesTheFolder()
		{
			DenyCreatingFiles();

			FormHost.Result result = WarnFrom(folder);

			Assert.Null(result.Error);
			Assert.Equal(new[] { "Folder Not Writable" }, result.DialogTitles);
			string expected = "'Folder Not Writable' [OK] [Chummer cannot write to its folder: " + folder
				+ "  Saving the options, printing a character with a portrait"
				+ " and the backup before Career Mode will fail."
				+ " Move the Chummer folder to a place you can write to, for example into Documents.] -> OK";
			Assert.Equal(expected, Assert.Single(result.DialogTexts));
		}
	}
}
