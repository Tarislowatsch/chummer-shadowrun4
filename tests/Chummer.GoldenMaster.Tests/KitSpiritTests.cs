using System;
using System.Collections.Generic;
using System.Globalization;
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
			Assert.Equal(KitSpirits().Select(kit => kit.Name),
				AddKit().Select(spirit => spirit.Name));
		}

		// Combat Mage has MAG 5: the kit's force 3 is below the limit.
		[Fact]
		public void KitSpiritsKeepTheKitsForce()
		{
			int magic = 0;
			Spirit[] spirits = AddKit(afterwards: (form, character) => magic = character.MAG.TotalValue);

			Assert.All(KitSpirits(), kit => Assert.True(kit.Force < magic));
			Assert.Equal(KitSpirits().Select(kit => kit.Force), spirits.Select(spirit => spirit.Force));
		}

		[Fact]
		public void KitForceAboveMagicIsLoweredToMagic()
		{
			Spirit[] spirits = AddKit(before: (form, character) => SetMagic(form, 2));

			Assert.All(KitSpirits(), kit => Assert.True(kit.Force > 2));
			Assert.All(spirits, spirit => Assert.Equal(2, spirit.Force));
		}

		[Fact]
		public void LoweringMagicLowersAHigherForce()
		{
			Spirit[] spirits = AddKit(afterwards: (form, character) => SetMagic(form, 2));

			Assert.All(spirits, spirit => Assert.Equal(2, spirit.Force));
		}

		// A MAG change only caps the force, never raises it.
		[Fact]
		public void RaisingMagicKeepsALowerForce()
		{
			Spirit[] spirits = AddKit(afterwards: (form, character) => SetMagic(form, 6));

			Assert.Equal(KitSpirits().Select(kit => kit.Force), spirits.Select(spirit => spirit.Force));
		}

		// No sprite case: the only technomancer fixture throws on open.
		[Fact]
		public void ASpiritsForceCanBeChangedInCreation()
		{
			bool[] enabled = null;
			AddKit(afterwards: (form, character) => enabled = FormHost.ControlField<Panel>(form, "panSpirits")
				.Controls.Cast<SpiritControl>().Select(ForceEnabled).ToArray());

			Assert.Equal(KitSpirits().Length, enabled.Length);
			Assert.All(enabled, Assert.True);
		}

		// The preview shows the kit's own force, not the one the spirit gets.
		[Fact]
		public void KitPreviewShowsTheKitsForce()
		{
			List<string> preview = new List<string>();
			AddKit(preview: preview);

			KeyValuePair<string, string>[] ui = SpiritControlTests.UiTexts();
			string force = ui.Single(text => text.Key == "Label_Spirit_Force").Value;
			string services = ui.Single(text => text.Key == "Label_Spirit_ServicesOwed").Value;
			Assert.Equal(KitSpirits().Select(kit => kit.Name + " (" + force + " " + kit.Force + ", "
				+ services + " " + kit.Services + ")"), preview);
		}

		// - returns the spirits the kit added
		// - preview gets the dialog's line for each kit spirit
		private static Spirit[] AddKit(Action<Form, Character> before = null,
			Action<Form, Character> afterwards = null, List<string> preview = null)
		{
			Spirit[] added = null;
			FormHost.Result result = FormHost.Shared.Open(Fixture, (form, character) =>
			{
				if (before != null)
					before(form, character);
				int count = character.Spirits.Count;
				((frmCreate)form).AddPACKSKit();
				added = character.Spirits.Skip(count).ToArray();
				if (afterwards != null)
					afterwards(form, character);
				return null;
			}, dialog => ChooseKit(dialog, preview ?? new List<string>()));
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();

			// Any other dialog would be dismissed unseen.
			Assert.Equal(new[] { "answered" }, result.DialogTexts.Select(text =>
				text.Substring(text.LastIndexOf("-> ", StringComparison.Ordinal) + 3)));
			Assert.Equal(KitSpirits().Length, added.Length);
			return added;
		}

		// Through the field, as a user would: its handler updates the form.
		private static void SetMagic(Form form, int magic)
		{
			FormHost.ControlField<NumericUpDown>(form, "nudMAG").Value = magic;
		}

		// The control's Load runs only once the user opens its tab.
		private static bool ForceEnabled(SpiritControl control)
		{
			TabPage page = (TabPage)control.Parent.Parent;
			((TabControl)page.Parent).SelectedTab = page;
			return FormHost.ControlField<NumericUpDown>(control, "nudForce").Enabled;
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
			string[] names = KitSpirits().Select(kit => kit.Name).ToArray();
			return contents.Nodes.Cast<TreeNode>()
				.SelectMany(parent => parent.Nodes.Cast<TreeNode>())
				.Select(node => node.Text)
				.Where(text => names.Any(name =>
					text.StartsWith(name + " (", StringComparison.Ordinal)));
		}

		private sealed class KitSpirit
		{
			public string Name;
			public int Force;
			public int Services;
		}

		// Read from the data file: the oracle must not share the form's lookup.
		private static KitSpirit[] KitSpirits()
		{
			XmlDocument packs = new XmlDocument();
			packs.Load(Path.Combine(AppHost.AppDirectory, "data", "packs.xml"));
			string path = "/chummer/packs/pack[name = '" + Kit + "' and category = '" + Category
				+ "']/spirits/spirit";
			return packs.SelectNodes(path).Cast<XmlNode>().Select(node => new KitSpirit
			{
				Name = node["name"].InnerText,
				Force = int.Parse(node["force"].InnerText, CultureInfo.InvariantCulture),
				Services = int.Parse(node["services"].InnerText, CultureInfo.InvariantCulture),
			}).ToArray();
		}
	}
}
