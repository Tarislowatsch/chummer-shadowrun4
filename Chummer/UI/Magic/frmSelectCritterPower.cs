using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
	public partial class frmSelectCritterPower : Form
	{
		private string _strSelectedPower = "";
		private int _intSelectedRating = 0;
		private static string _strSelectCategory = "";
		private double _dblPowerPoints = 0.0;
		private bool _blnAddAgain = false;

		private XmlDocument _objXmlDocument = new XmlDocument();
		private CritterPowerOffer _objOffer;
		private readonly Character _objCharacter;

		#region Control Events
		public frmSelectCritterPower(Character objCharacter)
		{
			InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
			_objCharacter = objCharacter;
			MoveControls();
		}

		private void frmSelectCritterPower_Load(object sender, EventArgs e)
		{
			foreach (Label objLabel in this.Controls.OfType<Label>())
			{
				if (objLabel.Text.StartsWith("["))
					objLabel.Text = "";
			}

			_objXmlDocument = XmlManager.Instance.Load("critterpowers.xml");

			_objOffer = new CritterPowerOffer(_objCharacter);
			OfferList.ShowSorted(cboCategory, _objOffer.Categories.Select(ListItem.OfCategory).ToList());

			// Select the first Category in the list.
			if (_strSelectCategory == "")
				cboCategory.SelectedIndex = 0;
			else
			{
				try
				{
					cboCategory.SelectedValue = _strSelectCategory;
				}
				catch
				{
				}
			}

			if (cboCategory.SelectedIndex == -1)
				cboCategory.SelectedIndex = 0;
		}

		private void cmdOK_Click(object sender, EventArgs e)
		{
			AcceptForm();
		}

		private void cmdCancel_Click(object sender, EventArgs e)
		{
			this.DialogResult = DialogResult.Cancel;
		}

		private void trePowers_AfterSelect(object sender, TreeViewEventArgs e)
		{
			lblPowerPoints.Visible = false;
			lblPowerPointsLabel.Visible = false;
			try
			{
				if (trePowers.SelectedNode.Tag.ToString() != "")
				{
					XmlNode objXmlPower = _objXmlDocument.SelectSingleNode("/chummer/powers/power[name = \"" + trePowers.SelectedNode.Tag + "\"]");
					lblCritterPowerCategory.Text = objXmlPower["category"].InnerText;

					switch (objXmlPower["type"].InnerText)
					{
						case "M":
							lblCritterPowerType.Text = LanguageManager.Instance.GetString("String_SpellTypeMana");
							break;
						case "P":
							lblCritterPowerType.Text = LanguageManager.Instance.GetString("String_SpellTypePhysical");
							break;
						default:
							lblCritterPowerType.Text = "";
							break;
					}

					switch (objXmlPower["action"].InnerText)
					{
						case "Auto":
							lblCritterPowerAction.Text = LanguageManager.Instance.GetString("String_ActionAutomatic");
							break;
						case "Free":
							lblCritterPowerAction.Text = LanguageManager.Instance.GetString("String_ActionFree");
							break;
						case "Simple":
							lblCritterPowerAction.Text = LanguageManager.Instance.GetString("String_ActionSimple");
							break;
						case "Complex":
							lblCritterPowerAction.Text = LanguageManager.Instance.GetString("String_ActionComplex");
							break;
						case "Special":
							lblCritterPowerAction.Text = LanguageManager.Instance.GetString("String_SpellDurationSpecial");
							break;
					}

					string strRange = objXmlPower["range"].InnerText;
					strRange = strRange.Replace("Self", LanguageManager.Instance.GetString("String_SpellRangeSelf"));
					strRange = strRange.Replace("Special", LanguageManager.Instance.GetString("String_SpellDurationSpecial"));
					strRange = strRange.Replace("LOS", LanguageManager.Instance.GetString("String_SpellRangeLineOfSight"));
					strRange = strRange.Replace("LOI", LanguageManager.Instance.GetString("String_SpellRangeLineOfInfluence"));
					strRange = strRange.Replace("T", LanguageManager.Instance.GetString("String_SpellRangeTouch"));
					strRange = strRange.Replace("(A)", "(" + LanguageManager.Instance.GetString("String_SpellRangeArea") + ")");
					strRange = strRange.Replace("MAG", LanguageManager.Instance.GetString("String_AttributeMAGShort"));
					lblCritterPowerRange.Text = strRange;

					switch (objXmlPower["duration"].InnerText)
					{
						case "Instant":
							lblCritterPowerDuration.Text = LanguageManager.Instance.GetString("String_SpellDurationInstantLong");
							break;
						case "Sustained":
							lblCritterPowerDuration.Text = LanguageManager.Instance.GetString("String_SpellDurationSustained");
							break;
						case "Always":
							lblCritterPowerDuration.Text = LanguageManager.Instance.GetString("String_SpellDurationAlways");
							break;
						case "Special":
							lblCritterPowerDuration.Text = LanguageManager.Instance.GetString("String_SpellDurationSpecial");
							break;
						default:
							lblCritterPowerDuration.Text = objXmlPower["duration"].InnerText;
							break;
					}

					string strBook = _objCharacter.Options.LanguageBookShort(objXmlPower["source"].InnerText);
					string strPage = objXmlPower["page"].InnerText;
					if (objXmlPower["altpage"] != null)
						strPage = objXmlPower["altpage"].InnerText;
					lblCritterPowerSource.Text = strBook + " " + strPage;

					tipTooltip.SetToolTip(lblCritterPowerSource, _objCharacter.Options.LanguageBookLong(objXmlPower["source"].InnerText) + " " + LanguageManager.Instance.GetString("String_Page") + " " + strPage);

					if (objXmlPower["rating"] != null)
						nudCritterPowerRating.Enabled = true;
					else
						nudCritterPowerRating.Enabled = false;

					double? dblPrice = _objOffer.PriceOf(trePowers.SelectedNode.Tag.ToString());
					if (dblPrice != null)
					{
						lblPowerPoints.Text = dblPrice.Value.ToString(GlobalOptions.Instance.CultureInfo);
						lblPowerPoints.Visible = true;
						lblPowerPointsLabel.Visible = true;
					}
				}
			}
			catch
			{
			}
		}

		private void cboCategory_SelectedIndexChanged(object sender, EventArgs e)
		{
			trePowers.Nodes.Clear();
			foreach (ListItem objItem in _objOffer.Powers(cboCategory.SelectedValue.ToString()).Select(ListItem.Of))
				trePowers.Nodes.Add(new TreeNode { Tag = objItem.Value, Text = objItem.Name });
			trePowers.Sort();
		}

		private void trePowers_DoubleClick(object sender, EventArgs e)
		{
			AcceptForm();
		}

		private void cmdOKAdd_Click(object sender, EventArgs e)
		{
			_blnAddAgain = true;
			cmdOK_Click(sender, e);
		}
		#endregion

		#region Methods
		/// <summary>
		/// Accept the selected item and close the form.
		/// </summary>
		private void AcceptForm()
		{
			try
			{
				if (trePowers.SelectedNode == null)
					return;
			}
			catch
			{
				return;
			}

			if (nudCritterPowerRating.Enabled)
				_intSelectedRating = Convert.ToInt32(nudCritterPowerRating.Value);
			_strSelectCategory = cboCategory.SelectedValue.ToString();
			_strSelectedPower = trePowers.SelectedNode.Tag.ToString();

			_dblPowerPoints = _objOffer.PriceOf(_strSelectedPower) ?? 0.0;

			this.DialogResult = DialogResult.OK;
		}

		private void MoveControls()
		{
			int intWidth = Math.Max(lblCritterPowerCategoryLabel.Width, lblCritterPowerTypeLabel.Width);
			intWidth = Math.Max(intWidth, lblCritterPowerActionLabel.Width);
			intWidth = Math.Max(intWidth, lblCritterPowerRangeLabel.Width);
			intWidth = Math.Max(intWidth, lblCritterPowerDurationLabel.Width);
			intWidth = Math.Max(intWidth, lblCritterPowerRatingLabel.Width);
			intWidth = Math.Max(intWidth, lblCritterPowerSourceLabel.Width);
			intWidth = Math.Max(intWidth, lblPowerPointsLabel.Width);

			lblCritterPowerCategory.Left = lblCritterPowerCategoryLabel.Left + intWidth + 6;
			lblCritterPowerType.Left = lblCritterPowerTypeLabel.Left + intWidth + 6;
			lblCritterPowerAction.Left = lblCritterPowerActionLabel.Left + intWidth + 6;
			lblCritterPowerRange.Left = lblCritterPowerRangeLabel.Left + intWidth + 6;
			lblCritterPowerDuration.Left = lblCritterPowerDurationLabel.Left + intWidth + 6;
			nudCritterPowerRating.Left = lblCritterPowerRatingLabel.Left + intWidth + 6;
			lblCritterPowerSource.Left = lblCritterPowerSourceLabel.Left + intWidth + 6;
			lblPowerPoints.Left = lblPowerPointsLabel.Left + intWidth + 6;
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
		/// Criter Power that was selected in the dialogue.
		/// </summary>
		public string SelectedPower
		{
			get
			{
				return _strSelectedPower;
			}
		}

		/// <summary>
		/// Rating for the Critter Power that was selected in the dialogue.
		/// </summary>
		public int SelectedRating
		{
			get
			{
				return _intSelectedRating;
			}
		}

		/// <summary>
		/// Power Point cost for the Critter Power (only applies to Free Spirits).
		/// </summary>
		public double PowerPoints
		{
			get
			{
				return _dblPowerPoints;
			}
		}
		#endregion
	}
}