using System.Collections.Generic;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The print window of one character: opened once, then reused until it is closed.
	/// </summary>
	public class PrintWindow
	{
		private readonly Character _objCharacter;
		private frmViewer _frmViewer;

		public PrintWindow(Character objCharacter)
		{
			_objCharacter = objCharacter;
		}

		/// <summary>
		/// Show the character in its print window.
		/// </summary>
		public void Print()
		{
			if (_frmViewer != null)
			{
				// - not in the background: an error there is lost and the old sheet looks current
				// - a failed print must not bring the old sheet to the front
				_frmViewer.PrintAgain();
				_frmViewer.Activate();
				return;
			}

			List<Character> lstCharacters = new List<Character> { _objCharacter };
			// Before the window exists: a failed print must not leave one behind that never opened.
			XmlDocument objCharacterXML = CharacterPrint.ToDocument(lstCharacters);
			_frmViewer = new frmViewer();
			_frmViewer.Characters = lstCharacters;
			_frmViewer.CharacterXML = objCharacterXML;
			_frmViewer.FormClosed += (sender, e) => _frmViewer = null;
			_frmViewer.Show();
		}

		/// <summary>
		/// Print the character again if its window is open.
		/// </summary>
		public void Refresh()
		{
			_frmViewer?.RefreshView();
		}
	}
}
