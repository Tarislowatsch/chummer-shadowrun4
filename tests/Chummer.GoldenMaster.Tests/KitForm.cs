using System;
using System.Windows.Forms;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	internal static class KitForm
	{
		// - runs the body with one more kit in the data
		// - the data is shared by all tests: the kit goes again
		internal static void With(string kit, Action<XmlNode> body)
		{
			XmlNode packs = XmlManager.Instance.Load("packs.xml").SelectSingleNode("/chummer/packs");
			XmlDocumentFragment fragment = packs.OwnerDocument.CreateDocumentFragment();
			fragment.InnerXml = kit;
			XmlNode added = packs.AppendChild(fragment.FirstChild);
			try
			{
				body(added);
			}
			finally
			{
				packs.RemoveChild(added);
			}
		}

		// The caller confirms the dialog.
		internal static void Select(Form dialog, string category, string kit)
		{
			FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = category;
			FormHost.ControlField<ListBox>(dialog, "lstKits").SelectedValue = kit;
		}
	}
}
