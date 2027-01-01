using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using static Chummer.CritterFormula;

namespace Chummer
{
    public partial class frmMetatype : Form
    {
		private readonly Character _objCharacter;

		private string _strXmlFile = "metatypes.xml";

		private readonly List<ListItem> _lstCategory = new List<ListItem>();

		#region Character Events
		private void objCharacter_MAGEnabledChanged(object sender)
		{
			// Do nothing. This is just an Event trap so an exception doesn't get thrown.
		}

		private void objCharacter_RESEnabledChanged(object sender)
		{
			// Do nothing. This is just an Event trap so an exception doesn't get thrown.
		}

		private void objCharacter_AdeptTabEnabledChanged(object sender)
		{
			// Do nothing. This is just an Event trap so an exception doesn't get thrown.
		}

		private void objCharacter_MagicianTabEnabledChanged(object sender)
		{
			// Do nothing. This is just an Event trap so an exception doesn't get thrown.
		}

		private void objCharacter_TechnomancerTabEnabledChanged(object sender)
		{
			// Do nothing. This is just an Event trap so an exception doesn't get thrown.
		}

		private void objCharacter_InitiationTabEnabledChanged(object sender)
		{
			// Do nothing. This is just an Event trap so an exception doesn't get thrown.
		}

		private void objCharacter_CritterTabEnabledChanged(object sender)
		{
			// Do nothing. This is just an Event trap so an exception doesn't get thrown.
		}
		#endregion

		#region Properties
		/// <summary>
		/// XML file to read Metatype/Critter information from.
		/// </summary>
		public string XmlFile
		{
			set
			{
				_strXmlFile = value;
			}
		}

		/// <summary>
		/// Whether the character has a Metatype that the new one replaces.
		/// </summary>
		public bool ReplacesMetatype { get; set; }

		/// <summary>
		/// What came and went with the chosen Metatype.
		/// </summary>
		public QualityChange Change { get; private set; }
		#endregion

		#region Form Events
		public frmMetatype(Character objCharacter)
        {
			_objCharacter = objCharacter;
            InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);

			// Attach EventHandlers for MAGEnabledChange and RESEnabledChanged since some Metatypes can enable these.
			_objCharacter.MAGEnabledChanged += objCharacter_MAGEnabledChanged;
			_objCharacter.RESEnabledChanged += objCharacter_RESEnabledChanged;
			_objCharacter.AdeptTabEnabledChanged += objCharacter_AdeptTabEnabledChanged;
			_objCharacter.MagicianTabEnabledChanged += objCharacter_MagicianTabEnabledChanged;
			_objCharacter.TechnomancerTabEnabledChanged += objCharacter_TechnomancerTabEnabledChanged;
			_objCharacter.InitiationTabEnabledChanged += objCharacter_InitiationTabEnabledChanged;
			_objCharacter.CritterTabEnabledChanged += objCharacter_CritterTabEnabledChanged;
        }

		private void frmMetatype_FormClosed(object sender, FormClosedEventArgs e)
		{
			// Detach EventHandlers for MAGEnabledChange and RESEnabledChanged since some Metatypes can enable these.
			_objCharacter.MAGEnabledChanged -= objCharacter_MAGEnabledChanged;
			_objCharacter.RESEnabledChanged -= objCharacter_RESEnabledChanged;
			_objCharacter.AdeptTabEnabledChanged -= objCharacter_AdeptTabEnabledChanged;
			_objCharacter.MagicianTabEnabledChanged -= objCharacter_MagicianTabEnabledChanged;
			_objCharacter.TechnomancerTabEnabledChanged -= objCharacter_TechnomancerTabEnabledChanged;
			_objCharacter.InitiationTabEnabledChanged -= objCharacter_InitiationTabEnabledChanged;
			_objCharacter.CritterTabEnabledChanged -= objCharacter_CritterTabEnabledChanged;
		}

