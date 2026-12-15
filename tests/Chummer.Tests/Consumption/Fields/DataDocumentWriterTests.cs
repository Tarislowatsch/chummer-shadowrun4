using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class DataDocumentWriterTests
	{
		// - the member key is coarse: constructors and nested classes land on the member above
		// - a difference lists each write with file and line
		[Fact]
		public void EveryDomWriteIsPlaced()
		{
			ILookup<string, DataDocumentWriters.Write> writes = DataDocumentWriters.All
				.ToLookup(write => write.Member ?? write.File, StringComparer.Ordinal);

			string[] differences = DataDocumentWriters.Known.Keys
				.Union(writes.Select(group => group.Key), StringComparer.Ordinal)
				.OrderBy(member => member, StringComparer.Ordinal)
				.Select(member => Difference(member, writes[member].ToArray()))
				.Where(difference => difference != null)
				.ToArray();

			FailureReport.AssertNoneInFull("DOM writes differ from the pinned list", differences);
		}

		// XmlManager.Load may hand out its cache only while nothing writes to it.
		[Fact]
		public void NothingWritesToADataDocument()
		{
			Assert.Empty(DataDocumentWriters.Known
				.Where(pin => pin.Value.Target == DataDocumentWriters.Target.DataDocument)
				.Select(pin => pin.Key));
		}

		// The target is set by hand: this reads the clone off the code.
		[Fact]
		public void EveryClonePinWritesToAClone()
		{
			string[] unproven = DataDocumentWriters.All
				.Where(write => DataDocumentWriters.Known.TryGetValue(write.Member ?? write.File, out var pin)
					&& pin.Target == DataDocumentWriters.Target.Clone)
				.Where(write => !DataDocumentWriters.WritesToAClone(
					SourceCorpus.File(write.File).Source, write))
				.Select(write => write.File + ":" + write.Line + " " + write.Text)
				.ToArray();

			FailureReport.AssertNoneInFull("Clone pins whose receiver is not assigned a Clone()", unproven);
		}

		private static string Difference(string member, DataDocumentWriters.Write[] writes)
		{
			DataDocumentWriters.Known.TryGetValue(member, out DataDocumentWriters.Pin pin);
			string expected = pin == null ? "nothing" : Describe(pin.Target.ToString(), pin.Count, pin.Fingerprint);
			string found = writes.Length == 0 ? "nothing" : Describe(pin == null ? "Unplaced" : pin.Target.ToString(),
				writes.Length, SourceLines.Fingerprint(writes.Select(write => write.Text)));
			if (expected == found)
				return null;

			return member + ": expected " + expected + ", found " + found
				+ string.Concat(writes.Select(write => "\n    " + write.File + ":" + write.Line + " " + write.Text));
		}

		private static string Describe(string target, int count, string fingerprint)
		{
			return target + " " + count + " " + fingerprint;
		}
	}
}
