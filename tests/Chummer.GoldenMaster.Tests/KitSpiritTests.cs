using System;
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

		// Returns the spirits the kit added.
		private static Spirit[] AddKit(Action<Character> afterwards = null)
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
			}, ChooseKit);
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
		private static bool ChooseKit(Form dialog)
		{
			if (!(dialog is frmSelectPACKSKit))
				return false;
			dialog.BeginInvoke((Action)(() =>
			{
				FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = Category;
				FormHost.ControlField<ListBox>(dialog, "lstKits").SelectedValue = Kit;
				MethodInfo ok = typeof(frmSelectPACKSKit).GetMethod(
					"cmdOK_Click", BindingFlags.NonPublic | BindingFlags.Instance);
				ok.Invoke(dialog, new object[] { null, EventArgs.Empty });
			}));
			return true;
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
