using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Presentation
{
	// - hand-built source: the real code never shows which names the scan passes over
	public class UiCouplingDetectionTests
	{
		private static readonly ISet<string> UiTypes =
			new HashSet<string>(StringComparer.Ordinal) { "frmPick", "ListItem" };

		private static string Named(string line)
		{
			return string.Join(" ", UiCoupling.TypesNamedIn(SourceLines.Of(new[] { line }).Bare[0], UiTypes));
		}

		[Theory]
		[InlineData("private TreeNode _objNode;", "TreeNode")]
		[InlineData("TreeNode objNode = new TreeNode();", "TreeNode TreeNode")]
		[InlineData("public void Create(XmlNode objXml, TreeNode objNode, ContextMenuStrip cms)", "TreeNode ContextMenuStrip")]
		[InlineData("List<TreeNode> lstNodes = null;", "TreeNode")]
		[InlineData("foreach (Label lbl in objParent.Controls.OfType<Label>())", "Label Label")]
		[InlineData("if (objObject is Form)", "Form")]
		[InlineData("if (x > Keys.A)", "Keys")]
		[InlineData("MessageBox.Show(strText);", "MessageBox")]
		[InlineData("catch (Exception e) when (a || Form.ActiveForm == null)", "Form")]
		[InlineData("catch (Exception e) when Form.ActiveForm == null", "Form")]
		[InlineData("[Browsable] Form _objForm;", "Form")]
		[InlineData("[Category(strName)] private Form _objForm;", "Form")]
		[InlineData("System.Windows.Forms.MessageBox.Show(strText);", "MessageBox")]
		[InlineData("if (frmAsk.DialogResult == DialogResult.Cancel)", "DialogResult")]
		public void FindsAFormsType(string line, string expected)
		{
			Assert.Equal(expected, Named(line));
		}

		[Theory]
		[InlineData("private frmPick _frmPrintView;", "frmPick")]
		[InlineData("frmPick frmAsk = new frmPick();", "frmPick frmPick")]
		[InlineData("Chummer.ListItem objItem = null;", "ListItem")]
		public void FindsATypeOfTheUserInterface(string line, string expected)
		{
			Assert.Equal(expected, Named(line));
		}

		[Theory]
		[InlineData("// the TreeNode of the Form")]
		[InlineData("s = \"Form-Fitting\";")]
		[InlineData("using System.Windows.Forms;")]
		[InlineData("public XmlDocument Clipboard")]
		[InlineData("public List<string> Keys")]
		[InlineData("public string[] Keys")]
		[InlineData("public int[,] Padding")]
		[InlineData("public List<string[]> Keys")]
		[InlineData("public int? Day")]
		[InlineData("public string ToolTip()")]
		[InlineData("s = Message(exception);")]
		[InlineData("foreach (string strKey in objDictionary.Keys)")]
		[InlineData("frmAsk.ShowDialog();")]
		[InlineData("Chummer.Message objMessage = null;")]
		public void SparesANameThatIsNoUiType(string line)
		{
			Assert.Equal("", Named(line));
		}

		[Fact]
		public void EachNameCountsToItsOutermostType()
		{
			Assert.Equal(new[] { "Gear: TreeNode", "Gear: ListItem", "Weapon: Form" }, UiCoupling.PairsIn(SourceLines.Of(new[]
			{
				"public class Gear",
				"{",
				"	private class Cache",
				"	{",
				"		TreeNode _objNode;",
				"	}",
				"	ListItem _objItem;",
				"}",
				"public class Weapon",
				"{",
				"	Form _objForm;",
				"}",
			}), UiTypes));
		}

		[Theory]
		[InlineData("using System.Windows.Forms;", "class A { }", true)]
		[InlineData("using Forms = System.Windows.Forms;", "class A { }", true)]
		[InlineData("using System.Windows.Forms;", "class A { TreeNode x; }", false)]
		[InlineData("using System.Xml;", "class A { }", false)]
		[InlineData("// using System.Windows.Forms;", "class A { }", false)]
		public void FindsAnIdleUsing(string line, string type, bool expected)
		{
			Assert.Equal(expected, UiCoupling.HasIdleUsing(SourceLines.Of(new[] { line, type })));
		}
	}
}
