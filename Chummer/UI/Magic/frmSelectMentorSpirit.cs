using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
	public partial class frmSelectMentorSpirit : Form
	{
		private MentorChoice _objSelectedMentor;

		private static string _strSelectCategory = "";
		private string _strXmlFile = "mentors.xml";

		private XmlDocument _objXmlDocument = new XmlDocument();
		private readonly Character _objCharacter;

		#region Control Events
		public frmSelectMentorSpirit(Character objCharacter)
		{
			InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
			_objCharacter = objCharacter;
		}

		private void frmSelectMentorSpirit_Load(object sender, EventArgs e)
		{
			if (_strXmlFile == "paragons.xml")
				this.Text = LanguageManager.Instance.GetString("Title_SelectMentorSpirit_Paragon");

			foreach (Label objLabel in this.Controls.OfType<Label>())
			{
				if (objLabel.Text.StartsWith("["))
					objLabel.Text = "";
			}

			// Load the Mentor information.
			_objXmlDocument = XmlManager.Instance.Load(_strXmlFile);

			OfferList.Show(cboCategory, OfferList.Categories(_objXmlDocument));

			// Select the first Category in the list.
			if (_strSelectCategory == "")
				cboCategory.SelectedIndex = 0;
			else
				cboCategory.SelectedValue = _strSelectCategory;

			if (cboCategory.SelectedIndex == -1)
				cboCategory.SelectedIndex = 0;
		}

		private void cmdOK_Click(object sender, EventArgs e)
		{
			AcceptForm();
		}

		private void lstMentor_DoubleClick(object sender, EventArgs e)
		{
			AcceptForm();
		}

		private void lstMentor_SelectedIndexChanged(object sender, EventArgs e)
		{
			if (lstMentor.Text == "")
				return;

			// Get the information for the selected Mentor.
			XmlNode objXmlMentor = _objXmlDocument.SelectSingleNode("/chummer/mentors/mentor[name = \"" + lstMentor.SelectedValue + "\"]");

			if (objXmlMentor["altadvantage"] != null)
				lblAdvantage.Text = objXmlMentor["altadvantage"].InnerText;
			else
				lblAdvantage.Text = objXmlMentor["advantage"].InnerText;
			if (objXmlMentor["altdisadvantage"] != null)
				lblDisadvantage.Text = objXmlMentor["altdisadvantage"].InnerText;
			else
				lblDisadvantage.Text = objXmlMentor["disadvantage"].InnerText;

			List<ListItem> lstChoice1 = MentorChoice.FirstSet(objXmlMentor);
			List<ListItem> lstChoice2 = MentorChoice.SecondSet(objXmlMentor);
			lblChoice1.Visible = cboChoice1.Visible = lstChoice1.Count > 0;
			lblChoice2.Visible = cboChoice2.Visible = lstChoice2.Count > 0;
			OfferList.Show(cboChoice1, lstChoice1);
			OfferList.Show(cboChoice2, lstChoice2);
			cboChoice1.Top = lblAdvantage.Top + lblAdvantage.Height + 6;
			lblChoice1.Top = cboChoice1.Top + 3;
			cboChoice2.Top = cboChoice1.Top + cboChoice1.Height + 6;
			lblChoice2.Top = cboChoice2.Top + 3;

			string strBook = _objCharacter.Options.LanguageBookShort(objXmlMentor["source"].InnerText);
			string strPage = objXmlMentor["page"].InnerText;
			if (objXmlMentor["altpage"] != null)
				strPage = objXmlMentor["altpage"].InnerText;
			lblSource.Text = strBook + " " + strPage;

			tipTooltip.SetToolTip(lblSource, _objCharacter.Options.LanguageBookLong(objXmlMentor["source"].InnerText) + " " + LanguageManager.Instance.GetString("String_Page") + " " + strPage);
		}

		private void cboCategory_SelectedIndexChanged(object sender, EventArgs e)
		{
			OfferList.ShowSorted(lstMentor, _objXmlDocument.SelectNodes("/chummer/mentors/mentor[category = \"" + cboCategory.SelectedValue + "\" and (" + _objCharacter.Options.BookXPath() + ")]").Cast<XmlNode>());
		}
		#endregion

		#region Properties
		/// <summary>
		/// XML file to read from. Default mentors.xml.
		/// </summary>
		public string XmlFile
		{
			set
			{
				_strXmlFile = value;
			}
		}

		/// <summary>
		/// Mentor that was selected in the dialogue.
		/// </summary>
		public MentorChoice SelectedMentor
		{
			get
			{
				return _objSelectedMentor;
			}
		}
		#endregion

		#region Methods
		/// <summary>
		/// Accept the selected item and close the form.
		/// </summary>
		private void AcceptForm()
		{
			if (lstMentor.Text != "")
			{
				XmlNode objXmlMentor = _objXmlDocument.SelectSingleNode("/chummer/mentors/mentor[name = \"" + lstMentor.SelectedValue + "\"]");
				_objSelectedMentor = MentorChoice.Of(objXmlMentor, Convert.ToString(cboChoice1.SelectedValue), Convert.ToString(cboChoice2.SelectedValue));
				this.DialogResult = DialogResult.OK;
			}
		}
		#endregion
	}
}