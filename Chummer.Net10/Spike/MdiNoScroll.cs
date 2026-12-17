// Spike: Majorsilence's MdiClient turns AutoScroll on whenever it places a child.
// - the maximized child then stays too tall and grows on every resize
// - Chummer maximizes every child: the MDI area never needs to scroll
using System;
using System.Drawing;
using System.Linq;
using Majorsilence.Forms;

namespace Chummer
{
	public partial class frmMain
	{
		private void InstallMdiNoScroll()
		{
			MdiChildActivate += (sender, e) =>
			{
				MdiNoScroll();
				// the client turns AutoScroll on again while it finishes placing the child
				BeginInvoke(new Action(MdiNoScroll));
			};
			Resize += (sender, e) => MdiNoScroll();
		}

		private void MdiNoScroll()
		{
			foreach (MdiClient objMdiClient in Controls.OfType<MdiClient>())
			{
				if (objMdiClient.AutoScroll || objMdiClient.AutoScrollMinSize != Size.Empty)
				{
					objMdiClient.AutoScroll = false;
					objMdiClient.AutoScrollMinSize = Size.Empty;
				}
				objMdiClient.PerformLayout();
			}
		}
	}
}
