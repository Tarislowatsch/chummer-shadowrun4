using System;
using System.Windows.Forms;
using System.Xml;

namespace Chummer.GoldenMaster.Tests
{
	internal static class KitForm
	{
		// - runs the body with one more entry in the data, a kit unless told otherwise
		// - the data is shared by all tests: the entry goes again
		internal static void With(string entry, Action<XmlNode> body, string file = "packs.xml", string list = "/chummer/packs")
		{
			XmlNode entries = XmlManager.Instance.Load(file).SelectSingleNode(list);
			XmlDocumentFragment fragment = entries.OwnerDocument.CreateDocumentFragment();
			fragment.InnerXml = entry;
			XmlNode added = entries.AppendChild(fragment.FirstChild);
			try
			{
				body(added);
			}
			finally
			{
				entries.RemoveChild(added);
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
