using System;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	[Collection(AppHost.Collection)]
	public class CopyTests
	{
		// No weapon of the character has an accessory: only there the search for gear came back with an empty one.
		[Theory]
		[InlineData(DeleteButtonTests.MagicianInCreation)]
		[InlineData(KarmaRaiseTests.Magician)]
		public void AWeaponModIsNotCopiedAsGear(string fixture)
		{
			ClipboardContentType kind = GlobalOptions.Instance.ClipboardContentType;
			XmlDocument content = GlobalOptions.Instance.Clipboard;
			try
			{
				XmlDocument before = new XmlDocument();
				GlobalOptions.Instance.Clipboard = before;
				FormHost.Shared.OpenChecked(fixture, (form, character) =>
				{
					KarmaPurchaseTests.OpenAndPick(form, "treWeapons", character.Weapons.Single().WeaponMods.First().InternalId);

					// The career form never disables it.
					Assert.True(FormHost.ControlField<ToolStripMenuItem>(form, "mnuEditCopy").Enabled);
					FormHost.Click(form, "mnuEditCopy_Click");
				}, null, character =>
				{
					character.Weapons.Clear();
					character.Weapons.Add(CreateBaseline.NewWeapon(
						CreateBaseline.Record("weapons", "Ares Predator IV"), character, new TreeNode()));
				});

				Assert.Equal("", GlobalOptions.Instance.Clipboard.SelectSingleNode("/character/gear/name").InnerText);
			}
			finally
			{
				GlobalOptions.Instance.ClipboardContentType = kind;
				GlobalOptions.Instance.Clipboard = content;
			}
		}
	}
}
