using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
    public partial class frmSelectProgram : Form
    {
        private string _strSelectedProgram = "";

		private bool _blnAddAgain = false;
		private string _strLimitCategory = "";
		private readonly Character _objCharacter;

		private XmlDocument _objXmlDocument = new XmlDocument();

		private bool _blnBiowireEnabled = false;

		#region Control Events
		public frmSelectProgram(Character objCharacter)
        {
            InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
			_objCharacter = objCharacter;
			MoveControls();
        }

        private void frmSelectProgram_Load(object sender, EventArgs e)
        {
			foreach (Label objLabel in this.Controls.OfType<Label>())
			{
				if (objLabel.Text.StartsWith("["))
					objLabel.Text = "";
			}

        	// Load the Programs information.
			_objXmlDocument = XmlManager.Instance.Load("programs.xml");

			_blnBiowireEnabled = _objCharacter.Metamagics.Any(objMetamagic => objMetamagic.Name == "Biowire");
			ShowForms(TechProgramOffer.ComplexForms(_objCharacter));
        }

        private void trePrograms_AfterSelect(object sender, TreeViewEventArgs e)
        {
            // Only attempt to retrieve Program information if a child node is selected.
            if (trePrograms.SelectedNode.Level > 0)
            {
            	// Display the Program information.
                XmlNode objXmlProgram = _objXmlDocument.SelectSingleNode("/chummer/programs/program[name = \"" + trePrograms.SelectedNode.Tag + "\"]");

				if (objXmlProgram["skill"].InnerText == "None")
					lblCommonSkill.Text = LanguageManager.Instance.GetString("String_None");
				else if (objXmlProgram["skill"].InnerText == "Varies")
					lblCommonSkill.Text = LanguageManager.Instance.GetString("String_Varies");
				else
				{
					XmlDocument objXmlSkillDocument = XmlManager.Instance.Load("skills.xml");
					try
					{
						XmlNode objNode = objXmlSkillDocument.SelectSingleNode("/chummer/skills/skill[name = \"" + objXmlProgram["skill"].InnerText + "\"]");
						if (objNode["translate"] != null)
							lblCommonSkill.Text = objNode["translate"].InnerText;
						else
							lblCommonSkill.Text = objNode["name"].InnerText;
					}
					catch
					{
						if (objXmlProgram["skill"].InnerText == "Response")
							lblCommonSkill.Text = LanguageManager.Instance.GetString("String_Response");
						else if (objXmlProgram["skill"].InnerText == "System")
							lblCommonSkill.Text = LanguageManager.Instance.GetString("String_System");
						else if (objXmlProgram["skill"].InnerText == "Firewall")
							lblCommonSkill.Text = LanguageManager.Instance.GetString("String_Firewall");
						else if (objXmlProgram["skill"].InnerText == "Signal")
							lblCommonSkill.Text = LanguageManager.Instance.GetString("String_Signal");
						else
							lblCommonSkill.Text = objXmlProgram["skill"].InnerText;
					}
				}

				string strBook = _objCharacter.Options.LanguageBookShort(objXmlProgram["source"].InnerText);
				string strPage = objXmlProgram["page"].InnerText;
				if (objXmlProgram["altpage"] != null)
					strPage = objXmlProgram["altpage"].InnerText;
				lblSource.Text = strBook + " " + strPage;

				tipTooltip.SetToolTip(lblSource, _objCharacter.Options.LanguageBookLong(objXmlProgram["source"].InnerText) + " " + LanguageManager.Instance.GetString("String_Page") + " " + strPage);
            }
        }

        private void cmdOK_Click(object sender, EventArgs e)
        {
			try
			{
				if (trePrograms.SelectedNode.Level > 0)
					AcceptForm();
			}
			catch
			{
			}
        }

        private void trePrograms_DoubleClick(object sender, EventArgs e)
        {
			try
			{
				if (trePrograms.SelectedNode.Level > 0)
					AcceptForm();
			}
			catch
			{
			}
        }

        private void cmdCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
        }

		private void cmdOKAdd_Click(object sender, EventArgs e)
		{
			_blnAddAgain = true;
			cmdOK_Click(sender, e);
		}

		private void txtSearch_TextChanged(object sender, EventArgs e)
		{
			// Treat everything as being uppercase so the search is case-insensitive.
			string strSearch = "/chummer/programs/program[(" + _objCharacter.Options.BookXPath() + ") and ((contains(translate(name,'abcdefghijklmnopqrstuvwxyzàáâãäåçèéêëìíîïñòóôõöùúûüýß','ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁÂÃÄÅÇÈÉÊËÌÍÎÏÑÒÓÔÕÖÙÚÛÜÝß'), " + XPathLiteral.Of(txtSearch.Text.ToUpper()) + ") and not(translate)) or contains(translate(translate,'abcdefghijklmnopqrstuvwxyzàáâãäåçèéêëìíîïñòóôõöùúûüýß','ABCDEFGHIJKLMNOPQRSTUVWXYZÀÁÂÃÄÅÇÈÉÊËÌÍÎÏÑÒÓÔÕÖÙÚÛÜÝß'), " + XPathLiteral.Of(txtSearch.Text.ToUpper()) + "))]";

			trePrograms.Nodes.Clear();

			// Populate the Category list.
			XmlNodeList objXmlNodeList = _objXmlDocument.SelectNodes("/chummer/categories/category");
			foreach (XmlNode objXmlCategory in objXmlNodeList)
			{
				if (_strLimitCategory == "" || _strLimitCategory == objXmlCategory.InnerText)
				{
					if (objXmlCategory.InnerText != "Skillsofts" && objXmlCategory.InnerText != "Autosoft" || (objXmlCategory.InnerText == "Skillsofts" && _blnBiowireEnabled) || (objXmlCategory.InnerText == "Autosoft" && _objCharacter.Options.TechnomancerAllowAutosoft))
					{
						TreeNode nodCategory = new TreeNode();
						nodCategory.Tag = objXmlCategory.InnerText;
						if (objXmlCategory.Attributes["translate"] != null)
							nodCategory.Text = objXmlCategory.Attributes["translate"].InnerText;
						else
							nodCategory.Text = objXmlCategory.InnerText;

						trePrograms.Nodes.Add(nodCategory);
					}
				}
			}

			// Populate the Program list.
			objXmlNodeList = _objXmlDocument.SelectNodes(strSearch);
			trePrograms.TreeViewNodeSorter = new SortByName();
			foreach (XmlNode objXmlProgram in objXmlNodeList)
			{
				TreeNode nodProgram = new TreeNode();
				TreeNode nodParent = new TreeNode();
				if (objXmlProgram["translate"] != null)
					nodProgram.Text = objXmlProgram["translate"].InnerText;
				else
					nodProgram.Text = objXmlProgram["name"].InnerText;
				nodProgram.Tag = objXmlProgram["name"].InnerText;
				// Check to see if there is already a Category node for the Program's category.
				foreach (TreeNode nodCategory in trePrograms.Nodes)
				{
					if (nodCategory.Level == 0 && nodCategory.Tag.ToString() == objXmlProgram["category"].InnerText)
					{
						nodParent = nodCategory;
					}
				}

				// Add the Program to the Category node.
				nodParent.Nodes.Add(nodProgram);
				nodParent.Expand();
			}

			List<TreeNode> lstRemove = new List<TreeNode>();
			foreach (TreeNode nodNode in trePrograms.Nodes)
			{
				if (nodNode.Level == 0 && nodNode.Nodes.Count == 0)
					lstRemove.Add(nodNode);
			}

			foreach (TreeNode nodNode in lstRemove)
				trePrograms.Nodes.Remove(nodNode);
		}

		private void txtSearch_KeyDown(object sender, KeyEventArgs e)
		{
			if (trePrograms.SelectedNode == null)
			{
				if (trePrograms.Nodes.Count > 0)
					trePrograms.SelectedNode = trePrograms.Nodes[0];
			}
			if (e.KeyCode == Keys.Down)
			{
				try
				{
					trePrograms.SelectedNode = trePrograms.SelectedNode.NextVisibleNode;
					if (trePrograms.SelectedNode == null)
						trePrograms.SelectedNode = trePrograms.Nodes[0];
				}
				catch
				{
				}
			}
			if (e.KeyCode == Keys.Up)
			{
				try
				{
					trePrograms.SelectedNode = trePrograms.SelectedNode.PrevVisibleNode;
					if (trePrograms.SelectedNode == null)
						trePrograms.SelectedNode = trePrograms.Nodes[trePrograms.Nodes.Count - 1].LastNode;
				}
				catch
				{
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
        /// Program that was selected in the dialogue.
        /// </summary>
        public string SelectedProgram
        {
            get
            {
                return _strSelectedProgram;
            }
        }
		#endregion

		#region Methods
		// Categories without a form stay out of the tree.
		private void ShowForms(IEnumerable<XmlNode> objXmlForms)
		{
			trePrograms.Nodes.Clear();
			trePrograms.TreeViewNodeSorter = new SortByName();
			ILookup<string, XmlNode> objForms = objXmlForms.ToLookup(objXmlProgram => objXmlProgram["category"].InnerText);
			foreach (ListItem objCategory in OfferList.Categories(_objXmlDocument))
			{
				if (!objForms.Contains(objCategory.Value))
					continue;

				TreeNode nodCategory = new TreeNode { Tag = objCategory.Value, Text = objCategory.Name };
				foreach (ListItem objForm in objForms[objCategory.Value].Select(ListItem.Of))
					nodCategory.Nodes.Add(new TreeNode { Tag = objForm.Value, Text = objForm.Name });
				trePrograms.Nodes.Add(nodCategory);
			}
		}

		/// <summary>
		/// Accept the selected item and close the form.
		/// </summary>
		private void AcceptForm()
        {
            _strSelectedProgram = trePrograms.SelectedNode.Tag.ToString();
            this.DialogResult = DialogResult.OK;
        }

		private void MoveControls()
		{
			lblCommonSkill.Left = lblCommonSkillLabel.Left + lblCommonSkillLabel.Width + 6;
			lblSource.Left = lblSourceLabel.Left + lblSourceLabel.Width + 6;

			lblSearchLabel.Left = txtSearch.Left - 6 - lblSearchLabel.Width;
		}
		#endregion
    }
}