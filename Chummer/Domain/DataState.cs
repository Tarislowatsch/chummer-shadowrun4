using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Tells an external tool whether its copy of the data files has the same entries, see docs/EXPORT-FORMAT.md.
	/// </summary>
	public static class DataState
	{
		/// <summary>
		/// Write the key hash of every base data file and the names of the files merged into them.
		/// </summary>
		/// <param name="objWriter">Writer of the print document.</param>
		public static void Print(XmlTextWriter objWriter)
		{
			string[] lstBaseFiles = XmlManager.BaseFiles();

			// Attributes only: a sheet without a template for the element would print a text.
			// <datastate>
			objWriter.WriteStartElement("datastate");
			foreach (string strFile in lstBaseFiles)
			{
				// <datafile />
				objWriter.WriteStartElement("datafile");
				objWriter.WriteAttributeString("name", Path.GetFileName(strFile));
				objWriter.WriteAttributeString("keyhash", KeyHash(strFile));
				objWriter.WriteEndElement();
			}
			foreach (string strFile in lstBaseFiles.Select(Path.GetFileName).SelectMany(strBaseFile =>
				XmlManager.MergedFiles("override", strBaseFile).Concat(XmlManager.MergedFiles("custom", strBaseFile))))
			{
				// <mergedfile />
				objWriter.WriteStartElement("mergedfile");
				objWriter.WriteAttributeString("name", Path.GetFileName(strFile));
				objWriter.WriteEndElement();
			}
			// </datastate>
			objWriter.WriteEndElement();
		}

		// Read from the disk: the document of XmlManager has the custom files merged in.
		private static string KeyHash(string strFile)
		{
			XmlDocument objData = new XmlDocument();
			objData.Load(strFile);
			IEnumerable<string> lstKeys = CatalogKey.AllIn(objData).OrderBy(strKey => strKey, StringComparer.Ordinal);
			using (SHA256 objHash = SHA256.Create())
			{
				byte[] bytHash = objHash.ComputeHash(Encoding.UTF8.GetBytes(string.Join("\n", lstKeys)));
				return BitConverter.ToString(bytHash).Replace("-", "").ToLowerInvariant();
			}
		}
	}
}
