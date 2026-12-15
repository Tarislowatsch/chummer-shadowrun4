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
			Assert.Equal("objNode[\"bonus\"].InnerText = \"\";", write.Text);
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
		[InlineData("objElement.RemoveAllAttributes();")]
		[InlineData("objElement.IsEmpty = true;")]
		[InlineData("objNavigator.OuterXml = \"<a/>\";")]
		[InlineData("objNavigator.SetValue(\"x\");")]
		[InlineData("objNavigator.SetTypedValue(1);")]
		[InlineData("objNavigator.DeleteSelf();")]
		[InlineData("objNavigator.DeleteRange(objLast);")]
		[InlineData("objNavigator.ReplaceSelf(\"<a/>\");")]
		[InlineData("objNavigator.ReplaceRange(objLast);")]
		[InlineData("objNavigator.AppendChildElement(\"\", \"a\", \"\", \"x\");")]
		[InlineData("objNavigator.PrependChildElement(\"\", \"a\", \"\", \"x\");")]
		[InlineData("objNavigator.InsertElementAfter(\"\", \"a\", \"\", \"x\");")]
		[InlineData("objNavigator.InsertElementBefore(\"\", \"a\", \"\", \"x\");")]
		[InlineData("objNavigator.CreateAttributes();")]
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
		[InlineData("_nodBonus.Value = \"x\";")]
		[InlineData("objXml.SelectSingleNode(\"x\").Value = \"x\";")]
		[InlineData("((XmlAttribute)objNode).Value = \"x\";")]
		public void FindsAValueOnAnXmlReceiver(string line)
		{
			Assert.Single(Writes(line));
		}

		[Theory]
		[InlineData("objItem.Value = \"x\";")]
		[InlineData("nudBPAttribute.Value = 10;")]
		[InlineData("_objCharacter.BOD.Value += 1;")]
		[InlineData("objNoneItem.Value = \"x\";")]
		[InlineData("if (objXmlNode != null) nudBOD.Value = 1;")]
		public void IgnoresAValueOnOtherReceivers(string line)
		{
			Assert.Empty(Writes(line));
		}

		[Theory]
		[InlineData("if (objNode[\"category\"].InnerText == \"Hold-Outs\") { }")]
		[InlineData("lstItems.RemoveAll(objItem => objItem.Value == \"\");")]
		[InlineData("// objNode[\"bonus\"].InnerText = \"\";")]
		[InlineData("string s = \"objNode.InnerText = x; objNode.AppendChild(y);\";")]
		[InlineData("objRegistry.SetValue(\"a\", \"b\");")]
		[InlineData("key.SetValue(\"a\", \"b\");")]
		[InlineData("lstItems.Remove(objItem);")]
		[InlineData("lstItems.RemoveAt(0);")]
		public void IgnoresReadsListsRegistryCommentsAndLiterals(string line)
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
			Assert.Equal("objXmlMetatypeQuality[\"bonus\"] .InnerText = \"\";", write.Text);
		}

		[Fact]
		public void FindsAWriteBrokenAfterTheDot()
		{
			Assert.Equal(5, Assert.Single(Writes("objNode.", "\tInnerText = \"\";")).Line);
		}

		[Fact]
		public void FindsAValueBrokenAfterADotInTheChain()
		{
			DataDocumentWriters.Write write = Assert.Single(Writes(
				"objXmlDocument.",
				"\tSelectSingleNode(\"x\").Value = \"x\";"));

			Assert.Equal("objXmlDocument. SelectSingleNode(\"x\").Value = \"x\";", write.Text);
		}

		[Fact]
		public void FindsAValueSplitOverLines()
		{
			DataDocumentWriters.Write write = Assert.Single(Writes(
				"objXmlDocument",
				"	.SelectSingleNode(\"x\")",
				"	.Value = \"x\";"));

			Assert.Equal(7, write.Line);
		}

		private static bool WritesToAClone(params string[] body)
		{
			string[] lines = new[] { "public class X", "{", "public void M(XmlNode objNode)", "{" }
				.Concat(body)
				.Concat(new[] { "}", "}" })
				.ToArray();
			SourceLines source = SourceLines.Of(lines);
			DataDocumentWriters.Write write = DataDocumentWriters.WritesIn("clsX.cs", source).Last();
			return DataDocumentWriters.WritesToAClone(source, write);
		}

		[Theory]
		[InlineData("XmlNode objCopy = objNode.Clone();", "objCopy[\"bonus\"].InnerText = \"\";")]
		[InlineData("objNode = objNode.Clone();", "objNode[\"bonus\"].InnerText = \"\";")]
		[InlineData("objNode = objNode.CloneNode(true);", "objNode.InnerText = \"\";")]
		[InlineData("objNode = objNode.Clone();", "if (objNode != null)",
			"objNode[\"a\"][\"b\"].InnerText = \"\";")]
		public void ReadsACloneOffTheLastAssignment(params string[] body)
		{
			Assert.True(WritesToAClone(body));
		}

		[Theory]
		[InlineData("objNode[\"bonus\"].InnerText = \"\";")]
		[InlineData("objNode = objDoc.SelectSingleNode(\"x\");", "objNode.InnerText = \"\";")]
		[InlineData("objNode = objNode.Clone();", "objNode = objDoc.SelectSingleNode(\"x\");",
			"objNode.InnerText = \"\";")]
		[InlineData("objCopy = objNode.Clone();", "objNode.InnerText = \"\";")]
		[InlineData("objNode = objNode.Clone().FirstChild;", "objNode.InnerText = \"\";")]
		[InlineData("objNode = objNode.Clone();", "objNode.ParentNode.InnerText = \"\";")]
		[InlineData("objNode = objNode.Clone();", "((XmlNode)objNode).InnerText = \"\";")]
		[InlineData("objNode = objNode", "\t.Clone();", "objNode.InnerText = \"\";")]
		public void FindsNoCloneWithoutOne(params string[] body)
		{
			Assert.False(WritesToAClone(body));
		}

		[Fact]
		public void ReadsNoAssignmentFromTheMemberAbove()
		{
			string[] lines =
			{
				"public class X", "{",
				"public void A(XmlNode objNode)", "{", "objNode = objNode.Clone();", "}",
				"public void B(XmlNode objNode)", "{", "objNode.InnerText = \"\";", "}",
				"}",
			};
			SourceLines source = SourceLines.Of(lines);

			Assert.False(DataDocumentWriters.WritesToAClone(
				source, Assert.Single(DataDocumentWriters.WritesIn("clsX.cs", source))));
		}

		[Fact]
		public void AComparisonIsNoAssignment()
		{
			Assert.False(WritesToAClone("objNode = objDoc.SelectSingleNode(\"x\");",
				"bool blnSame = objNode == objOther.Clone();", "objNode.InnerText = \"\";"));
		}

		[Theory]
		[InlineData("objNode = objNode.Clone();", "if (blnX)", "{", "objNode.InnerText = \"\";", "}")]
		[InlineData("if (blnX)", "{", "objNode = objDoc.SelectSingleNode(\"x\");", "}",
			"objNode = objNode.Clone();", "objNode.InnerText = \"\";")]
		[InlineData("if (blnX) Foo();", "objNode = objNode.Clone();", "objNode.InnerText = \"\";")]
		[InlineData("if (blnX) { Foo(); }", "objNode = objNode.Clone();", "objNode.InnerText = \"\";")]
		[InlineData("if (blnX) {", "objNode = objNode.Clone();", "objNode.InnerText = \"\";", "}")]
		[InlineData("motif = 1; objNode = objNode.Clone();", "objNode.InnerText = \"\";")]
		[InlineData("format = 1; objNode = objNode.Clone();", "objNode.InnerText = \"\";")]
		public void ACloneOnEveryPathCounts(params string[] body)
		{
			Assert.True(WritesToAClone(body));
		}

		[Theory]
		[InlineData("if (blnX) objNode = objNode.Clone();", "objNode.InnerText = \"\";")]
		[InlineData("if (blnX)", "\tobjNode = objNode.Clone();", "objNode.InnerText = \"\";")]
		[InlineData("if (blnX)", "\t// why", "\tobjNode = objNode.Clone();",
			"objNode.InnerText = \"\";")]
		[InlineData("if (blnX)", "\tFoo();", "else", "\tobjNode = objNode.Clone();",
			"objNode.InnerText = \"\";")]
		[InlineData("foreach (XmlNode objChild in objList)", "\tobjNode = objNode.Clone();",
			"objNode.InnerText = \"\";")]
		[InlineData("if (blnX)", "{", "objNode = objNode.Clone();", "}", "objNode.InnerText = \"\";")]
		[InlineData("if (blnX) { objNode = objNode.Clone(); }", "objNode.InnerText = \"\";")]
		[InlineData("objNode = blnX ? objNode : objNode.Clone();", "objNode.InnerText = \"\";")]
		[InlineData("Action a = () => { objNode = objNode.Clone(); };", "objNode.InnerText = \"\";")]
		public void ACloneInABranchCountsAsNone(params string[] body)
		{
			Assert.False(WritesToAClone(body));
		}

		[Fact]
		public void TheLastAssignmentOnALineDecides()
		{
			Assert.False(WritesToAClone(
				"objNode = objNode.Clone(); objNode = objDoc.SelectSingleNode(\"x\");",
				"objNode.InnerText = \"\";"));
		}

		[Fact]
		public void ALongerNameIsAnotherVariable()
		{
			Assert.False(WritesToAClone("objNode = objDoc.SelectSingleNode(\"x\");",
				"_objNode = objNode.Clone();", "objNode.InnerText = \"\";"));
		}
	}
}
