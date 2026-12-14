using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the only net over Create() and CreateImprovements: Load reads saved values instead
	// - a dialog Create() opens is cancelled: the baseline names its title per record
	[Collection(AppHost.Collection)]
	public class CreateBaselineTests
	{
		// The mundane critters alone take about two minutes.
		private static readonly FormHost Host = new FormHost(TimeSpan.FromMinutes(5));

		public static IEnumerable<object[]> Lists()
		{
			return CreateBaseline.Lists.Select(list => new object[] { list.Name });
		}

		[Theory]
		[MemberData(nameof(Lists))]
		public void EveryRecordMatchesItsBaseline(string name)
		{
			CreateBaseline.List list = CreateBaseline.Lists.Single(candidate => candidate.Name == name);

			FormHost.Result result = Host.Run(name, run => CreateBaseline.Of(list, run));

			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();
			Baselines.AssertMatches(PathFor(name), result.Output);
		}

		// - a stray file would otherwise stay green and unread
		[Fact]
		public void EveryBaselineFileBelongsToAList()
		{
			IEnumerable<string> files = Directory.EnumerateFiles(Baselines.CreateRoot)
				.Select(Path.GetFileName).OrderBy(file => file, StringComparer.Ordinal);

			IEnumerable<string> lists = CreateBaseline.Lists.Select(list => list.Name + ".xml")
				.OrderBy(file => file, StringComparer.Ordinal);

			Assert.Equal(lists, files);
		}

		private static string PathFor(string name)
		{
			return Path.Combine(Baselines.CreateRoot, name + ".xml");
		}
	}
}
