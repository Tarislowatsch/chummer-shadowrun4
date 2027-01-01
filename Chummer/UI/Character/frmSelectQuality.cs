using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
	public partial class frmSelectQuality : Form
	{
		private string _strSelectedQuality = "";
		private bool _blnAddAgain = false;
		private readonly Character _objCharacter;
		private string _strIgnoreQuality = "";

		private XmlDocument _objXmlDocument = new XmlDocument();

		private List<ListItem> _lstCategory = new List<ListItem>();

		private static string _strSelectCategory = "";

		#region Control Events
		public frmSelectQuality(Character objCharacter)
		{
			InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
			_objCharacter = objCharacter;

			MoveControls();
		}

		private void frmSelectQuality_Load(object sender, EventArgs e)
		{
			_objXmlDocument = XmlManager.Instance.Load("qualities.xml");

			foreach (Label objLabel in this.Controls.OfType<Label>())
			{
				if (objLabel.Text.StartsWith("["))
					objLabel.Text = "";
			}

			// Load the Quality information.
			_objXmlDocument = XmlManager.Instance.Load("qualities.xml");

			// Populate the Quality Category list.
			XmlNodeList objXmlCategoryList = _objXmlDocument.SelectNodes("/chummer/categories/category");
			foreach (XmlNode objXmlCategory in objXmlCategoryList)
			{
				ListItem objItem = new ListItem();
				objItem.Value = objXmlCategory.InnerText;
				if (objXmlCategory.Attributes != null)
				{
					if (objXmlCategory.Attributes["translate"] != null)
						objItem.Name = objXmlCategory.Attributes["translate"].InnerText;
					else
						objItem.Name = objXmlCategory.InnerText;
				}
				else
					objItem.Name = objXmlCategory.InnerXml;
				_lstCategory.Add(objItem);
			}
			cboCategory.ValueMember = "Value";
			cboCategory.DisplayMember = "Name";
			cboCategory.DataSource = _lstCategory;

			// Select the first Category in the list.
			if (_strSelectCategory == "")
				cboCategory.SelectedIndex = 0;
			else
				cboCategory.SelectedValue = _strSelectCategory;

			if (cboCategory.SelectedIndex == -1)
				cboCategory.SelectedIndex = 0;

			// Change the BP Label to Karma if the character is being built with Karma instead (or is in Career Mode).
			if (_objCharacter.BuildMethod == CharacterBuildMethod.Karma || _objCharacter.Created)
				lblBPLabel.Text = LanguageManager.Instance.GetString("Label_Karma");

			// Determine if the character should have access to the Metagenetic Qualities checkbox by checking if they meet the requirements for 360-degree Eyesight.
			// A dummy Quality is used since the character may take 360-degree Eyesight and we don't want it actually appearing in the list of Qualities.
			XmlNode objXmlNode = _objXmlDocument.SelectSingleNode("/chummer/qualities/quality[name = \"360-degree Eyesight\"]");
			XmlNode objXmlDummy = objXmlNode.Clone();
			objXmlDummy["name"].InnerText = "Dummy Quality";
			chkMetagenetic.Visible = Check(objXmlDummy).Passed;

			BuildQualityList();
		}

		private void cboCategory_SelectedIndexChanged(object sender, EventArgs e)
		{
			BuildQualityList();
		}

		private void lstQualities_SelectedIndexChanged(object sender, EventArgs e)
		{
			if (lstQualities.Text == "")
				return;

			XmlNode objXmlQuality = _objXmlDocument.SelectSingleNode("/chummer/qualities/quality[name = \"" + lstQualities.SelectedValue + "\"]");
			if (_objCharacter.BuildMethod == CharacterBuildMethod.Karma || _objCharacter.Created)
			{
				int intBP = Convert.ToInt32(objXmlQuality["bp"].InnerText);
				lblBP.Text = KarmaCost.Quality(_objCharacter.Options, intBP).ToString();
			}
			else
				lblBP.Text = objXmlQuality["bp"].InnerText;
			if (chkFree.Checked)
				lblBP.Text = "0";

			string strBook = _objCharacter.Options.LanguageBookShort(objXmlQuality["source"].InnerText);
			string strPage = objXmlQuality["page"].InnerText;
			if (objXmlQuality["altpage"] != null)
				strPage = objXmlQuality["altpage"].InnerText;
			lblSource.Text = strBook + " " + strPage;

			tipTooltip.SetToolTip(lblSource, _objCharacter.Options.LanguageBookLong(objXmlQuality["source"].InnerText) + " " + LanguageManager.Instance.GetString("String_Page") + " " + strPage);
		}

		private void cmdOK_Click(object sender, EventArgs e)
		{
			_blnAddAgain = false;
			AcceptForm();
		}

		private void cmdOKAdd_Click(object sender, EventArgs e)
		{
			_blnAddAgain = true;
			AcceptForm();
		}

		private void cmdCancel_Click(object sender, EventArgs e)
		{
			this.DialogResult = DialogResult.Cancel;
		}

		private void lstQualities_DoubleClick(object sender, EventArgs e)
		{
			_blnAddAgain = false;
			AcceptForm();
		}

		private void chkLimitList_CheckedChanged(object sender, EventArgs e)
		{
			BuildQualityList();
		}

		private void chkFree_CheckedChanged(object sender, EventArgs e)
		{
			lstQualities_SelectedIndexChanged(sender, e);
		}

		private void chkMetagenetic_CheckedChanged(object sender, EventArgs e)
		{
			BuildQualityList();
		}

		private void txtSearch_TextChanged(object sender, EventArgs e)
		{
			BuildQualityList();
		}

		private void txtSearch_KeyDown(object sender, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Down)
			{
				try
				{
					lstQualities.SelectedIndex++;
				}
				catch
				{
					try
					{
						lstQualities.SelectedIndex = 0;
					}
					catch
					{
					}
				}
			}
			if (e.KeyCode == Keys.Up)
			{
				try
				{
					lstQualities.SelectedIndex--;
					if (lstQualities.SelectedIndex == -1)
						lstQualities.SelectedIndex = lstQualities.Items.Count - 1;
				}
				catch
				{
					try
					{
						lstQualities.SelectedIndex = lstQualities.Items.Count - 1;
					}
					catch
					{
					}
				}
			}
		}

		private void txtSearch_KeyUp(object sender, KeyEventArgs e)
		{
			if (e.KeyCode == Keys.Up)
				txtSearch.Select(txtSearch.Text.Length, 0);
		}
		#endregion

		#region Properties
		/// <summary>
		/// Quality that was selected in the dialogue.
		/// </summary>
		public string SelectedQuality
		{
			get
			{
				return _strSelectedQuality;
			}
		}

		/// <summary>
		/// Forcefully add a Category to the list.
		/// </summary>
		public string ForceCategory
		{
			set
			{
				cboCategory.DataSource = null;
				cboCategory.Items.Add(value);
			}
		}

		/// <summary>
		/// A Quality the character has that should be ignored for checking Fobidden requirements (which would prevent upgrading/downgrading a Quality).
		/// </summary>
		public string IgnoreQuality
		{
			set
			{
				_strIgnoreQuality = value;
			}
		}

		/// <summary>
		/// Whether or not the user wants to add another item after this one.
		/// </summary>
		public bool AddAgain
		{
			get
			{
				return _blnAddAgain;
			}
		}

		/// <summary>
		/// Whether or not the item has no cost.
		/// </summary>
		public bool FreeCost
		{
			get
			{
				return chkFree.Checked;
			}
		}
		#endregion

		#region Methods
		/// <summary>
		/// Build the list of Qualities.
		/// </summary>
		private void BuildQualityList()
		{
			List<ListItem> lstQuality = new List<ListItem>();
			if (txtSearch.Text.Trim() != "")
			{
				// Treat everything as being uppercase so the search is case-insensitive.
				string strSearch = "/chummer/qualities/quality[(" + _objCharacter.Options.BookXPath() + ") and ((contains(translate(name,'abcdefghijklmnopqrstuvwxyzàáâãäåçèéêëìíîïñòóôõöùúûüýß','ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁÂÃÄÅÇÈÉÊËÌÍÎÏÑÒÓÔÕÖÙÚÛÜÝß'), " + XPathLiteral.Of(txtSearch.Text.ToUpper()) + ") and not(translate)) or contains(translate(translate,'abcdefghijklmnopqrstuvwxyzàáâãäåçèéêëìíîïñòóôõöùúûüýß','ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁÂÃÄÅÇÈÉÊËÌÍÎÏÑÒÓÔÕÖÙÚÛÜÝß'), " + XPathLiteral.Of(txtSearch.Text.ToUpper()) + "))";
				if (chkMetagenetic.Checked)
				{
					strSearch += " and (required/oneof[contains(., 'Changeling (Class I SURGE)')] or metagenetic = 'yes')";
				}
				strSearch += "]";

				XmlNodeList objXmlQualityList = _objXmlDocument.SelectNodes(strSearch);
				foreach (XmlNode objXmlQuality in objXmlQualityList)
				{
					if (!chkLimitList.Checked || Check(objXmlQuality).Passed)
					{
						ListItem objItem = new ListItem();
						objItem.Value = objXmlQuality["name"].InnerText;
						if (objXmlQuality["translate"] != null)
							objItem.Name = objXmlQuality["translate"].InnerText;
						else
							objItem.Name = objXmlQuality["name"].InnerText;

						try
						{
							objItem.Name += " [" + _lstCategory.Find(objFind => objFind.Value == objXmlQuality["category"].InnerText).Name + "]";
							lstQuality.Add(objItem);
						}
						catch
						{
						}
					}
				}
			}
			else
			{
				XmlDocument objXmlMetatypeDocument = new XmlDocument();
				if (_objCharacter.IsDigitalBeing)
					objXmlMetatypeDocument = XmlManager.Instance.Load("metatypes.xml");

				string strXPath = "category = \"" + cboCategory.SelectedValue + "\" and (" + _objCharacter.Options.BookXPath() + ")";
				if (chkMetagenetic.Checked)
				{
					strXPath += " and (required/oneof[contains(., 'Changeling (Class I SURGE)')] or metagenetic = 'yes')";
				}

				foreach (XmlNode objXmlQuality in _objXmlDocument.SelectNodes("/chummer/qualities/quality[" + strXPath + "]"))
				{
					if (objXmlQuality["name"].InnerText.StartsWith("Infected"))
					{
					}
					if (_objCharacter.IsDigitalBeing && chkLimitList.Checked)
					{
						XmlNode objXmlMetatype = objXmlMetatypeDocument.SelectSingleNode("/chummer/metatypes/metatype[name = \"" + _objCharacter.Metatype + "\"]");
						if (objXmlMetatype.SelectSingleNode("qualityrestriction/" + cboCategory.SelectedValue.ToString().ToLower() + "/quality[. = \"" + objXmlQuality["name"].InnerText + "\"]") != null)
						{
							if (!chkLimitList.Checked || Check(objXmlQuality).Passed)
							{
								ListItem objItem = new ListItem();
								objItem.Value = objXmlQuality["name"].InnerText;
								if (objXmlQuality["translate"] != null)
									objItem.Name = objXmlQuality["translate"].InnerText;
								else
									objItem.Name = objXmlQuality["name"].InnerText;

								lstQuality.Add(objItem);
							}
						}
					}
					else
					{
						if (!chkLimitList.Checked || Check(objXmlQuality).Passed)
						{
							ListItem objItem = new ListItem();
							objItem.Value = objXmlQuality["name"].InnerText;
							if (objXmlQuality["translate"] != null)
								objItem.Name = objXmlQuality["translate"].InnerText;
							else
								objItem.Name = objXmlQuality["name"].InnerText;

							lstQuality.Add(objItem);
						}
					}
				}
			}
			SortListItem objSort = new SortListItem();
			lstQuality.Sort(objSort.Compare);
			lstQualities.DataSource = null;
			lstQualities.ValueMember = "Value";
			lstQualities.DisplayMember = "Name";
			lstQualities.DataSource = lstQuality;
		}

		/// <summary>
		/// Accept the selected item and close the form.
		/// </summary>
		private void AcceptForm()
		{
			if (lstQualities.Text == "")
				return;

			XmlNode objNode = _objXmlDocument.SelectSingleNode("/chummer/qualities/quality[name = \"" + lstQualities.SelectedValue + "\"]");
			_strSelectedQuality = objNode["name"].InnerText;
			_strSelectCategory = objNode["category"].InnerText;

			RequirementCheck objCheck = Check(objNode);
			if (!objCheck.Passed)
			{
				ShowRefusal(objCheck);
				return;
			}

			this.DialogResult = DialogResult.OK;
		}

		private RequirementCheck Check(XmlNode objXmlQuality)
		{
			return RequirementCheck.OfQuality(_objCharacter, objXmlQuality, _strIgnoreQuality);
		}

		private static void ShowRefusal(RequirementCheck objCheck)
		{
			if (objCheck.AlreadyTaken)
				RequirementMessage.Show(LanguageManager.Instance.GetString("Message_SelectQuality_QualityLimit"), LanguageManager.Instance.GetString("MessageTitle_SelectQuality_QualityLimit"), "");
			else if (objCheck.Forbidden.Count > 0)
				RequirementMessage.Show(LanguageManager.Instance.GetString("Message_SelectQuality_QualityRestriction"), LanguageManager.Instance.GetString("MessageTitle_SelectQuality_QualityRestriction"), RequirementMessage.Lines(objCheck.Forbidden));
			else
				RequirementMessage.Show(LanguageManager.Instance.GetString("Message_SelectQuality_QualityRequirement"), LanguageManager.Instance.GetString("MessageTitle_SelectQuality_QualityRequirement"), RequirementMessage.Groups(objCheck));
		}

		private void MoveControls()
		{
			int intWidth = Math.Max(lblBPLabel.Width, lblSourceLabel.Width);
			lblBP.Left = lblBPLabel.Left + intWidth + 6;
			lblSource.Left = lblSourceLabel.Left + intWidth + 6;

			lblSearchLabel.Left = txtSearch.Left - 6 - lblSearchLabel.Width;
		}
		#endregion
	}
}