        private void frmMetatype_Load(object sender, EventArgs e)
        {
			// Load the Metatype information.
			XmlDocument objXmlDocument = XmlManager.Instance.Load(_strXmlFile);

        	// Populate the Metatype Category list.
			XmlNodeList objXmlCategoryList = objXmlDocument.SelectNodes("/chummer/categories/category");

			// Create a list of any Categories that should not be in the list.
			List<string> lstRemoveCategory = new List<string>();
			foreach (XmlNode objXmlCategory in objXmlCategoryList)
			{
				bool blnRemoveItem = true;

				string strXPath = "/chummer/metatypes/metatype[category = \"" + objXmlCategory.InnerText + "\" and (" + _objCharacter.Options.BookXPath() + ")]";

				XmlNodeList objItems = objXmlDocument.SelectNodes(strXPath);
				if (objItems.Count > 0)
					blnRemoveItem = false;

				if (blnRemoveItem)
					lstRemoveCategory.Add(objXmlCategory.InnerText);
			}

			foreach (XmlNode objXmlCategory in objXmlCategoryList)
			{
				// Make sure the Category isn't in the exclusion list.
				bool blnAddItem = true;
				foreach (string strCategory in lstRemoveCategory)
				{
					if (strCategory == objXmlCategory.InnerText)
						blnAddItem = false;
				}
				// Also make sure it is not already in the Category list.
				foreach (ListItem objItem in _lstCategory)
				{
					if (objItem.Value == objXmlCategory.InnerText)
						blnAddItem = false;
				}

				if (blnAddItem)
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
			}

			SortListItem objSort = new SortListItem();
			_lstCategory.Sort(objSort.Compare);
			cboCategory.ValueMember = "Value";
			cboCategory.DisplayMember = "Name";
			cboCategory.DataSource = _lstCategory;

			// Attempt to select the default Metahuman Category. If it could not be found, select the first item in the list instead.
			try
			{
				cboCategory.SelectedValue = "Metahuman";
			}
			catch
			{
				cboCategory.SelectedIndex = 0;
			}
			if (cboCategory.SelectedIndex == -1)
				cboCategory.SelectedIndex = 0;

			this.Height = cmdOK.Bottom + 40;
			lstMetatypes.Height = cmdOK.Bottom - lstMetatypes.Top;

			// Add Possession and Inhabitation to the list of Critter Tradition variations.
			tipTooltip.SetToolTip(chkPossessionBased, LanguageManager.Instance.GetString("Tip_Metatype_PossessionTradition"));
			tipTooltip.SetToolTip(chkBloodSpirit, LanguageManager.Instance.GetString("Tip_Metatype_BloodSpirit"));

			objXmlDocument = XmlManager.Instance.Load("critterpowers.xml");
			XmlNode objXmlPossession = objXmlDocument.SelectSingleNode("/chummer/powers/power[name = \"Possession\"]");
			XmlNode objXmlInhabitation = objXmlDocument.SelectSingleNode("/chummer/powers/power[name = \"Inhabitation\"]");
			List<ListItem> lstMethods = new List<ListItem>();
			
			ListItem objPossession = new ListItem();
			objPossession.Value = "Possession";
			if (objXmlPossession["translate"] != null)
				objPossession.Name = objXmlPossession["translate"].InnerText;
			else
				objPossession.Name = objXmlPossession["name"].InnerText;

			ListItem objInhabitation = new ListItem();
			objInhabitation.Value = "Inhabitation";
			if (objXmlInhabitation["translate"] != null)
				objInhabitation.Name = objXmlInhabitation["translate"].InnerText;
			else
				objInhabitation.Name = objXmlInhabitation["name"].InnerText;

			lstMethods.Add(objInhabitation);
			lstMethods.Add(objPossession);

			SortListItem objSortPossession = new SortListItem();
			lstMethods.Sort(objSortPossession.Compare);
			cboPossessionMethod.ValueMember = "Value";
			cboPossessionMethod.DisplayMember = "Name";
			cboPossessionMethod.DataSource = lstMethods;
			cboPossessionMethod.SelectedIndex = cboPossessionMethod.FindStringExact(objPossession.Name);
        }
		#endregion

