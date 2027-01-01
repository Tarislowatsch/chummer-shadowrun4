using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Qualities a character can choose from.
	/// </summary>
	public sealed class QualityOffer
	{
		private readonly Character _objCharacter;
		private readonly string _strReplaced;
		private readonly XmlDocument _objXmlDocument = XmlManager.Instance.Load("qualities.xml");
		private readonly XmlNode _objXmlDigitalBeing;

		/// <param name="strReplaced">Quality the character gives up for the new one, empty if there is none.</param>
		public QualityOffer(Character objCharacter, string strReplaced = "")
		{
			_objCharacter = objCharacter;
			_strReplaced = strReplaced;
			if (objCharacter.IsDigitalBeing)
				_objXmlDigitalBeing = CatalogLookup.Find("metatypes.xml", "metatypes/metatype", objCharacter.Metatype);
		}

		/// <summary>
		/// Whether the character may take Metagenetic Qualities.
		/// </summary>
		public bool IncludesMetagenetic
		{
			get
			{
				// - 360-degree Eyesight stands for all of them
				// - renamed: a character that already has it may still take the others
				XmlNode objXmlProbe = _objXmlDocument.SelectSingleNode("/chummer/qualities/quality[name = \"360-degree Eyesight\"]").Clone();
				objXmlProbe["name"].InnerText = "Dummy Quality";
				return Allows(objXmlProbe);
			}
		}

		/// <summary>
		/// Entries of qualities.xml.
		/// </summary>
		/// <param name="blnMetagenetic">Only the metagenetic ones.</param>
		/// <param name="blnOnlyAllowed">Leave out those the character may not take.</param>
		public IEnumerable<XmlNode> Qualities(string strCategory, bool blnMetagenetic, bool blnOnlyAllowed)
		{
			string strFilter = "category = " + XPathLiteral.Of(strCategory) + " and (" + _objCharacter.Options.BookXPath() + ")";
			if (blnMetagenetic)
				strFilter += " and (required/oneof[contains(., 'Changeling (Class I SURGE)')] or metagenetic = 'yes')";
			return _objXmlDocument.SelectNodes("/chummer/qualities/quality[" + strFilter + "]").Cast<XmlNode>()
				.Where(objXmlQuality => !blnOnlyAllowed || (IsOpenToMetatype(objXmlQuality) && Allows(objXmlQuality)));
		}

		private bool Allows(XmlNode objXmlQuality)
		{
			return RequirementCheck.OfQuality(_objCharacter, objXmlQuality, _strReplaced).Passed;
		}

		// A digital being has its own list.
		private bool IsOpenToMetatype(XmlNode objXmlQuality)
		{
			return !_objCharacter.IsDigitalBeing || _objXmlDigitalBeing?.SelectSingleNode("qualityrestriction/" + objXmlQuality["category"].InnerText.ToLower()
				+ "/quality[. = " + XPathLiteral.Of(objXmlQuality["name"].InnerText) + "]") != null;
		}
	}
}
