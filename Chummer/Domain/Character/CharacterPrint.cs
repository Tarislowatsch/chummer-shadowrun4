using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The print document: the sheets, the exports and external tools all read it.
	/// </summary>
	public static class CharacterPrint
	{
		// Goes up with every change to the document, see docs/EXPORT-FORMAT.md.
		public const int SchemaVersion = 13;

		/// <summary>
		/// The print document of the characters as text.
		/// </summary>
		/// <param name="lstCharacters">Characters to print, read one at a time.</param>
		public static string ToXml(IEnumerable<Character> lstCharacters)
		{
			using (MemoryStream objStream = new MemoryStream())
			{
				UTF8Encoding objEncoding = new UTF8Encoding(false);
				XmlTextWriter objWriter = new XmlTextWriter(objStream, objEncoding);
				objWriter.WriteStartDocument();

				// <characters>
				objWriter.WriteStartElement("characters");
				objWriter.WriteAttributeString("lang", GlobalOptions.Instance.Language);
				objWriter.WriteAttributeString("schemaversion", XmlConvert.ToString(SchemaVersion));
				// Print formats numbers with the thread's culture, whatever the language is.
				NumberFormatInfo objNumbers = NumberFormatInfo.CurrentInfo;
				objWriter.WriteAttributeString("decimalseparator", objNumbers.NumberDecimalSeparator);
				objWriter.WriteAttributeString("groupseparator", objNumbers.NumberGroupSeparator);

				DataState.Print(objWriter);

				foreach (Character objCharacter in lstCharacters)
					objCharacter.PrintToStream(objStream, objWriter);

				// </characters>
				objWriter.WriteEndElement();
				objWriter.WriteEndDocument();
				objWriter.Flush();
				return objEncoding.GetString(objStream.ToArray());
			}
		}

		/// <summary>
		/// The print document of the characters, loaded.
		/// </summary>
		/// <param name="lstCharacters">Characters to print, read one at a time.</param>
		public static XmlDocument ToDocument(IEnumerable<Character> lstCharacters)
		{
			XmlDocument objDocument = new XmlDocument();
			objDocument.LoadXml(ToXml(lstCharacters));
			return objDocument;
		}
	}
}
