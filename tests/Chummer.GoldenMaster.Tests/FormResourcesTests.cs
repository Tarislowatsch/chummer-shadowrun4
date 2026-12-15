using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class FormResourcesTests
	{
		// - ComponentResourceManager looks for "<type>.resources", the folder plays no part
		// - most dialogs never open in a test: a wrong name fails only in the hands of a user
		[Fact]
		public void EveryFormResxIsNamedAfterItsClass()
		{
			Assembly app = typeof(Character).Assembly;
			string chummerDir = Path.Combine(Fixtures.RepoRoot, "Chummer");
			string[] stems = Directory.GetFiles(chummerDir, "*.resx", SearchOption.AllDirectories)
				.Where(path => Path.GetDirectoryName(path) != Path.Combine(chummerDir, "Properties"))
				.Select(path => Path.GetFileNameWithoutExtension(path))
				.OrderBy(stem => stem, StringComparer.Ordinal)
				.ToArray();
			string[] resources = app.GetManifestResourceNames()
				.Where(name => name != "Chummer.Properties.Resources.resources")
				.OrderBy(name => name, StringComparer.Ordinal)
				.ToArray();

			Assert.Contains("frmMain", stems);
			Assert.Equal(stems.Select(stem => "Chummer." + stem + ".resources"), resources);
			Assert.All(stems, stem => Assert.NotNull(app.GetType("Chummer." + stem)));
		}
	}
}