		#region Control Events
		private void lstMetatypes_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Don't attempt to do anything if nothing is selected.
			if (lstMetatypes.Text != "")
			{
				XmlDocument objXmlDocument = XmlManager.Instance.Load(_strXmlFile);

				XmlNode objXmlMetatype = objXmlDocument.SelectSingleNode("/chummer/metatypes/metatype[name = \"" + lstMetatypes.SelectedValue + "\"]");

				lblBP.Text = objXmlMetatype["bp"].InnerText;
				if (objXmlMetatype["forcecreature"] == null)
				{
					lblBOD.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["bodmin"].InnerText, objXmlMetatype["bodmax"].InnerText, objXmlMetatype["bodaug"].InnerText);
					lblAGI.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["agimin"].InnerText, objXmlMetatype["agimax"].InnerText, objXmlMetatype["agiaug"].InnerText);
					lblREA.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["reamin"].InnerText, objXmlMetatype["reamax"].InnerText, objXmlMetatype["reaaug"].InnerText);
					lblSTR.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["strmin"].InnerText, objXmlMetatype["strmax"].InnerText, objXmlMetatype["straug"].InnerText);
					lblCHA.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["chamin"].InnerText, objXmlMetatype["chamax"].InnerText, objXmlMetatype["chaaug"].InnerText);
					lblINT.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["intmin"].InnerText, objXmlMetatype["intmax"].InnerText, objXmlMetatype["intaug"].InnerText);
					lblLOG.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["logmin"].InnerText, objXmlMetatype["logmax"].InnerText, objXmlMetatype["logaug"].InnerText);
					lblWIL.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["wilmin"].InnerText, objXmlMetatype["wilmax"].InnerText, objXmlMetatype["wilaug"].InnerText);
					lblINI.Text = string.Format("{0}/{1} ({2})", objXmlMetatype["inimin"].InnerText, objXmlMetatype["inimax"].InnerText, objXmlMetatype["iniaug"].InnerText);
				}
				else
				{
					lblBOD.Text = objXmlMetatype["bodmin"].InnerText;
					lblAGI.Text = objXmlMetatype["agimin"].InnerText;
					lblREA.Text = objXmlMetatype["reamin"].InnerText;
					lblSTR.Text = objXmlMetatype["strmin"].InnerText;
					lblCHA.Text = objXmlMetatype["chamin"].InnerText;
					lblINT.Text = objXmlMetatype["intmin"].InnerText;
					lblLOG.Text = objXmlMetatype["logmin"].InnerText;
					lblWIL.Text = objXmlMetatype["wilmin"].InnerText;
					lblINI.Text = objXmlMetatype["inimin"].InnerText;
				}

				List<ListItem> lstMetavariants = new List<ListItem>();
				ListItem objNone = new ListItem();
				objNone.Value = "None";
				objNone.Name = LanguageManager.Instance.GetString("String_None");
				lstMetavariants.Add(objNone);

				// Retrieve the list of Metavariants for the selected Metatype.
				XmlNodeList objXmlMetavariantList = objXmlMetatype.SelectNodes("metavariants/metavariant[" + _objCharacter.Options.BookXPath() + "]");
				foreach (XmlNode objXmlMetavariant in objXmlMetavariantList)
				{
					ListItem objMetavariant = new ListItem();
					objMetavariant.Value = objXmlMetavariant["name"].InnerText;
					if (objXmlMetavariant["translate"] != null)
						objMetavariant.Name = objXmlMetavariant["translate"].InnerText;
					else
						objMetavariant.Name = objXmlMetavariant["name"].InnerText;
					lstMetavariants.Add(objMetavariant);
				}

				cboMetavariant.ValueMember = "Value";
				cboMetavariant.DisplayMember = "Name";
				cboMetavariant.DataSource = lstMetavariants;

				// Select the None item.
				cboMetavariant.SelectedIndex = 0;
				lblMetavariantBP.Text = "0";

				// If the Metatype has Force enabled, show the Force NUD.
				if (objXmlMetatype["forcecreature"] != null || objXmlMetatype["essmax"].InnerText.Contains("D6"))
				{
					lblForceLabel.Visible = true;
					nudForce.Visible = true;

					if (objXmlMetatype["essmax"].InnerText.Contains("D6"))
					{
						int intPos = objXmlMetatype["essmax"].InnerText.IndexOf("D6") - 1;
						lblForceLabel.Text = objXmlMetatype["essmax"].InnerText.Substring(intPos, 3);
						nudForce.Maximum = Convert.ToInt32(objXmlMetatype["essmax"].InnerText.Substring(intPos, 1)) * 6;
					}
					else
					{
						lblForceLabel.Text = LanguageManager.Instance.GetString("String_Force");
						nudForce.Maximum = 100;
					}
				}
				else
				{
					lblForceLabel.Visible = false;
					nudForce.Visible = false;
				}
			}
			else
			{
				// Clear the Metavariant list if nothing is currently selected.
				List<ListItem> lstMetavariants = new List<ListItem>();
				ListItem objNone = new ListItem();
				objNone.Value = "None";
				objNone.Name = LanguageManager.Instance.GetString("String_None");
				lstMetavariants.Add(objNone);

				cboMetavariant.ValueMember = "Value";
				cboMetavariant.DisplayMember = "Name";
				cboMetavariant.DataSource = lstMetavariants;
			}
        }

        private void lstMetatypes_DoubleClick(object sender, EventArgs e)
        {
            MetatypeSelected();
        }

        private void cmdOK_Click(object sender, EventArgs e)
        {
            MetatypeSelected();
        }

		private void cboMetavariant_SelectedIndexChanged(object sender, EventArgs e)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load(_strXmlFile);
			XmlDocument objXmlQualityDocument = XmlManager.Instance.Load("qualities.xml");

			if (cboMetavariant.SelectedValue.ToString() != "None")
			{
				XmlNode objXmlMetavariant = objXmlDocument.SelectSingleNode("/chummer/metatypes/metatype[name = \"" + lstMetatypes.SelectedValue + "\"]/metavariants/metavariant[name = \"" + cboMetavariant.SelectedValue + "\"]");
				lblMetavariantBP.Text = objXmlMetavariant["bp"].InnerText;

				string strQualities = "";
				// Build a list of the Metavariant's Positive Qualities.
				foreach (XmlNode objXmlQuality in objXmlMetavariant.SelectNodes("qualities/positive/quality"))
				{
					try
					{
						if (GlobalOptions.Instance.Language != "en-us")
						{
							XmlNode objQuality = objXmlQualityDocument.SelectSingleNode("/chummer/qualities/quality[name = \"" + objXmlQuality.InnerText + "\"]");
							if (objQuality["translate"] != null)
								strQualities += objQuality["translate"].InnerText;
							else
								strQualities += objXmlQuality.InnerText;

							if (objXmlQuality.Attributes["select"].InnerText != "")
								strQualities += " (" + LanguageManager.Instance.TranslateExtra(objXmlQuality.Attributes["select"].InnerText) + ")";
						}
						else
						{
							strQualities += objXmlQuality.InnerText;
							if (objXmlQuality.Attributes["select"].InnerText != "")
								strQualities += " (" + objXmlQuality.Attributes["select"].InnerText + ")";
						}
					}
					catch
					{
					}
					strQualities += "\n";
				}
				// Build a list of the Metavariant's Negative Qualities.
				foreach (XmlNode objXmlQuality in objXmlMetavariant.SelectNodes("qualities/negative/quality"))
				{
					try
					{
						if (GlobalOptions.Instance.Language != "en-us")
						{
							XmlNode objQuality = objXmlQualityDocument.SelectSingleNode("/chummer/qualities/quality[name = \"" + objXmlQuality.InnerText + "\"]");
							if (objQuality["translate"] != null)
								strQualities += objQuality["translate"].InnerText;
							else
								strQualities += objXmlQuality.InnerText;

							if (objXmlQuality.Attributes["select"].InnerText != "")
								strQualities += " (" + LanguageManager.Instance.TranslateExtra(objXmlQuality.Attributes["select"].InnerText) + ")";
						}
						else
						{
							strQualities += objXmlQuality.InnerText;
							if (objXmlQuality.Attributes["select"].InnerText != "")
								strQualities += " (" + objXmlQuality.Attributes["select"].InnerText + ")";
						}
					}
					catch
					{
					}
					strQualities += "\n";
				}
				lblMetavariantQualities.Text = strQualities;
			}
			else
			{
				lblMetavariantBP.Text = "0";
				lblMetavariantQualities.Text = "None";
			}
		}

		private void cmdCancel_Click(object sender, EventArgs e)
		{
			this.DialogResult = DialogResult.Cancel;
			this.Close();
		}

		private void cboCategory_SelectedIndexChanged(object sender, EventArgs e)
		{
			PopulateMetatypes();
		}
		#endregion

		#region Custom Methods
		/// <summary>
		/// A Metatype has been selected, so fill in all of the necessary Character information.
		/// </summary>
        void MetatypeSelected()
        {
            if (lstMetatypes.Text != "")
            {
				MetatypeChoice objChoice = new MetatypeChoice(_strXmlFile, lstMetatypes.SelectedValue.ToString())
				{
					Metavariant = cboMetavariant.SelectedValue.ToString() == "None" ? "" : cboMetavariant.SelectedValue.ToString(),
					Force = nudForce.Visible ? Convert.ToInt32(nudForce.Value) : 0,
					BloodSpirit = chkBloodSpirit.Checked,
					PossessionPower = chkPossessionBased.Checked ? cboPossessionMethod.SelectedValue.ToString() : "",
				};
				MetatypeEditor objEditor = new MetatypeEditor(_objCharacter);
				Change = ReplacesMetatype ? objEditor.Replace(objChoice) : objEditor.Assign(objChoice);
				int intForce = objChoice.Force;
				XmlNode objXmlCritter = objChoice.Entry;

				// Set the Skill Ratings for the Critter.
				foreach (XmlNode objXmlSkill in objXmlCritter.SelectNodes("skills/skill"))
				{
					if (objXmlSkill.InnerText.Contains("Exotic"))
					{
						Skill objExotic = new Skill(_objCharacter);
						objExotic.ExoticSkill = true;
						objExotic.Attribute = "AGI";
						if (objXmlSkill.Attributes["spec"] != null)
							objExotic.Specialization = objXmlSkill.Attributes["spec"].InnerText;
						if (Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0)) > 6)
							objExotic.RatingMaximum = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
						objExotic.Rating = Convert.ToInt32(ExpressionToString(objXmlSkill.Attributes["rating"].InnerText, Convert.ToInt32(nudForce.Value), 0));
						objExotic.Name = objXmlSkill.InnerText;
						_objCharacter.Skills.Add(objExotic);
					}
					else
					{
						foreach (Skill objSkill in _objCharacter.Skills)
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
					foreach (SkillGroup objSkill in _objCharacter.SkillGroups)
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
					Skill objKnowledge = new Skill(_objCharacter);
					objKnowledge.Name = objXmlSkill.InnerText;
					objKnowledge.KnowledgeSkill = true;
					if (objXmlSkill.Attributes["spec"] != null)
						objKnowledge.Specialization = objXmlSkill.Attributes["spec"].InnerText;
					objKnowledge.SkillCategory = objXmlSkill.Attributes["category"].InnerText;
					if (Convert.ToInt32(objXmlSkill.Attributes["rating"].InnerText) > 6)
						objKnowledge.RatingMaximum = Convert.ToInt32(objXmlSkill.Attributes["rating"].InnerText);
					objKnowledge.Rating = Convert.ToInt32(objXmlSkill.Attributes["rating"].InnerText);
					_objCharacter.Skills.Add(objKnowledge);
				}

				// If this is a Critter with a Force (which dictates their Skill Rating/Maximum Skill Rating), set their Skill Rating Maximums.
				if (intForce > 0)
				{
					int intMaxRating = intForce;
					// Determine the highest Skill Rating the Critter has.
					foreach (Skill objSkill in _objCharacter.Skills)
					{
						if (objSkill.RatingMaximum > intMaxRating)
							intMaxRating = objSkill.RatingMaximum;
					}

					// Now that we know the upper limit, set all of the Skill Rating Maximums to match.
					foreach (Skill objSkill in _objCharacter.Skills)
						objSkill.RatingMaximum = intMaxRating;
					foreach (SkillGroup objGroup in _objCharacter.SkillGroups)
						objGroup.RatingMaximum = intMaxRating;

					// Set the MaxSkillRating for the character so it can be used later when they add new Knowledge Skills or Exotic Skills.
					_objCharacter.MaxSkillRating = intMaxRating;
				}

            	// Add any Complex Forms the Critter comes with (typically Sprites)
				TechProgram.AddGranted(_objCharacter, objXmlCritter, Convert.ToInt32(nudForce.Value));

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
					Gear objGear = new Gear(_objCharacter);
					List<Weapon> lstWeapons = new List<Weapon>();
					objGear.Create(objXmlGearItem, _objCharacter, intRating, lstWeapons, strForceValue);
					objGear.MakeFree();
					_objCharacter.Gear.Add(objGear);
				}

				// If this is a Mutant Critter, count up the number of Skill points they start with.
				if (_objCharacter.MetatypeCategory == "Mutant Critters")
				{
					foreach (Skill objSkill in _objCharacter.Skills)
						_objCharacter.MutantCritterBaseSkills += objSkill.Rating;
				}

				this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show(LanguageManager.Instance.GetString("Message_Metatype_SelectMetatype"), LanguageManager.Instance.GetString("MessageTitle_Metatype_SelectMetatype"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        /// <summary>
        /// Populate the list of Metatypes.
        /// </summary>
        void PopulateMetatypes()
        {
            XmlDocument objXmlDocument = XmlManager.Instance.Load(_strXmlFile);
			List<ListItem> lstMetatype = new List<ListItem>();

        	XmlNodeList objXmlMetatypeList = objXmlDocument.SelectNodes("/chummer/metatypes/metatype[(" + _objCharacter.Options.BookXPath() + ") and category = \"" + cboCategory.SelectedValue + "\"]");

            foreach (XmlNode objXmlMetatype in objXmlMetatypeList)
			{
				ListItem objItem = new ListItem();
				objItem.Value = objXmlMetatype["name"].InnerText;
				if (objXmlMetatype["translate"] != null)
					objItem.Name = objXmlMetatype["translate"].InnerText;
				else
					objItem.Name = objXmlMetatype["name"].InnerText;
				lstMetatype.Add(objItem);
            }
			SortListItem objSort = new SortListItem();
			lstMetatype.Sort(objSort.Compare);
			lstMetatypes.DataSource = null;
			lstMetatypes.ValueMember = "Value";
			lstMetatypes.DisplayMember = "Name";
			lstMetatypes.DataSource = lstMetatype;
			lstMetatypes.SelectedIndex = -1;

			if (cboCategory.SelectedValue.ToString().EndsWith("Spirits"))
			{
				chkBloodSpirit.Visible = true;
				chkPossessionBased.Visible = true;
				cboPossessionMethod.Visible = true;
			}
			else
			{
				chkBloodSpirit.Checked = false;
				chkBloodSpirit.Visible = false;
				chkPossessionBased.Visible = false;
				chkPossessionBased.Checked = false;
				cboPossessionMethod.Visible = false;
			}
        }

		private void chkPossessionBased_CheckedChanged(object sender, EventArgs e)
		{
			cboPossessionMethod.Enabled = chkPossessionBased.Checked;
		}
		#endregion
    }
}