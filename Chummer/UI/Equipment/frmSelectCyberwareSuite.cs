using System;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
	public partial class frmSelectCyberwareSuite : Form
	{
		private string _strSelectedSuite = "";
		private double _dblCharacterESSModifier = 1.0;
		private Improvement.ImprovementSource _objSource = Improvement.ImprovementSource.Cyberware;
		private string _strType = "cyberware";
		private Character _objCharacter;
		private readonly EquipmentAdder _objAdder;
		private int _intCost = 0;

		private XmlDocument _objXmlDocument = new XmlDocument();

		#region Control events
		public frmSelectCyberwareSuite(Improvement.ImprovementSource objSource, Character objCharacter, EquipmentAdder objAdder)
		{
			InitializeComponent();
			_objSource = objSource;
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);

			if (_objSource == Improvement.ImprovementSource.Cyberware)
				_strType = "cyberware";
			else
			{
				_strType = "bioware";
				this.Text = LanguageManager.Instance.GetString("Title_SelectBiowareSuite");
				lblCyberwareLabel.Text = LanguageManager.Instance.GetString("Label_SelectBiowareSuite_PartsInSuite");
			}

			_objCharacter = objCharacter;
			_objAdder = objAdder;
		}

		private void cmdOK_Click(object sender, EventArgs e)
		{
			if (lstCyberware.Text != "")
				AcceptForm();
		}

		private void cmdCancel_Click(object sender, EventArgs e)
		{
			this.DialogResult = DialogResult.Cancel;
		}

		private void lstCyberware_DoubleClick(object sender, EventArgs e)
		{
			if (lstCyberware.Text != "")
				AcceptForm();
		}

		private void frmSelectCyberwareSuite_Load(object sender, EventArgs e)
		{
			foreach (Label objLabel in this.Controls.OfType<Label>())
			{
				if (objLabel.Text.StartsWith("["))
					objLabel.Text = "";
			}

			_objXmlDocument = XmlManager.Instance.Load(_strType + ".xml");

			XmlNodeList objXmlSuiteList = _objXmlDocument.SelectNodes("/chummer/suites/suite");

			foreach (XmlNode objXmlSuite in objXmlSuiteList)
			{
				lstCyberware.Items.Add(objXmlSuite["name"].InnerText);
			}
		}

		private void lstCyberware_SelectedIndexChanged(object sender, EventArgs e)
		{
			if (lstCyberware.Text == "")
				return;

			XmlNode objXmlSuite = _objXmlDocument.SelectSingleNode("/chummer/suites/suite[name = " + XPathLiteral.Of(lstCyberware.Text) + "]");
			lblGrade.Text = objXmlSuite["grade"].InnerText;

			decimal decTotalESS = 0.0m;
			int intTotalCost = 0;

			lblCyberware.Text = "";

			foreach (Cyberware objCyberware in _objAdder.PreviewSuite(lstCyberware.Text, _objSource))
			{
				WriteList(objCyberware, 0);
				intTotalCost += objCyberware.TotalCost;
				decTotalESS += objCyberware.CalculatedESS;
			}

			lblEssence.Text = Math.Round(decTotalESS, _objCharacter.Options.EssenceDecimals).ToString();
			lblCost.Text = String.Format("{0:###,###,##0¥}", intTotalCost);
			_intCost = intTotalCost;
		}
		#endregion

		#region Properties
		/// <summary>
		/// Essence cost multiplier from the character.
		/// </summary>
		public double CharacterESSMultiplier
		{
			set
			{
				_dblCharacterESSModifier = value;
			}
		}

		/// <summary>
		/// Name of Suite that was selected in the dialogue.
		/// </summary>
		public string SelectedSuite
		{
			get
			{
				return _strSelectedSuite;
			}
		}

		/// <summary>
		/// Total cost of the Cyberware Suite. This is done to make it easier to obtain the actual cost in Career Mode.
		/// </summary>
		public int TotalCost
		{
			get
			{
				return _intCost;
			}
		}
		#endregion

		#region Methods
		/// <summary>
		/// Accept the selected item and close the form.
		/// </summary>
		private void AcceptForm()
		{
			_strSelectedSuite = lstCyberware.Text;
			this.DialogResult = DialogResult.OK;
		}

		/// <summary>
		/// Write out the Cyberware in the list to the label.
		/// </summary>
		/// <param name="objCyberware">Cyberware to iterate through.</param>
		/// <param name="intDepth">Current dept in the list to determine how many spaces to print.</param>
		private void WriteList(Cyberware objCyberware, int intDepth)
		{
			string strSpace = "";
			for (int i = 0; i <= intDepth; i++)
				strSpace += "   ";
				
			lblCyberware.Text += strSpace + objCyberware.DisplayName + "\n";

			foreach (Cyberware objPlugin in objCyberware.Children)
				WriteList(objPlugin, intDepth + 1);
		}
		#endregion
	}
}