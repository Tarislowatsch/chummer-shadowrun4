using System.IO;
using System.Xml;
using System.Xml.Xsl;

namespace Chummer
{
	/// <summary>
	/// Runs a stylesheet from the export folder over the print document.
	/// </summary>
	public static class ExportStylesheet
	{
		/// <summary>
		/// The text of the exported file.
		/// </summary>
		/// <param name="strStylesheet">Full path of the stylesheet.</param>
		/// <param name="objCharacterXML">The print document.</param>
		public static string Transform(string strStylesheet, XmlDocument objCharacterXML)
		{
			XslCompiledTransform objXSLTransform = new XslCompiledTransform();
			objXSLTransform.Load(strStylesheet);

			XmlWriterSettings objSettings = objXSLTransform.OutputSettings.Clone();
			objSettings.CheckCharacters = false;
			objSettings.ConformanceLevel = ConformanceLevel.Fragment;

			MemoryStream objStream = new MemoryStream();
			XmlWriter objWriter = XmlWriter.Create(objStream, objSettings);

			objXSLTransform.Transform(objCharacterXML, null, objWriter);
			objStream.Position = 0;

			StreamReader objReader = new StreamReader(objStream);
			return objReader.ReadToEnd();
		}
	}
}
