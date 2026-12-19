using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Xml;

namespace Chummer
{
	public partial class frmPrintMultiple : Form
	{
		#region Control Events
		public frmPrintMultiple()
		{
			InitializeComponent();
			LanguageManager.Instance.Load(GlobalOptions.Instance.Language, this);
			MoveControls();
		}

		private void cmdSelectCharacter_Click(object sender, EventArgs e)
		{
			// Add the selected Files to the list of characters to print.
			if (dlgOpenFile.ShowDialog(this) == DialogResult.OK)
			{
				foreach (string strFileName in dlgOpenFile.FileNames)
				{
					string[] strLongName = strFileName.Split(Path.DirectorySeparatorChar);
					TreeNode objNode = new TreeNode();
					objNode.Text = strLongName[strLongName.Length - 1];
					objNode.Tag = strFileName;
					treCharacters.Nodes.Add(objNode);
				}
			}
		}

		private void cmdDelete_Click(object sender, EventArgs e)
		{
			try
			{
				treCharacters.SelectedNode.Remove();
			}
			catch
			{
			}
		}

		private void cmdPrint_Click(object sender, EventArgs e)
		{
			prgProgress.Value = 0;
			prgProgress.Maximum = treCharacters.Nodes.Count;

			XmlDocument objCharacterXML = CharacterPrint.ToDocument(LoadCharacters());

			// Set the ProgressBar back to 0.
			prgProgress.Value = 0;

			frmViewer frmViewCharacter = new frmViewer();
			frmViewCharacter.CharacterXML = objCharacterXML;
			frmViewCharacter.SelectedSheet = "Game Master Summary";
			frmViewCharacter.ShowDialog();
		}
		#endregion

		#region Methods
		// Lazy: the progress bar moves after each character is printed.
		private IEnumerable<Character> LoadCharacters()
		{
			foreach (TreeNode objNode in treCharacters.Nodes)
			{
				Character objCharacter = new Character();
				objCharacter.FileName = objNode.Tag.ToString();
				objCharacter.Load();

				yield return objCharacter;
				prgProgress.Value++;
				Application.DoEvents();
			}
		}

		private void MoveControls()
		{
			int intWidth = Math.Max(cmdSelectCharacter.Width, cmdPrint.Width);
			intWidth = Math.Max(intWidth, cmdDelete.Width);
			cmdSelectCharacter.AutoSize = false;
			cmdPrint.AutoSize = false;
			cmdDelete.AutoSize = false;

			cmdSelectCharacter.Width = intWidth;
			cmdPrint.Width = intWidth;
			cmdDelete.Width = intWidth;
			this.Width = cmdPrint.Left + cmdPrint.Width + 19;

			prgProgress.Width = this.Width - prgProgress.Left - 19;
		}
		#endregion
	}
}