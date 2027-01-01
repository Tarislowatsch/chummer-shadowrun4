using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Complex Forms and their options a character can choose from.
	/// </summary>
	public static class TechProgramOffer
	{
		/// <summary>
		/// Entries of programs.xml.
		/// </summary>
		public static IEnumerable<XmlNode> ComplexForms(Character objCharacter)
		{
			XmlNode objXmlCritter = objCharacter.IsCritter
				? CatalogLookup.Find("critters.xml", "metatypes/metatype", objCharacter.Metatype)
				: null;
			XmlNode[] aobjOptional = objXmlCritter?["optionalcomplexforms"] == null
				? null
				: objXmlCritter.SelectNodes("optionalcomplexforms/complexform").Cast<XmlNode>().ToArray();
			bool blnSkillsofts = objCharacter.IgnoreRules || objCharacter.Metamagics.Any(objMetamagic => objMetamagic.Name == "Biowire");

			XmlDocument objXmlDocument = XmlManager.Instance.Load("programs.xml");
			foreach (XmlNode objXmlProgram in objXmlDocument.SelectNodes("/chummer/programs/program[" + objCharacter.Options.BookXPath() + "]"))
			{
				string strCategory = objXmlProgram["category"].InnerText;
				if (strCategory == "Skillsofts" && !blnSkillsofts)
					continue;
				if (strCategory == "Autosoft" && !objCharacter.Options.TechnomancerAllowAutosoft)
					continue;
				if (aobjOptional == null || aobjOptional.Any(objXmlForm => Covers(objXmlForm, objXmlProgram["name"].InnerText, strCategory)))
					yield return objXmlProgram;
			}
		}

		/// <summary>
		/// Entries of the options in programs.xml.
		/// </summary>
		/// <param name="strProgramCategory">Category of the Complex Form that gets the option.</param>
		public static IEnumerable<XmlNode> Options(Character objCharacter, string strProgramCategory)
		{
			XmlDocument objXmlDocument = XmlManager.Instance.Load("programs.xml");
			return objXmlDocument.SelectNodes("/chummer/options/option[" + objCharacter.Options.BookXPath() + "]").Cast<XmlNode>()
				.Where(objXmlOption => objXmlOption["programtypes"] == null
					|| objXmlOption.SelectNodes("programtypes/programtype").Cast<XmlNode>().Any(objXmlType => objXmlType.InnerText == strProgramCategory));
		}

		// A sprite's optional form names a program or allows a whole category.
		private static bool Covers(XmlNode objXmlForm, string strProgram, string strCategory)
		{
			return objXmlForm.InnerText == strProgram || objXmlForm.Attributes["category"]?.InnerText == strCategory;
		}
	}
}
