using System;
using System.IO;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CrashLogTests
	{
		[Fact]
		public void AppendWritesTheExceptionWithItsStack()
		{
			string path = Path.GetTempFileName();
			try
			{
				Exception thrown;
				try
				{
					throw new InvalidOperationException("probe");
				}
				catch (InvalidOperationException e)
				{
					thrown = e;
				}

				CrashLog.Append(path, thrown, true);
				CrashLog.Append(path, thrown, false);

				string[] lines = File.ReadAllLines(path);
				Assert.EndsWith(", terminating", lines[0]);
				Assert.Contains("System.InvalidOperationException: probe", lines[1]);
				Assert.Contains(nameof(AppendWritesTheExceptionWithItsStack), File.ReadAllText(path));
				Assert.Equal(2, lines.Count(line => line.Contains(" thread ")));
				Assert.Single(lines, line => line.EndsWith(", terminating"));
			}
			finally
			{
				File.Delete(path);
			}
		}
	}
}
