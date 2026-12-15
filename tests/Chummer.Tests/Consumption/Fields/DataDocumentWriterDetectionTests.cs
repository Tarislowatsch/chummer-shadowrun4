using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	// - hand-built source: the real code shows today's writes, never that a new kind is caught
	public class DataDocumentWriterDetectionTests
	{
		private static DataDocumentWriters.Write[] Writes(params string[] body)
		{
			string[] lines = new[] { "public class X", "{", "public void M()", "{" }
				.Concat(body)
				.Concat(new[] { "}", "}" })
				.ToArray();
			return DataDocumentWriters.WritesIn("clsX.cs", SourceLines.Of(lines)).ToArray();
		}

		[Fact]
		public void FindsAnAssignmentWithItsMemberAndLine()
		{
			DataDocumentWriters.Write write = Assert.Single(Writes("objNode[\"bonus\"].InnerText = \"\";"));

			Assert.Equal("X.M", write.Member);
			Assert.Equal(5, write.Line);
		}

		[Theory]
		[InlineData("objItem.InnerXml += \"<translate/>\";")]
		[InlineData("objNode.Prefix = \"x\";")]
		[InlineData("objText.Data = \"x\";")]
		[InlineData("objDoc.DocumentElement.AppendChild(objImported);")]
		[InlineData("objNode.PrependChild(objChild);")]
		[InlineData("objNode.InsertBefore(objChild, objRef);")]
		[InlineData("objNode.InsertAfter(objChild, objRef);")]
		[InlineData("objNode.RemoveChild(objChild);")]
		[InlineData("objNode.ReplaceChild(objNew, objOld);")]
		[InlineData("objNode.RemoveAll();")]
		[InlineData("objElement.SetAttribute(\"a\", \"b\");")]
		[InlineData("objElement.SetAttributeNode(objAttribute);")]
		[InlineData("objElement.RemoveAttribute(\"a\");")]
		[InlineData("objElement.RemoveAttributeAt(0);")]
		[InlineData("objElement.RemoveAttributeNode(objAttribute);")]
		[InlineData("objNode.Attributes.SetNamedItem(objAttribute);")]
		[InlineData("objNode.Attributes.RemoveNamedItem(\"a\");")]
		[InlineData("objNode.Attributes.Append(objAttribute);")]
		[InlineData("objNode.Attributes.Prepend(objAttribute);")]
		[InlineData("objNode.Attributes.Remove(objAttribute);")]
		[InlineData("objNode.Attributes.RemoveAt(0);")]
		[InlineData("objText.AppendData(\"x\");")]
		[InlineData("objText.InsertData(0, \"x\");")]
		[InlineData("objText.DeleteData(0, 1);")]
		[InlineData("objText.ReplaceData(0, 1, \"x\");")]
		public void FindsEachKindOfWrite(string line)
		{
			Assert.Single(Writes(line));
		}

		[Theory]
		[InlineData("objXmlNode.Value = \"x\";")]
		[InlineData("objNode.Value = \"x\";")]
		[InlineData("nodChild.Value = \"x\";")]
		[InlineData("_objXmlDocument.FirstChild.Value = \"x\";")]
		[InlineData("objNode[\"name\"].Value = \"x\";")]
		[InlineData("objNode.Attributes[\"select\"].Value = \"x\";")]
		[InlineData("objQuality[\"name\"].Value = \"x\";")]
		public void FindsAValueOnAnXmlReceiver(string line)
		{
			Assert.Single(Writes(line));
		}

		[Theory]
		[InlineData("objItem.Value = \"x\";")]
		[InlineData("nudBPAttribute.Value = 10;")]
		[InlineData("_objCharacter.BOD.Value += 1;")]
		[InlineData("objNoneItem.Value = \"x\";")]
		public void IgnoresAValueOnOtherReceivers(string line)
		{
			Assert.Empty(Writes(line));
		}

		[Theory]
		[InlineData("if (objNode[\"category\"].InnerText == \"Hold-Outs\") { }")]
		[InlineData("lstItems.RemoveAll(objItem => objItem.Value == \"\");")]
		[InlineData("// objNode[\"bonus\"].InnerText = \"\";")]
		[InlineData("string s = \"objNode.InnerText = x; objNode.AppendChild(y);\";")]
		public void IgnoresReadsListsCommentsAndLiterals(string line)
		{
			Assert.Empty(Writes(line));
		}

		[Fact]
		public void FindsAWriteSplitOverLines()
		{
			DataDocumentWriters.Write write = Assert.Single(Writes(
				"objXmlMetatypeQuality[\"bonus\"]",
				"\t.InnerText = \"\";"));

			Assert.Equal(6, write.Line);
		}
	}
}
