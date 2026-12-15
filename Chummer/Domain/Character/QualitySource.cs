using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// Source of the Quality.
	/// </summary>
	public enum QualitySource
	{
		Selected = 0,
		Metatype = 1,
		MetatypeRemovable = 2,
	}
}