using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Adds a kit through the form's menu path: the test picks in the kit dialog.
	[Collection(AppHost.Collection)]
	public class KitSpiritTests
	{
		private const string Fixture = @"examples\Combat Mage.chum";
		private const string Category = "Gear Kits";
		private const string Kit = "Light Mage Gear";

		// - the names stay as the kit spells them, listed or not
		// - Combat Mage has no tradition: every kit kind is unlisted
		[Fact]
		public void KitSpiritsGetTheKitsKinds()
		{
			Assert.Equal(KitSpiritNames(), AddKit().Select(spirit => spirit.Name));
		}

		// In creation the force follows MAG, whatever the kit says.
		[Fact]
		public void KitSpiritsTakeTheForceFromMagic()
		{
			int magic = 0;
			Spirit[] spirits = AddKit(character => magic = character.MAG.TotalValue);

			Assert.NotEqual(0, magic);
			Assert.All(spirits, spirit => Assert.Equal(magic, spirit.Force));
		}

		// The kit has no force of its own: creation sets it to MAG.
		[Fact]
		public void KitPreviewShowsNoForce()
		{
			List<string> preview = new List<string>();
			AddKit(preview: preview);

			string force = UiText("Label_Spirit_Force");
			Assert.Equal(KitSpiritNames().Length, preview.Count);
			Assert.All(preview, line => Assert.DoesNotContain(force, line));
		}

		// - returns the spirits the kit added
		// - preview gets the dialog's line for each kit spirit
		private static Spirit[] AddKit(
			Action<Character> afterwards = null, List<string> preview = null)
		{
			Spirit[] added = null;
			FormHost.Result result = FormHost.Shared.Open(Fixture, (form, character) =>
			{
				int before = character.Spirits.Count;
				((frmCreate)form).AddPACKSKit();
				added = character.Spirits.Skip(before).ToArray();
				if (afterwards != null)
					afterwards(character);
				return null;
			}, dialog => ChooseKit(dialog, preview ?? new List<string>()));
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();

			// Any other dialog would be dismissed unseen.
			Assert.Equal(new[] { "answered" }, result.DialogTexts.Select(text =>
				text.Substring(text.LastIndexOf("-> ", StringComparison.Ordinal) + 3)));
			Assert.Equal(KitSpiritNames().Length, added.Length);
			return added;
		}

		// - category, then kit, then OK, as a user would
		// - posted: OK closes the dialog only from its own modal loop
		// - a failure cancels the dialog: left open, it would hang until the host's timeout
		private static bool ChooseKit(Form dialog, List<string> preview)
		{
			if (!(dialog is frmSelectPACKSKit))
				return false;
			dialog.BeginInvoke((Action)(() =>
			{
				try
				{
					FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = Category;
					FormHost.ControlField<ListBox>(dialog, "lstKits").SelectedValue = Kit;
					TreeView contents = FormHost.ControlField<TreeView>(dialog, "treContents");
					preview.AddRange(SpiritLines(contents));
					MethodInfo ok = typeof(frmSelectPACKSKit).GetMethod(
						"cmdOK_Click", BindingFlags.NonPublic | BindingFlags.Instance);
					ok.Invoke(dialog, new object[] { null, EventArgs.Empty });
				}
				catch
				{
					dialog.DialogResult = DialogResult.Cancel;
					throw;
				}
			}));
			return true;
		}

		// The preview line of each kit spirit: its name, then its details in brackets.
		private static IEnumerable<string> SpiritLines(TreeView contents)
		{
			string[] names = KitSpiritNames();
			return contents.Nodes.Cast<TreeNode>()
				.SelectMany(parent => parent.Nodes.Cast<TreeNode>())
				.Select(node => node.Text)
				.Where(text => names.Any(name =>
					text.StartsWith(name + " (", StringComparison.Ordinal)));
		}

		// As LanguageManager returns it under en-us.
		private static string UiText(string key)
		{
			XmlDocument strings = new XmlDocument();
			strings.Load(Path.Combine(AppHost.AppDirectory, "lang", "en-us.xml"));
			string path = "/chummer/strings/string[key = '" + key + "']/text";
			return strings.SelectSingleNode(path).InnerText;
		}

		// Read from the data file: the oracle must not share the form's lookup.
		private static string[] KitSpiritNames()
		{
			XmlDocument packs = new XmlDocument();
			packs.Load(Path.Combine(AppHost.AppDirectory, "data", "packs.xml"));
			string path = "/chummer/packs/pack[name = '" + Kit + "' and category = '" + Category
				+ "']/spirits/spirit/name";
			return packs.SelectNodes(path).Cast<XmlNode>().Select(node => node.InnerText).ToArray();
		}
	}
}
