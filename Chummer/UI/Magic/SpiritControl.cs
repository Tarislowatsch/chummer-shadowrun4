using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using System.Xml;
using static Chummer.CritterFormula;

// ServicesOwedChanged Event Handler.
public delegate void ServicesOwedChangedHandler(Object sender);
// ForceChanged Event Handler.
public delegate void ForceChangedHandler(Object sender);
// BoundChanged Event Handler.
public delegate void BoundChangedHandler(Object sender);
// DeleteSpirit Event Handler.
public delegate void DeleteSpiritHandler(Object sender);

namespace Chummer
{
    public partial class SpiritControl : UserControl
    {
		private Spirit _objSpirit;
		private readonly bool _blnCareer = false;

        // Events.
        public event ServicesOwedChangedHandler ServicesOwedChanged;
		public event ForceChangedHandler ForceChanged;
		public event BoundChangedHandler BoundChanged;
        public event DeleteSpiritHandler DeleteSpirit;
		public event FileNameChangedHandler FileNameChanged;

		#region Control Events
		public SpiritControl(bool blnCareer = false)
        {
            InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
			_blnCareer = blnCareer;
			chkBound.Enabled = blnCareer;
        }

		private void nudServices_ValueChanged(object sender, EventArgs e)
        {
            // Raise the ServicesOwedChanged Event when the NumericUpDown's Value changes.
            // The entire SpiritControl is passed as an argument so the handling event can evaluate its contents.
			_objSpirit.ServicesOwed = Convert.ToInt32(nudServices.Value);
            ServicesOwedChanged(this);
        }

        private void cmdDelete_Click(object sender, EventArgs e)
        {
            // Raise the DeleteSpirit Event when the user has confirmed their desire to delete the Spirit.
            // The entire SpiritControl is passed as an argument so the handling event can evaluate its contents.
			DeleteSpirit(this);
        }

		private void nudForce_ValueChanged(object sender, EventArgs e)
		{
			// Raise the ForceChanged Event when the NumericUpDown's Value changes.
			// The entire SpiritControl is passed as an argument so the handling event can evaluate its contents.
			_objSpirit.Force = Convert.ToInt32(nudForce.Value);
			ForceChanged(this);
		}

		private void chkBound_CheckedChanged(object sender, EventArgs e)
		{
			// Raise the BoundChanged Event when the Checkbox's Checked status changes.
			// The entire SpiritControl is passed as an argument so the handling event can evaluate its contents.
			_objSpirit.Bound = chkBound.Checked;
			BoundChanged(this);
		}

		private void SpiritControl_Load(object sender, EventArgs e)
		{
			// In creation only a sprite's rating stays fixed to RES.
			if (_blnCareer || EntityType == SpiritType.Spirit)
				nudForce.Enabled = true;
			this.Width = cmdDelete.Left + cmdDelete.Width;
		}

		// A typed display name stands for its kind: the save keeps the English value.
		private void cboSpiritName_TextChanged(object sender, EventArgs e)
		{
			string strName = cboSpiritName.Text;
			foreach (ListItem objItem in cboSpiritName.Items)
			{
				if (objItem.Name == strName)
				{
					strName = objItem.Value;
					break;
				}
			}
			_objSpirit.Name = strName;
			ForceChanged(this);
		}

		private void cboSpiritName_SelectedIndexChanged(object sender, EventArgs e)
		{
			if (cboSpiritName.SelectedValue != null)
				_objSpirit.Name = cboSpiritName.SelectedValue.ToString();
			ForceChanged(this);
		}

		private void txtCritterName_TextChanged(object sender, EventArgs e)
		{
			_objSpirit.CritterName = txtCritterName.Text;
			ForceChanged(this);
		}

