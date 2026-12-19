using System.Xml;

namespace Chummer
{
	public static class TranslatedPrint
	{
		/// <summary>
		/// Writes a translated field and, next to it, its English value with the suffix _english.
		/// </summary>
		/// <param name="strElement">Name of the translated field.</param>
		/// <param name="strTranslated">Value in the program's language.</param>
		/// <param name="strEnglish">Value as in the data files.</param>
		public static void WriteTranslated(this XmlTextWriter objWriter, string strElement, string strTranslated, string strEnglish)
		{
			objWriter.WriteElementString(strElement, strTranslated);
			objWriter.WriteElementString(strElement + "_english", strEnglish);
		}
	}
}
