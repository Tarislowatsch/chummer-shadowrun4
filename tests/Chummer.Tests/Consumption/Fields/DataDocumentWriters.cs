using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;

namespace Chummer.Tests.Consumption.Fields
{
	// - once XmlManager.Load hands out its cache, a write to a data node lasts the whole session
	// - every DOM write in the app is pinned per member: a new one must be placed
	// - blind to ".Value =" or SetValue on a receiver not named like XML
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

		// - the target is classified by hand: only a Clone target is checked against the code
		// - the fingerprint fails when a classified write is swapped for another
		public sealed class Pin
		{
			public Pin(Target target, int count, string fingerprint)
			{
				Target = target;
				Count = count;
				Fingerprint = fingerprint;
			}

			public Target Target { get; }

			public int Count { get; }

			public string Fingerprint { get; }
		}

		public sealed class Write
		{
			public Write(string file, int line, string member, string receiver, string text)
			{
				File = file;
				Line = line;
				Member = member;
				Receiver = receiver;
				Text = text;
			}

			public string File { get; }

			public int Line { get; }

			public string Member { get; }

			// Literals dropped, whitespace removed.
			public string Receiver { get; }

			// - the whole lines from receiver to write, literals kept, whitespace collapsed
			// - any edit on those lines moves the fingerprint
			public string Text { get; }
		}

		// - "+=" too: the cache build appends with it
		// - RemoveAll() without arguments: List<T>.RemoveAll takes a predicate
		// - XPathNavigator edits included: CreateNavigator() runs on data documents
		private static readonly Regex Candidate = new Regex(
			@"\.\s*(?<name>InnerText|InnerXml|OuterXml|Prefix|Data|IsEmpty|Value)\s*\+?=(?!=)"
			+ @"|\.\s*(?<name>AppendChild|PrependChild|InsertBefore|InsertAfter|RemoveChild|ReplaceChild"
			+ @"|SetAttribute|SetAttributeNode|RemoveAttribute|RemoveAttributeAt|RemoveAttributeNode"
			+ @"|SetNamedItem|RemoveNamedItem|AppendData|InsertData|DeleteData|ReplaceData"
			+ @"|AppendChildElement|PrependChildElement|InsertElementAfter|InsertElementBefore|CreateAttributes"
			+ @"|DeleteSelf|DeleteRange|ReplaceSelf|ReplaceRange|SetValue|SetTypedValue"
			+ @"|Append|Prepend|Remove|RemoveAt)\s*\("
			+ @"|\.\s*(?<name>RemoveAll|RemoveAllAttributes)\s*\(\s*\)",
			RegexOptions.Compiled);

		// - Bare drops literals: node["name"] reads node[]
		// - unanchored: GetControl(objXmlNode).Value is a loud false positive
		private static readonly Regex XmlReceiver = new Regex(
			@"obj(?:Xml|Node)|nod[A-Z]|\[\]", RegexOptions.Compiled);

