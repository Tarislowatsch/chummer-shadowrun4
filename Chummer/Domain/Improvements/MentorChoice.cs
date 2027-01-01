using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// A selected mentor spirit or paragon. A bonus is null if there is none.
	/// </summary>
	public class MentorChoice
	{
		public string Name { get; set; }

		public XmlNode Bonus { get; set; }

		public string Choice1 { get; set; }

		public XmlNode Choice1Bonus { get; set; }

		public string Choice2 { get; set; }

		public XmlNode Choice2Bonus { get; set; }

		/// <param name="objXmlMentor">Entry of mentors.xml or paragons.xml.</param>
		/// <param name="strChoice1">Selected name of the first set, empty if the mentor has none.</param>
		/// <param name="strChoice2">Selected name of the second set, empty if the mentor has none.</param>
		public static MentorChoice Of(XmlNode objXmlMentor, string strChoice1, string strChoice2)
		{
			return new MentorChoice
			{
				Name = objXmlMentor["name"].InnerText,
				Bonus = objXmlMentor["bonus"],
				Choice1 = strChoice1,
				Choice1Bonus = BonusOf(objXmlMentor, strChoice1),
				Choice2 = strChoice2,
				Choice2Bonus = BonusOf(objXmlMentor, strChoice2),
			};
		}

		/// <summary>
		/// Entries of the mentors in a category the character can choose from.
		/// </summary>
		/// <param name="objXmlDocument">Content of mentors.xml or paragons.xml.</param>
		public static IEnumerable<XmlNode> Offered(Character objCharacter, XmlDocument objXmlDocument, string strCategory)
		{
			return objXmlDocument.SelectNodes("/chummer/mentors/mentor[category = " + XPathLiteral.Of(strCategory) + " and (" + objCharacter.Options.BookXPath() + ")]").Cast<XmlNode>();
		}

		/// <summary>
		/// Bonuses of a mentor to choose one from, empty if there are none.
		/// </summary>
		public static List<ListItem> FirstSet(XmlNode objXmlMentor)
		{
			return Choices(objXmlMentor, "not(@set) or @set != \"2\"");
		}

		/// <summary>
		/// Further bonuses of a mentor to choose one from, empty if there are none.
		/// </summary>
		public static List<ListItem> SecondSet(XmlNode objXmlMentor)
		{
			return Choices(objXmlMentor, "@set = \"2\"");
		}

		private static List<ListItem> Choices(XmlNode objXmlMentor, string strSet)
		{
			return objXmlMentor.SelectNodes("choices/choice[" + strSet + "]").Cast<XmlNode>().Select(ListItem.Of).ToList();
		}

		private static XmlNode BonusOf(XmlNode objXmlMentor, string strChoice)
		{
			return objXmlMentor.SelectSingleNode("choices/choice[name = " + XPathLiteral.Of(strChoice) + "]/bonus");
		}
	}
}
