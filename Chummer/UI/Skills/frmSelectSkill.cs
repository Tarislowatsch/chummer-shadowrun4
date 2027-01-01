using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace Chummer
{
    public partial class frmSelectSkill : Form
    {
        private string _strReturnValue = "";
		private string _strForceSkill = "";
		private SkillFilter _objFilter = new SkillFilter();
		private bool _blnKnowledgeSkill = false;

		private readonly Character _objCharacter;

		#region Control Events
		public frmSelectSkill(Character objCharacter)
        {
            InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
			_objCharacter = objCharacter;
        }

        private void frmSelectSkill_Load(object sender, EventArgs e)
        {
			OfferList.ShowSorted(cboSkill, _blnKnowledgeSkill ? SkillOffer.KnowledgeSkills(_objCharacter) : SkillOffer.ActiveSkills(_objCharacter, _objFilter, _strForceSkill));

            // Select the first Skill in the list.
            cboSkill.SelectedIndex = 0;

			if (cboSkill.Items.Count == 1)
				cmdOK_Click(sender, e);
        }

		private void cmdOK_Click(object sender, EventArgs e)
        {
            _strReturnValue = cboSkill.SelectedValue.ToString();
            this.DialogResult = DialogResult.OK;
        }

        private void cmdCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
        }
		#endregion

		#region Properties
		/// <summary>
		/// Which Active Skills should be in the list.
		/// </summary>
		public SkillFilter Filter
		{
			set
			{
				_objFilter = value;
			}
		}

		/// <summary>
		/// Restrict the list to only a single Skill.
		/// </summary>
		public string OnlySkill
		{
			set
			{
				_strForceSkill = value.Replace(", " + LanguageManager.Instance.GetString("Label_SelectGear_Hacked"), string.Empty);
			}
		}

		/// <summary>
		/// Skill that was selected in the dialogue.
		/// </summary>
        public string SelectedSkill
        {
            get
            {
                return _strReturnValue;
            }
        }

        /// <summary>
		/// Description to show in the window.
        /// </summary>
        public string Description
        {
            set
            {
                lblDescription.Text = value;
            }
        }

		/// <summary>
		/// Whether or not Knowledge Skills should be shown instead.
		/// </summary>
		public bool ShowKnowledgeSkills
		{
			set
			{
				_blnKnowledgeSkill = value;
			}
		}
		#endregion
    }
}