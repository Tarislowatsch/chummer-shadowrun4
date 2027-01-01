using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Metamagics and Echoes a character can choose from.
	/// </summary>
	public static class MetamagicOffer
	{
		/// <summary>
		/// Entries of metamagic.xml. A Mystic Adept can choose from those for Magicians and for Adepts.
		/// </summary>
		/// <param name="blnOnlyAllowed">Leave out those whose requirements are not met.</param>
		public static IEnumerable<XmlNode> Metamagics(Character objCharacter, bool blnOnlyAllowed)
		{
			string strTradition = "";
			if (objCharacter.MAGEnabled && objCharacter.MagicianEnabled != objCharacter.AdeptEnabled)
				strTradition = objCharacter.MagicianEnabled ? "magician = 'yes' and " : "adept = 'yes' and ";
			XmlDocument objXmlDocument = XmlManager.Instance.Load("metamagic.xml");
			return Allowed(objCharacter, objXmlDocument.SelectNodes("/chummer/metamagics/metamagic[" + strTradition + "(" + objCharacter.Options.BookXPath() + ")]"), blnOnlyAllowed);
		}

		/// <summary>
		/// Entries of echoes.xml.
		/// </summary>
		/// <param name="blnOnlyAllowed">Leave out those whose requirements are not met.</param>
		public static IEnumerable<XmlNode> Echoes(Character objCharacter, bool blnOnlyAllowed)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load("echoes.xml");
			return Allowed(objCharacter, objXmlDocument.SelectNodes("/chummer/echoes/echo[" + objCharacter.Options.BookXPath() + "]"), blnOnlyAllowed);
		}

		private static IEnumerable<XmlNode> Allowed(Character objCharacter, XmlNodeList objXmlEntries, bool blnOnlyAllowed)
		{
			return objXmlEntries.Cast<XmlNode>()
				.Where(objXmlEntry => !blnOnlyAllowed || RequirementCheck.OfMetamagic(objCharacter, objXmlEntry).Passed);
		}
	}
}