		private static readonly Regex RegistryReceiver = new Regex(
			@"(?:registry|key)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

		private static readonly Regex AttributesReceiver = new Regex(@"(?<!\w)Attributes$", RegexOptions.Compiled);

		// - the names shared with lists, controls and the registry count on an XML-looking receiver only
		private static bool IsDomWrite(string name, string receiver)
		{
			switch (name)
			{
				case "Value":
					return XmlReceiver.IsMatch(receiver);
				case "SetValue":
				case "SetTypedValue":
					return !RegistryReceiver.IsMatch(receiver);
				case "Append":
				case "Prepend":
				case "Remove":
				case "RemoveAt":
					return AttributesReceiver.IsMatch(receiver);
				default:
					return true;
			}
		}

		// - public so the detection tests can drive it with hand-built source
		// - a write may run over several lines: matched on the joined text
		public static IEnumerable<Write> WritesIn(string fileName, SourceLines source)
		{
			string joined = string.Join("\n", source.Bare);
			string[] members = SourceMembers.EnclosingMembers(source);
			int[] lineStarts = new int[source.Bare.Length];
			for (int i = 1; i < lineStarts.Length; i++)
				lineStarts[i] = lineStarts[i - 1] + source.Bare[i - 1].Length + 1;

			foreach (Match match in Candidate.Matches(joined))
			{
				int start = ReceiverStart(joined, match.Index);
				string receiver = Regex.Replace(joined.Substring(start, match.Index - start), @"\s+", "");
				if (!IsDomWrite(match.Groups["name"].Value, receiver))
					continue;

				int first = LineOf(lineStarts, start);
				int last = LineOf(lineStarts, match.Index);
				string text = Regex.Replace(
					string.Join(" ", source.Code.Skip(first).Take(last - first + 1)), @"\s+", " ").Trim();

				yield return new Write(fileName, last + 1, members[last], receiver, text);
			}
		}

		// - true when the last assignment to the receiver's variable in its member calls Clone()
		// - that assignment must run on every path to the write: a branch reads as no clone
		// - single-line assignments only: a wrapped one reads as no clone
		public static bool WritesToAClone(SourceLines source, Write write)
		{
			Match root = ReceiverRoot.Match(write.Receiver);
			if (!root.Success)
				return false;

			Regex assignment = new Regex(@"(?<![\w.])" + root.Groups[1].Value + @"\s*=(?!=)(?<value>[^;]*)");
			string[] members = SourceMembers.EnclosingMembers(source);
			int depth = 0;
			for (int i = write.Line - 1; i >= 0 && members[i] == write.Member; i--)
			{
				string line = source.Bare[i];
				Match match = assignment.Matches(line).Cast<Match>().LastOrDefault();
				if (match != null)
				{
					string before = line.Substring(0, match.Index);
					string value = match.Groups["value"].Value;
					return depth + Nesting(line.Substring(match.Index)) <= 0
						&& !ControlHeader.IsMatch(before)
						&& !IsBracelessHeader(source.Bare, i)
						&& !value.Contains("?")
						&& CloneCall.IsMatch(value);
				}

				depth += Nesting(line);
			}

			return false;
		}

		// Blocks closed minus blocks opened: above zero, the text sits in a block the write is not in.
		private static int Nesting(string text)
		{
			return text.Count(c => c == '}') - text.Count(c => c == '{');
		}

		// The nearest code line above is an if, else or loop without a brace of its own.
		private static bool IsBracelessHeader(string[] lines, int index)
		{
			for (int i = index - 1; i >= 0; i--)
			{
				string line = lines[i].Trim();
				if (line.Length == 0)
					continue;
				return ControlHeader.IsMatch(line) && !line.EndsWith("{") && !line.EndsWith(";")
					&& !line.EndsWith("}");
			}

			return false;
		}

		private static readonly Regex ControlHeader =
			new Regex(@"(?<![\w.])(?:if|else|for|foreach|while)(?!\w)", RegexOptions.Compiled);

		// - a variable or an indexer below it: both stay inside the cloned subtree
		// - a member like .ParentNode may leave it
		private static readonly Regex ReceiverRoot =
			new Regex(@"^(\w+)(?:\[\])*$", RegexOptions.Compiled);

		private static readonly Regex CloneCall =
			new Regex(@"\.Clone(?:Node)?\(\w*\)\s*$", RegexOptions.Compiled);

		// - walks back over names, dots, line breaks around a dot and balanced (…) or […]
		// - a cast like ((XmlAttribute)objNode).Value keeps its parentheses
		private static int ReceiverStart(string text, int end)
		{
			int i = end - 1;
			while (i >= 0 && char.IsWhiteSpace(text[i]))
				i--;

			while (i >= 0)
			{
				char current = text[i];
				if (current == ')' || current == ']')
				{
					int open = OpeningOf(text, i);
					if (open < 0)
						break;
					i = open - 1;
				}
				else if (char.IsLetterOrDigit(current) || current == '_')
				{
					i--;
				}
				else if (current == '.')
				{
					i--;
					while (i >= 0 && char.IsWhiteSpace(text[i]))
						i--;
				}
				else if (char.IsWhiteSpace(current))
				{
					int before = i;
					while (before >= 0 && char.IsWhiteSpace(text[before]))
						before--;
					if (before < 0 || text[before] != '.')
						break;
					i = before;
				}
				else
				{
					break;
				}
			}

			return i + 1;
		}

		private static int OpeningOf(string text, int close)
		{
			int depth = 0;
			for (int i = close; i >= 0; i--)
			{
				if (text[i] == ')' || text[i] == ']')
					depth++;
				else if ((text[i] == '(' || text[i] == '[') && --depth == 0)
					return i;
			}

			return -1;
		}

		private static int LineOf(int[] lineStarts, int index)
		{
			int line = Array.BinarySearch(lineStarts, index);
			return line < 0 ? ~line - 1 : line;
		}

		// "Class.Member" -> hand-classified target, count and fingerprint of its writes, exact
		public static readonly IReadOnlyDictionary<string, Pin> Known =
			new Dictionary<string, Pin>(StringComparer.Ordinal)
			{
				{ "XmlManager.Load", new Pin(Target.OwnDocument, 16, "6DCA163BA2BEBD69") },

				// - every caller passes a save or clipboard node
				{ "Gear.Load", new Pin(Target.SaveFile, 1, "77561952BAEAFA2D") },
				{ "Skill.Load", new Pin(Target.SaveFile, 1, "C832F1F736A45D3E") },
				{ "Weapon.Load", new Pin(Target.SaveFile, 3, "36D8704A18F4F516") },

				{ "frmCreate.cmdDeleteQuality_Click", new Pin(Target.Clone, 1, "C8A32E47C452E21F") },
				{ "frmSelectQuality.frmSelectQuality_Load", new Pin(Target.Clone, 1, "6A35F0ABAEC842D7") },
			};

		public static IReadOnlyList<Write> All => Cached.Value;

		private static readonly Lazy<IReadOnlyList<Write>> Cached =
			new Lazy<IReadOnlyList<Write>>(() => SourceCorpus.Files
				.SelectMany(file => WritesIn(file.Name, file.Source))
				.ToArray());
	}
}
