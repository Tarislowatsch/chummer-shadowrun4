using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Chummer
{
    public partial class frmSelectSkillGroup : Form
    {
        private string _strReturnValue = "";
		private string _strForceValue = "";
		private string _strExcludeCategory = "";

		#region Control Events
		public frmSelectSkillGroup()
        {
            InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
        }

        private void frmSelectSkillGroup_Load(object sender, EventArgs e)
        {
			OfferList.ShowSorted(cboSkillGroup, _strForceValue == ""
				? SkillOffer.SkillGroups(_strExcludeCategory)
				: new List<ListItem> { new ListItem { Value = _strForceValue, Name = _strForceValue } });

            // Select the first Skill in the list.
            cboSkillGroup.SelectedIndex = 0;

			if (cboSkillGroup.Items.Count == 1)
				cmdOK_Click(sender, e);
        }

		private void cmdOK_Click(object sender, EventArgs e)
        {
            _strReturnValue = cboSkillGroup.SelectedValue.ToString();
            this.DialogResult = DialogResult.OK;
        }

        private void cmdCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
        }
		#endregion

		#region Properties
		// Skill Group that was selected in the dialogue.
        public string SelectedSkillGroup
        {
            get
            {
                return _strReturnValue;
            }
        }

        // Description to show in the window.
        public string Description
        {
            set
            {
                lblDescription.Text = value;
            }
        }

		/// <summary>
		/// Force a specific SkillGroup to be selected.
		/// </summary>
		public string OnlyGroup
		{
			set
			{
				_strForceValue = value;
			}
		}

		/// <summary>
		/// Only Skills not in the selected Category should be in the list.
		/// </summary>
		public string ExcludeCategory
		{
			set
			{
				_strExcludeCategory = value;
			}
		}
		#endregion
    }
}