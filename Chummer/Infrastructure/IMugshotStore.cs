using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace Chummer
{
	/// <summary>
	/// Takes a character's decoded portrait during printing and returns the URL the sheets show.
	/// The image stays the caller's: a store neither disposes it nor keeps a reference to it.
	/// </summary>
	public interface IMugshotStore
	{
		string Store(Image imgMugshot);
	}
}