		private void tsContactOpen_Click(object sender, EventArgs e)
		{
			bool blnError = false;
			bool blnUseRelative = false;

			// Make sure the file still exists before attempting to load it.
			if (!File.Exists(_objSpirit.FileName))
			{
				// If the file doesn't exist, use the relative path if one is available.
				if (_objSpirit.RelativeFileName == "")
					blnError = true;
				else
				{
					MessageBox.Show(Path.GetFullPath(_objSpirit.RelativeFileName));
					if (!File.Exists(Path.GetFullPath(_objSpirit.RelativeFileName)))
						blnError = true;
					else
						blnUseRelative = true;
				}

				if (blnError)
				{
					MessageBox.Show(LanguageManager.Instance.GetString("Message_FileNotFound").Replace("{0}", _objSpirit.FileName), LanguageManager.Instance.GetString("MessageTitle_FileNotFound"), MessageBoxButtons.OK, MessageBoxIcon.Error);
					return;
				}
			}

			if (!blnUseRelative)
				GlobalOptions.Instance.MainForm.LoadCharacter(_objSpirit.FileName, false);
			else
			{
				string strFile = Path.GetFullPath(_objSpirit.RelativeFileName);
				GlobalOptions.Instance.MainForm.LoadCharacter(strFile, false);
			}
		}

