using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// A child's "+" avail as its parent adds it.
	/// </summary>
	internal static class ChildAvail
	{
		// - only a leading "+" is a surcharge: "Rating + 1" is an absolute avail and adds nothing
		// - the child's own Rating is evaluated, as "+(Rating)F" needs
		// - a child's F outranks the parent's R, never the other way round
		public static int Value(string strChildAvail, int intRating, ref string strAvailText)
		{
			if (!strChildAvail.StartsWith("+"))
				return 0;

			string strExpression = strChildAvail.Substring(1);
			if (strExpression.EndsWith("R") || strExpression.EndsWith("F"))
			{
				if (strAvailText != "F")
					strAvailText = strExpression.Substring(strExpression.Length - 1);
				strExpression = strExpression.Substring(0, strExpression.Length - 1);
			}

			XPathNavigator nav = new XmlDocument().CreateNavigator();
			return Convert.ToInt32(nav.Evaluate(strExpression.Replace("Rating", intRating.ToString())));
		}
	}
}