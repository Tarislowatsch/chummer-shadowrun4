using System;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// The values in critters.xml that depend on the Force of the Critter.
	/// </summary>
	public static class CritterFormula
	{
		/// <summary>
		/// Convert Force, 1D6, or 2D6 into a usable value.
		/// </summary>
		/// <param name="strIn">Expression to convert.</param>
		/// <param name="intForce">Force value to use.</param>
		/// <param name="intOffset">Dice offset.</param>
		/// <returns></returns>
		public static string ExpressionToString(string strIn, int intForce, int intOffset)
		{
			int intValue = 0;
			XmlDocument objXmlDocument = new XmlDocument();
			XPathNavigator nav = objXmlDocument.CreateNavigator();
			XPathExpression xprAttribute = nav.Compile(strIn.Replace("/", " div ").Replace("F", intForce.ToString()).Replace("1D6", intForce.ToString()).Replace("2D6", intForce.ToString()));
			// This statement is wrapped in a try/catch since trying 1 div 2 results in an error with XSLT.
			try
			{
				intValue = Convert.ToInt32(nav.Evaluate(xprAttribute).ToString());
			}
			catch
			{
				intValue = 1;
			}
			intValue += intOffset;
			if (intForce > 0)
			{
				if (intValue < 1)
					intValue = 1;
			}
			else
			{
				if (intValue < 0)
					intValue = 0;
			}
			return intValue.ToString();
		}

		/// <summary>
		/// The Rating of something a Critter comes with.
		/// </summary>
		/// <param name="strIn">Rating as it is written in the data, such as F+2.</param>
		/// <param name="intForce">Force of the Critter, 0 for one without Force.</param>
		public static int RatingFor(string strIn, int intForce)
		{
			return Convert.ToInt32(ExpressionToString(strIn, intForce, 0));
		}
	}
}