		private void tsRemoveCharacter_Click(object sender, EventArgs e)
		{
			// Remove the file association from the Contact.
			if (MessageBox.Show(LanguageManager.Instance.GetString("Message_RemoveCharacterAssociation"), LanguageManager.Instance.GetString("MessageTitle_RemoveCharacterAssociation"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
			{
				_objSpirit.FileName = "";
				_objSpirit.RelativeFileName = "";
				if (_objSpirit.EntityType ==  SpiritType.Spirit)
					tipTooltip.SetToolTip(imgLink, LanguageManager.Instance.GetString("Tip_Spirit_LinkSpirit"));
				else
					tipTooltip.SetToolTip(imgLink, LanguageManager.Instance.GetString("Tip_Sprite_LinkSprite"));

				// Set the relative path.
				Uri uriApplication = new Uri(@Application.StartupPath);
				Uri uriFile = new Uri(@_objSpirit.FileName);
				Uri uriRelative = uriApplication.MakeRelativeUri(uriFile);
				_objSpirit.RelativeFileName = "../" + uriRelative.ToString();

				FileNameChanged(this);
			}
		}

		private void tsAttachCharacter_Click(object sender, EventArgs e)
		{
			// Prompt the user to select a save file to associate with this Contact.
			OpenFileDialog openFileDialog = new OpenFileDialog();
			openFileDialog.Filter = "Chummer Files (*.chum)|*.chum|All Files (*.*)|*.*";

			if (openFileDialog.ShowDialog(this) == DialogResult.OK)
			{
				_objSpirit.FileName = openFileDialog.FileName;
				if (_objSpirit.EntityType == SpiritType.Spirit)
					tipTooltip.SetToolTip(imgLink, LanguageManager.Instance.GetString("Tip_Spirit_OpenFile"));
				else
					tipTooltip.SetToolTip(imgLink, LanguageManager.Instance.GetString("Tip_Sprite_OpenFile"));
				FileNameChanged(this);
			}
		}

		private void tsCreateCharacter_Click(object sender, EventArgs e)
		{
			if (_objSpirit.Name == string.Empty)
			{
				MessageBox.Show(LanguageManager.Instance.GetString("Message_SelectCritterType"), LanguageManager.Instance.GetString("MessageTitle_SelectCritterType"), MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}

			CreateCritter(_objSpirit.Name, Convert.ToInt32(nudForce.Value));
		}

		private void imgLink_Click(object sender, EventArgs e)
		{
			// Determine which options should be shown based on the FileName value.
			if (_objSpirit.FileName != "")
			{
				tsAttachCharacter.Visible = false;
				tsCreateCharacter.Visible = false;
				tsContactOpen.Visible = true;
				tsRemoveCharacter.Visible = true;
			}
			else
			{
				tsAttachCharacter.Visible = true;
				tsCreateCharacter.Visible = true;
				tsContactOpen.Visible = false;
				tsRemoveCharacter.Visible = false;
			}
			cmsSpirit.Show(imgLink, imgLink.Left - 646, imgLink.Top);
		}

		private void imgNotes_Click(object sender, EventArgs e)
		{
			frmNotes frmSpritNotes = new frmNotes();
			frmSpritNotes.Notes = _objSpirit.Notes;
			frmSpritNotes.ShowDialog(this);

			if (frmSpritNotes.DialogResult == DialogResult.OK)
				_objSpirit.Notes = frmSpritNotes.Notes;

			string strTooltip = "";
			if (_objSpirit.EntityType == SpiritType.Spirit)
				strTooltip = LanguageManager.Instance.GetString("Tip_Spirit_EditNotes");
			else
				strTooltip = LanguageManager.Instance.GetString("Tip_Sprite_EditNotes");
			if (_objSpirit.Notes != string.Empty)
				strTooltip += "\n\n" + _objSpirit.Notes;
			tipTooltip.SetToolTip(imgNotes, strTooltip);
		}

		private void ContextMenu_Opening(object sender, CancelEventArgs e)
		{
			foreach (ToolStripItem objItem in ((ContextMenuStrip)sender).Items)
			{
				if (objItem.Tag != null)
				{
					objItem.Text = LanguageManager.Instance.GetString(objItem.Tag.ToString());
				}
			}
		}
		#endregion

		#region Properties
		/// <summary>
		/// Spirit object this is linked to.
		/// </summary>
		public Spirit SpiritObject
		{
			get
			{
				return _objSpirit;
			}
			set
			{
				_objSpirit = value;
			}
		}

        /// <summary>
        /// Spirit Metatype name.
        /// </summary>
        public string SpiritName
        {
            get
            {
				return _objSpirit.Name;
            }
            set
            {
				cboSpiritName.Text = value;
				_objSpirit.Name = value;
            }
        }

		/// <summary>
		/// Spirit name.
		/// </summary>
		public string CritterName
		{
			get
			{
				return _objSpirit.CritterName;
			}
			set
			{
				txtCritterName.Text = value;
				_objSpirit.CritterName = value;
			}
		}

        /// <summary>
        /// Indicates if this is a Spirit or Sprite. For labeling purposes only.
        /// </summary>
        public SpiritType EntityType
        {
            get
            {
				return _objSpirit.EntityType;
            }
            set
            {
				_objSpirit.EntityType = value;
				if (value == SpiritType.Spirit)
				{
					lblForce.Text = LanguageManager.Instance.GetString("Label_Spirit_Force");
					chkBound.Text = LanguageManager.Instance.GetString("Checkbox_Spirit_Bound");
					if (_objSpirit.FileName != "")
						tipTooltip.SetToolTip(imgLink, LanguageManager.Instance.GetString("Tip_Spirit_OpenFile"));
					else
						tipTooltip.SetToolTip(imgLink, LanguageManager.Instance.GetString("Tip_Spirit_LinkSpirit"));

					string strTooltip = LanguageManager.Instance.GetString("Tip_Spirit_EditNotes");
					if (_objSpirit.Notes != string.Empty)
						strTooltip += "\n\n" + _objSpirit.Notes;
					tipTooltip.SetToolTip(imgNotes, strTooltip);
				}
				else
				{
					lblForce.Text = LanguageManager.Instance.GetString("Label_Sprite_Rating");
					chkBound.Text = LanguageManager.Instance.GetString("Label_Sprite_Registered");
					if (_objSpirit.FileName != "")
						tipTooltip.SetToolTip(imgLink, "Open the linked Sprite save file.");
					else
						tipTooltip.SetToolTip(imgLink, "Link this Sprite to a Chummer save file.");

					string strTooltip = LanguageManager.Instance.GetString("Tip_Sprite_EditNotes");
					if (_objSpirit.Notes != string.Empty)
						strTooltip += "\n\n" + _objSpirit.Notes;
					tipTooltip.SetToolTip(imgNotes, strTooltip);
				}
            }
        }

        /// <summary>
        /// Services owed.
        /// </summary>
        public int ServicesOwed
        {
            get
            {
				return _objSpirit.ServicesOwed;
            }
            set
            {
				nudServices.Value = value;
				_objSpirit.ServicesOwed = value;
            }
        }

		/// <summary>
		/// Force of the Spirit.
		/// </summary>
		public int Force
		{
			get
			{
				return _objSpirit.Force;
			}
			set
			{
				nudForce.Value = value;
				_objSpirit.Force = value;
			}
		}

		/// <summary>
		/// Maximum Force of the Spirit.
		/// </summary>
		public int ForceMaximum
		{
			get
			{
				return Convert.ToInt32(nudForce.Maximum);
			}
			set
			{
				nudForce.Maximum = value;
			}
		}

		/// <summary>
		/// Sets the limit, then moves the saved Force into the field's range.
		/// Returns whether the saved Force lay above the limit.
		/// </summary>
		public bool LoadForce(int intForce, int intMaximum)
		{
			// - the limit comes in here: a lowered maximum writes the spirit's Force back
			// - a save from other settings may lie above the limit
			// - an old career load dropped the force to 0: raising it repairs silently
			ForceMaximum = intMaximum;
			decimal decClamped = Math.Min(intForce, nudForce.Maximum);
			int intLoaded = Convert.ToInt32(Math.Max(nudForce.Minimum, decClamped));
			Force = intLoaded;
			return intForce > intLoaded;
		}

		/// <summary>
		/// One notice for a whole load, however many spirits or sprites it lowered to the limit.
		/// </summary>
		/// <param name="strFileName">Named in the title: the notice shows before its form.</param>
		public static void ShowForceLowered(SpiritType objType, int intMaximum, string strFileName)
		{
			string strText;
			string strTitle;
			if (objType == SpiritType.Sprite)
			{
				strText = LanguageManager.Instance.GetString("Message_SpriteRatingLowered");
				strTitle = LanguageManager.Instance.GetString("MessageTitle_SpriteRatingLowered");
			}
			else
			{
				strText = LanguageManager.Instance.GetString("Message_SpiritForceLowered");
				strTitle = LanguageManager.Instance.GetString("MessageTitle_SpiritForceLowered");
			}
			MessageBox.Show(strText.Replace("{0}", intMaximum.ToString()),
				strTitle + " - " + Path.GetFileName(strFileName), MessageBoxButtons.OK, MessageBoxIcon.Information);
		}

		/// <summary>
		/// Whether or not the Spirit is Bound.
		/// </summary>
		public bool Bound
		{
			get
			{
				return _objSpirit.Bound;
			}
			set
			{
				chkBound.Checked = value;
				_objSpirit.Bound = value;
			}
		}
		#endregion

		#region Methods
		// Rebuild the list of Spirits/Sprites based on the character's selected Tradition/Stream.
		public void RebuildSpiritList(string strTradition)
		{
			string strCurrentValue = "";
			if (cboSpiritName.SelectedValue != null)
				strCurrentValue = cboSpiritName.SelectedValue.ToString();
			else
				strCurrentValue = _objSpirit.Name;

			// Without an item for the current kind TextChanged would write an empty name.
			List<ListItem> lstKinds = SpiritOffer.Kinds(_objSpirit.CharacterObject, _objSpirit.EntityType, strTradition, strCurrentValue);
			cboSpiritName.DisplayMember = "Name";
			cboSpiritName.ValueMember = "Value";
			cboSpiritName.DataSource = lstKinds;

			// Set the control back to its original value.
			cboSpiritName.SelectedValue = strCurrentValue;
		}

		/// <summary>
		/// Create a Critter, put them into Career Mode, link them, and open the newly-created Critter.
		/// </summary>
		/// <param name="strCritterName">Name of the Critter's Metatype.</param>
		/// <param name="intForce">Critter's Force.</param>
		private void CreateCritter(string strCritterName, int intForce)
		{
			// The Critter should use the same settings file as the character.
			Character objCharacter = new Character();
			objCharacter.SettingsFile = _objSpirit.CharacterObject.SettingsFile;

			// Override the defaults for the setting.
			objCharacter.IgnoreRules = true;
			objCharacter.IsCritter = true;
			objCharacter.BuildMethod = CharacterBuildMethod.BP;
			objCharacter.BuildPoints = 0;

			if (txtCritterName.Text != string.Empty)
				objCharacter.Name = txtCritterName.Text;

			// Make sure that Running Wild is one of the allowed source books since most of the Critter Powers come from this book.
			bool blnRunningWild = false;
			blnRunningWild = (objCharacter.Options.Books.Contains("RW"));

			if (!blnRunningWild)
			{
				MessageBox.Show(LanguageManager.Instance.GetString("Message_Main_RunningWild"), LanguageManager.Instance.GetString("MessageTitle_Main_RunningWild"), MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}

			// The lookup comes first: an unknown kind must not cost the user a file name.
			MetatypeChoice objChoice = new MetatypeChoice("critters.xml", strCritterName) { Force = intForce };
			XmlNode objXmlCritter = objChoice.Entry;

			// If the Critter could not be found, show an error and get out of here.
			if (objXmlCritter == null)
			{
				MessageBox.Show(LanguageManager.Instance.GetString("Message_UnknownCritterType").Replace("{0}", strCritterName), LanguageManager.Instance.GetString("MessageTitle_SelectCritterType"), MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			}

			// Ask the user to select a filename for the new character.
			string strForce = LanguageManager.Instance.GetString("String_Force");
			if (_objSpirit.EntityType == SpiritType.Sprite)
				strForce = LanguageManager.Instance.GetString("String_Rating");
			SaveFileDialog saveFileDialog = new SaveFileDialog();
			saveFileDialog.Filter = "Chummer Files (*.chum)|*.chum|All Files (*.*)|*.*";
			saveFileDialog.FileName = strCritterName + " (" + strForce + " " + _objSpirit.Force.ToString() + ").chum";
			if (saveFileDialog.ShowDialog(this) == DialogResult.OK)
			{
				string strFileName = saveFileDialog.FileName;
				objCharacter.FileName = strFileName;
			}
			else
				return;

			new MetatypeEditor(objCharacter).Assign(objChoice);

			// Set the Skill Ratings for the Critter.
			foreach (XmlNode objXmlSkill in objXmlCritter.SelectNodes("skills/skill"))
			{
				if (objXmlSkill.InnerText.Contains("Exotic"))
				{
					Skill objExotic = new Skill(objCharacter);
					objExotic.ExoticSkill = true;
					objExotic.Attribute = "AGI";
					if (objXmlSkill.Attributes["spec"] != null)
						objExotic.Specialization = objXmlSkill.Attributes["spec"].InnerText;
					if (Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0)) > 6)
						objExotic.RatingMaximum = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
					objExotic.Rating = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
					objExotic.Name = objXmlSkill.InnerText;
					objCharacter.Skills.Add(objExotic);
				}
				else
				{
					foreach (Skill objSkill in objCharacter.Skills)
					{
						if (objSkill.Name == objXmlSkill.InnerText)
						{
							if (objXmlSkill.Attributes["spec"] != null)
								objSkill.Specialization = objXmlSkill.Attributes["spec"].InnerText;
							if (Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0)) > 6)
								objSkill.RatingMaximum = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
							objSkill.Rating = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
							break;
						}
					}
				}
			}

			// Set the Skill Group Ratings for the Critter.
			foreach (XmlNode objXmlSkill in objXmlCritter.SelectNodes("skills/group"))
			{
				foreach (SkillGroup objSkill in objCharacter.SkillGroups)
				{
					if (objSkill.Name == objXmlSkill.InnerText)
					{
						objSkill.RatingMaximum = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
						objSkill.Rating = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
						break;
					}
				}
			}

			// Set the Knowledge Skill Ratings for the Critter.
			foreach (XmlNode objXmlSkill in objXmlCritter.SelectNodes("skills/knowledge"))
			{
				Skill objKnowledge = new Skill(objCharacter);
				objKnowledge.Name = objXmlSkill.InnerText;
				objKnowledge.KnowledgeSkill = true;
				if (objXmlSkill.Attributes["spec"] != null)
					objKnowledge.Specialization = objXmlSkill.Attributes["spec"].InnerText;
				objKnowledge.SkillCategory = objXmlSkill.Attributes["category"].InnerText;
				if (Convert.ToInt32(objXmlSkill.Attributes["rating"].InnerText) > 6)
					objKnowledge.RatingMaximum = Convert.ToInt32(objXmlSkill.Attributes["rating"].InnerText);
				objKnowledge.Rating = Convert.ToInt32(objXmlSkill.Attributes["rating"].InnerText);
				objCharacter.Skills.Add(objKnowledge);
			}

			// If this is a Critter with a Force (which dictates their Skill Rating/Maximum Skill Rating), set their Skill Rating Maximums.
			if (intForce > 0)
			{
				int intMaxRating = intForce;
				// Determine the highest Skill Rating the Critter has.
				foreach (Skill objSkill in objCharacter.Skills)
				{
					if (objSkill.RatingMaximum > intMaxRating)
						intMaxRating = objSkill.RatingMaximum;
				}

				// Now that we know the upper limit, set all of the Skill Rating Maximums to match.
				foreach (Skill objSkill in objCharacter.Skills)
					objSkill.RatingMaximum = intMaxRating;
				foreach (SkillGroup objGroup in objCharacter.SkillGroups)
					objGroup.RatingMaximum = intMaxRating;

				// Set the MaxSkillRating for the character so it can be used later when they add new Knowledge Skills or Exotic Skills.
				objCharacter.MaxSkillRating = intMaxRating;
			}

			// Add any Complex Forms the Critter comes with (typically Sprites)
			TechProgram.AddGranted(objCharacter, objXmlCritter, Convert.ToInt32(nudForce.Value));

			// Add any Gear the Critter comes with (typically Programs for A.I.s)
			XmlDocument objXmlGearDocument = XmlManager.Instance.Load("gear.xml");
			foreach (XmlNode objXmlGear in objXmlCritter.SelectNodes("gears/gear"))
			{
				int intRating = 0;
				if (objXmlGear.Attributes["rating"] != null)
					intRating = Convert.ToInt32(ExpressionToString(objXmlGear.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
				string strForceValue = "";
				if (objXmlGear.Attributes["select"] != null)
					strForceValue = objXmlGear.Attributes["select"].InnerText;
				XmlNode objXmlGearItem = objXmlGearDocument.SelectSingleNode("/chummer/gears/gear[name = \"" + objXmlGear.InnerText + "\"]");
				Gear objGear = new Gear(objCharacter);
				List<Weapon> lstWeapons = new List<Weapon>();
				objGear.Create(objXmlGearItem, objCharacter, intRating, lstWeapons, strForceValue);
				objGear.MakeFree();
				objCharacter.Gear.Add(objGear);
			}

			// If this is a Mutant Critter, count up the number of Skill points they start with.
			if (objCharacter.MetatypeCategory == "Mutant Critters")
			{
				foreach (Skill objSkill in objCharacter.Skills)
					objCharacter.MutantCritterBaseSkills += objSkill.Rating;
			}

			// Add the Unarmed Attack Weapon to the character.
			try
			{
				XmlDocument objXmlDocument = XmlManager.Instance.Load("weapons.xml");
				XmlNode objXmlWeapon = objXmlDocument.SelectSingleNode("/chummer/weapons/weapon[name = \"Unarmed Attack\"]");
				Weapon objWeapon = new Weapon(objCharacter);
				objWeapon.Create(objXmlWeapon);
				objCharacter.Weapons.Add(objWeapon);
			}
			catch
			{
			}

			objCharacter.Alias = strCritterName;
			objCharacter.Created = true;
			objCharacter.Save();

			string strOpenFile = objCharacter.FileName;
			objCharacter = null;

			// Link the newly-created Critter to the Spirit.
			_objSpirit.FileName = strOpenFile;
			if (_objSpirit.EntityType == SpiritType.Spirit)
				tipTooltip.SetToolTip(imgLink, LanguageManager.Instance.GetString("Tip_Spirit_OpenFile"));
			else
				tipTooltip.SetToolTip(imgLink, LanguageManager.Instance.GetString("Tip_Sprite_OpenFile"));
			FileNameChanged(this);

			GlobalOptions.Instance.MainForm.LoadCharacter(strOpenFile, true);
		}
		#endregion
    }
}