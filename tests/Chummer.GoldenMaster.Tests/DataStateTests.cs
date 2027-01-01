using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class DataStateTests
	{
		private static string Pinned => Path.Combine(Fixtures.RepoRoot, "tests", "fixtures", "data-state.xml");

		// SourceKeyTests builds the hashes in this file without the app's code.
		[Fact]
		public void TheDataStateIsPinned()
		{
			Baselines.AssertMatches(Pinned, InAppDirectory().OuterXml);
		}

		[Fact]
		public void OnlyAChangedKeyChangesTheHash()
		{
			string before = HashOf("<book><name>A</name><code>1</code></book><book><name>B</name></book>");

			Assert.Equal(before, HashOf("<book><name>B</name></book><book><name>A</name><code>2</code></book>"));
			Assert.NotEqual(before, HashOf("<book><name>A</name></book><book><name>C</name></book>"));
			Assert.NotEqual(before, HashOf("<book><name>A</name></book>"));
			Assert.NotEqual(before, HashOf("<book><name>A</name><category>X</category></book><book><name>B</name></book>"));
		}

		[Fact]
		public void MergedFilesAreListedAndLeaveTheHashAlone()
		{
			const string books = "<chummer><books><book><name>A</name></book></books></chummer>";
			const string more = "<chummer><books><book><name>B</name></book></books></chummer>";
			XmlElement alone = StateOf(new Dictionary<string, string> { { "books.xml", books }, { "improvements.xml", more } });
			XmlElement merged = StateOf(new Dictionary<string, string>
			{
				{ "books.xml", books }, { "improvements.xml", more },
				{ "custom_b_books.xml", more }, { "Custom_a_books.xml", more }, { "override_a_books.xml", more },
				// Load merges neither of these.
				{ "custom_a_improvements.xml", more }, { "custom_a_gone.xml", more },
			});

			Assert.Equal(new[] { "books.xml", "improvements.xml" }, Names(alone, "datafile"));
			Assert.Empty(Names(alone, "mergedfile"));
			Assert.Equal(alone.InnerXml, string.Concat(merged.SelectNodes("datafile").Cast<XmlNode>().Select(file => file.OuterXml)));
			Assert.Equal(new[] { "override_a_books.xml", "Custom_a_books.xml", "custom_b_books.xml" }, Names(merged, "mergedfile"));
		}

		private static string[] Names(XmlElement state, string tag)
		{
			return state.SelectNodes(tag + "/@name").Cast<XmlNode>().Select(name => name.Value).ToArray();
		}

		private static string HashOf(string books)
		{
			return StateOf(new Dictionary<string, string> { { "books.xml", "<chummer><books>" + books + "</books></chummer>" } })
				.SelectSingleNode("datafile/@keyhash").Value;
		}

		private static XmlElement StateOf(Dictionary<string, string> files)
		{
			string data = Path.Combine(Scratch.Fresh("DataState"), "data");
			Directory.CreateDirectory(data);
			foreach (KeyValuePair<string, string> file in files)
				File.WriteAllText(Path.Combine(data, file.Key), file.Value);
			try
			{
				AppHost.SetStartupPath(Path.GetDirectoryName(data));
				return InAppDirectory();
			}
			finally
			{
				AppHost.RedirectStartupPath();
			}
		}

		private static XmlElement InAppDirectory()
		{
			return CharacterPrint.ToDocument(new Character[0]).DocumentElement["datastate"];
		}
	}
}
