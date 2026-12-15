using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Fields
{
	// - once XmlManager.Load hands out its cache, a write to a data node lasts the whole session
	// - every DOM write in the app is pinned with its target: a new one must be placed
	// - blind to ".Value =" on a receiver not named like XML
	public static class DataDocumentWriters
	{
		public enum Target
		{
			// XmlManager.Load assembling the document it hands out.
			OwnDocument,

			// A node from a save file or the clipboard, migrated while it is read.
			SaveFile,

			// A Clone() of a data node.
			Clone,

			// A node from a document XmlManager.Load returned.
			DataDocument,
		}

		public sealed class Pin
		{
			public Pin(Target target, int count)
			{
				Target = target;
				Count = count;
			}

			public Target Target { get; }

			public int Count { get; }
		}

		public sealed class Write
		{
			public Write(string file, int line, string member, string text)
			{
				File = file;
				Line = line;
				Member = member;
				Text = text;
			}

			public string File { get; }

			public int Line { get; }

			public string Member { get; }

			public string Text { get; }
		}

		// - "+=" too: the cache build appends with it
		private static readonly Regex Assignment = new Regex(
			@"\.(?:InnerText|InnerXml|Prefix|Data)\s*\+?=(?!=)", RegexOptions.Compiled);

		// - RemoveAll() without arguments: List<T>.RemoveAll takes a predicate
		private static readonly Regex Mutation = new Regex(
			@"\.(?:AppendChild|PrependChild|InsertBefore|InsertAfter|RemoveChild|ReplaceChild|SetAttribute|SetAttributeNode"
			+ @"|RemoveAttribute|RemoveAttributeAt|RemoveAttributeNode|SetNamedItem|RemoveNamedItem"
			+ @"|AppendData|InsertData|DeleteData|ReplaceData)\s*\(|\.RemoveAll\s*\(\s*\)"
			+ @"|\.Attributes\s*\.\s*(?:Append|Prepend|Remove|RemoveAt)\s*\(",
			RegexOptions.Compiled);

		// - ".Value =" is mostly ListItem and NumericUpDown: only an XML-looking receiver counts
		// - Bare drops literals: node["name"] reads node[]
		private static readonly Regex ValueAssignment = new Regex(
			@"(?<receiver>[\w.\[\]]+)\.Value\s*\+?=(?!=)", RegexOptions.Compiled);

		// - the code's naming anywhere in the chain: objXml…, objNode…, nod…, or a literal indexer
		private static readonly Regex XmlReceiver = new Regex(
			@"(?:^|\.)(?:_?obj(?:Xml|Node)|nod[A-Z])|\[\]", RegexOptions.Compiled);

		// - public so the detection tests can drive it with hand-built source
		// - a write may run over several lines: matched on the joined text
		public static IEnumerable<Write> WritesIn(string fileName, SourceLines source)
		{
			string joined = string.Join("\n", source.Bare);
			string[] members = SourceMembers.EnclosingMembers(source);
			int[] lineStarts = new int[source.Bare.Length];
			for (int i = 1; i < lineStarts.Length; i++)
				lineStarts[i] = lineStarts[i - 1] + source.Bare[i - 1].Length + 1;

			IEnumerable<Match> matches = Assignment.Matches(joined).Cast<Match>()
				.Concat(Mutation.Matches(joined).Cast<Match>())
				.Concat(ValueAssignment.Matches(joined).Cast<Match>()
					.Where(match => XmlReceiver.IsMatch(match.Groups["receiver"].Value)));

			foreach (Match match in matches.OrderBy(match => match.Index))
			{
				int line = Array.BinarySearch(lineStarts, match.Index);
				if (line < 0)
					line = ~line - 1;

				yield return new Write(fileName, line + 1, members[line], match.Value);
			}
		}

		// "Class.Member" -> what its writes target and how many there are, exact
		public static readonly IReadOnlyDictionary<string, Pin> Known =
			new Dictionary<string, Pin>(StringComparer.Ordinal)
			{
				{ "XmlManager.Load", new Pin(Target.OwnDocument, 16) },

				// - every caller passes a save or clipboard node
				{ "Gear.Load", new Pin(Target.SaveFile, 1) },
				{ "Skill.Load", new Pin(Target.SaveFile, 1) },
				{ "Weapon.Load", new Pin(Target.SaveFile, 3) },

				{ "frmSelectQuality.frmSelectQuality_Load", new Pin(Target.Clone, 1) },

				// - empties the bonus of a quality in qualities.xml
				{ "frmCreate.cmdDeleteQuality_Click", new Pin(Target.DataDocument, 1) },
			};

		public static IReadOnlyList<Write> All => Cached.Value;

		private static readonly Lazy<IReadOnlyList<Write>> Cached =
			new Lazy<IReadOnlyList<Write>>(() => SourceCorpus.Files
				.SelectMany(file => WritesIn(file.Name, file.Source))
				.ToArray());
	}
}
