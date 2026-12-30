using System;
using System.Globalization;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Reads fields a save may lack: without a readable value, the variable keeps the one it has.
	/// </summary>
	public static class OptionalField
	{
		/// <param name="objNode">Node that holds the field.</param>
		/// <param name="strName">Name of the field.</param>
		/// <param name="strValue">Takes any text, even an empty one.</param>
		public static void Read(XmlNode objNode, string strName, ref string strValue)
		{
			strValue = objNode[strName]?.InnerText ?? strValue;
		}

		/// <inheritdoc cref="Read(XmlNode, string, ref string)"/>
		/// <param name="intValue">Takes a whole number.</param>
		public static void Read(XmlNode objNode, string strName, ref int intValue)
		{
			if (int.TryParse(objNode[strName]?.InnerText, out int intRead))
				intValue = intRead;
		}

		/// <inheritdoc cref="Read(XmlNode, string, ref string)"/>
		/// <param name="dblValue">Takes a number.</param>
		/// <param name="objCulture">Culture the number was saved in.</param>
		public static void Read(XmlNode objNode, string strName, ref double dblValue, CultureInfo objCulture)
		{
			if (double.TryParse(objNode[strName]?.InnerText, NumberStyles.Float | NumberStyles.AllowThousands, objCulture, out double dblRead))
				dblValue = dblRead;
		}

		/// <inheritdoc cref="Read(XmlNode, string, ref string)"/>
		/// <param name="blnValue">Takes True or False.</param>
		public static void Read(XmlNode objNode, string strName, ref bool blnValue)
		{
			if (bool.TryParse(objNode[strName]?.InnerText, out bool blnRead))
				blnValue = blnRead;
		}

		/// <inheritdoc cref="Read(XmlNode, string, ref string)"/>
		/// <param name="guiValue">Takes an id, even the empty one.</param>
		public static void Read(XmlNode objNode, string strName, ref Guid guiValue)
		{
			if (Guid.TryParse(objNode[strName]?.InnerText, out Guid guiRead))
				guiValue = guiRead;
		}
	}
}
