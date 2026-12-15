using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class DataDocumentWriterTests
	{
		[Fact]
		public void EveryDomWriteIsPlaced()
		{
			Dictionary<string, string> expected = DataDocumentWriters.Known
				.ToDictionary(pin => pin.Key, pin => pin.Value.Target + " " + pin.Value.Count, StringComparer.Ordinal);

			Dictionary<string, string> actual = DataDocumentWriters.All
				.GroupBy(write => write.Member ?? write.File, StringComparer.Ordinal)
				.ToDictionary(group => group.Key,
					group => (DataDocumentWriters.Known.TryGetValue(group.Key, out DataDocumentWriters.Pin pin)
						? pin.Target.ToString() : "Unplaced") + " " + group.Count(),
					StringComparer.Ordinal);

			PinReport.AssertEqual("DOM writes per member", expected, actual);
		}
	}
}
