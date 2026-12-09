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
	// - bound spirits in creation, added by kit or by the Add button
	// - a kit goes through the form's menu path: the test picks in the kit dialog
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

			Assert.All(KitSpirits(), kit => Assert.True(kit.Force > 2));
			Assert.All(spirits, spirit => Assert.Equal(2, spirit.Force));
		}

		// A force below the limit is a choice: a higher MAG leaves it.
		[Fact]
		public void RaisingMagicKeepsALowerForce()
		{
			int[] maximums = null;
			Spirit[] spirits = AddKit(afterwards: (form, character) =>
			{
				SetMagic(form, 6);
				maximums = SpiritControls(form).Select(control => control.ForceMaximum).ToArray();
			});

			Assert.All(maximums, maximum => Assert.Equal(6, maximum));
			Assert.Equal(KitSpirits().Select(kit => kit.Force), spirits.Select(spirit => spirit.Force));
		}

		// No sprite case: the only technomancer fixture throws on open.
		[Fact]
		public void ASpiritsForceCanBeChangedInCreation()
		{
			bool[] enabled = null;
			AddKit(afterwards: (form, character) =>
				enabled = SpiritControls(form).Select(ForceEnabled).ToArray());

			Assert.Equal(KitSpirits().Length, enabled.Length);
			Assert.All(enabled, Assert.True);
		}

		[Fact]
		public void AnAddedSpiritStartsAtMagicAndCanBeChanged()
		{
			int force = 0, maximum = 0;
			bool enabled = false;
			Open((form, character) =>
			{
				SpiritControl control = AddSpirit(form);
				force = control.Force;
				maximum = control.ForceMaximum;
				enabled = ForceEnabled(control);
			});

			Assert.Equal(new[] { 5, 5 }, new[] { force, maximum });
			Assert.True(enabled);
		}

		// A force at the limit is the default: it follows MAG back up.
		[Fact]
		public void AForceAtMagicFollowsMagic()
		{
			List<int> forces = new List<int>();
			Open((form, character) =>
			{
				SpiritControl control = AddSpirit(form);
				SetMagic(form, 2);
				forces.Add(control.Force);
				SetMagic(form, 5);
				forces.Add(control.Force);
			});

			Assert.Equal(new[] { 2, 5 }, forces);
		}

		// - accepted: the capped force cannot tell a lower choice from the default
		// - keeping the choice would need it stored apart from the force
		[Fact]
		public void ACappedKitForceRisesToTheLimitNotBackToTheKit()
		{
			Spirit[] spirits = AddKit(afterwards: (form, character) =>
			{
				SetMagic(form, 2);
				SetMagic(form, 5);
			});

			Assert.All(KitSpirits(), kit => Assert.True(kit.Force > 2 && kit.Force < 5));
			Assert.All(spirits, spirit => Assert.Equal(5, spirit.Force));
		}

		// - Combat Mage, made a mystic adept: MAG 5, split as given
		// - the house rule takes the total MAG
		// - a magician's share of 0 still allows force 1
		[Theory]
		[InlineData(false, 2, 2)]
		[InlineData(false, 0, 1)]
		[InlineData(true, 2, 5)]
		public void AMysticAdeptsLimitIsItsShareOrUnderTheHouseRuleTheTotal(
			bool totalMagic, int magicianShare, int expected)
		{
			int maximum = 0;
			Open((form, character) =>
			{
				character.Options.SpiritForceBasedOnTotalMAG = totalMagic;
				character.AdeptEnabled = true;
				character.MAGMagician = magicianShare;
				maximum = AddSpirit(form).ForceMaximum;
			});

			Assert.Equal(expected, maximum);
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
			FormHost.Result result = Open((form, character) =>
			{
				if (before != null)
					before(form, character);
				int count = character.Spirits.Count;
				((frmCreate)form).AddPACKSKit();
				added = character.Spirits.Skip(count).ToArray();
				if (afterwards != null)
					afterwards(form, character);
			}, dialog => ChooseKit(dialog, preview ?? new List<string>()));

			Assert.Equal(new[] { "answered" }, result.DialogTexts.Select(text =>
				text.Substring(text.LastIndexOf("-> ", StringComparison.Ordinal) + 3)));
			Assert.Equal(KitSpirits().Length, added.Length);
			return added;
		}

		// - rethrows what the form threw
		// - without an answer every dialog fails the test: it would be dismissed unseen
		private static FormHost.Result Open(Action<Form, Character> whileOpen, Func<Form, bool> answer = null)
		{
			FormHost.Result result = FormHost.Shared.Open(Fixture, (form, character) =>
			{
				whileOpen(form, character);
				return null;
			}, answer);
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();
			if (answer == null)
				Assert.Empty(result.DialogTexts);
			return result;
		}

		// The Add button on the Magician tab.
		private static SpiritControl AddSpirit(Form form)
		{
			typeof(frmCreate).GetMethod("cmdAddSpirit_Click", BindingFlags.NonPublic | BindingFlags.Instance)
				.Invoke(form, new object[] { null, EventArgs.Empty });
			return SpiritControls(form).Last();
		}

		private static SpiritControl[] SpiritControls(Form form)
		{
			return FormHost.ControlField<Panel>(form, "panSpirits").Controls.Cast<SpiritControl>().ToArray();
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
