using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The kinds of Spirits or Sprites a character can call.
	/// </summary>
	public static class SpiritOffer
	{
		/// <param name="strTradition">Tradition of a magician or Stream of a technomancer.</param>
		/// <param name="strCurrent">Kind the Spirit has: it stays in the list.</param>
		public static List<ListItem> Kinds(Character objCharacter, SpiritType objType, string strTradition, string strCurrent)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load(objType == SpiritType.Spirit ? "traditions.xml" : "streams.xml");
			XmlDocument objXmlCritterDocument = XmlManager.Instance.Load("critters.xml");

			List<ListItem> lstKinds = new List<ListItem>();
			foreach (XmlNode objXmlSpirit in objXmlDocument.SelectNodes("/chummer/traditions/tradition[name = " + XPathLiteral.Of(strTradition) + "]/spirits/spirit"))
				lstKinds.Add(Kind(objXmlSpirit.InnerText, objXmlCritterDocument));

			// Sprite Link adds further ones.
			if (objCharacter.RESEnabled)
				lstKinds.AddRange(objCharacter.Improvements
					.Where(objImprovement => objImprovement.ImproveType == Improvement.ImprovementType.AddSprite)
					.Select(objImprovement => new ListItem { Value = objImprovement.ImprovedName, Name = objImprovement.ImprovedName }));

			if (strCurrent != "" && !lstKinds.Exists(objItem => objItem.Value == strCurrent))
				lstKinds.Add(Kind(strCurrent, objXmlCritterDocument));
			return lstKinds;
		}

		// Not every kind has a critter entry, Blood Spirit for one.
		private static ListItem Kind(string strName, XmlDocument objXmlCritterDocument)
		{
			XmlNode objXmlCritter = objXmlCritterDocument.SelectSingleNode("/chummer/metatypes/metatype[name = " + XPathLiteral.Of(strName) + "]");
			return objXmlCritter == null ? new ListItem { Value = strName, Name = strName } : ListItem.Of(objXmlCritter);
		}
	}
}
