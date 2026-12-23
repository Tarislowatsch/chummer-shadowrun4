using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class ControlTextLookupTests
	{
		[Fact]
		public void ControlTextSplicesMatchTheKnownList()
		{
			Dictionary<string, int> actual = ControlTextLookups.All
				.Where(splice => splice.IsControlText)
				.GroupBy(splice => SourceCorpus.TypeAt(splice.File + ":" + splice.Line) + " " + splice.Expression,
					StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

			PinReport.AssertEqual("Control text spliced into XPath literals", ControlTextLookups.KnownControlTextSplices, actual);
		}

		// - lower bound: a lexer that stops seeing splices would empty the list above unnoticed
		[Fact]
		public void TheSpliceScanSeesTheDataLookups()
		{
			Assert.True(ControlTextLookups.All.Count > 600, "Only " + ControlTextLookups.All.Count + " splices found");
		}
	}
}
