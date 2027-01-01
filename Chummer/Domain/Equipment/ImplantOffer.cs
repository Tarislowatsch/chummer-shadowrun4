using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Cyberware or Bioware a character can choose from.
	/// </summary>
	public sealed class ImplantOffer
	{
		private readonly Character _objCharacter;
		private readonly XmlDocument _objXmlDocument;
		private readonly string _strEntries;

		public ImplantOffer(Character objCharacter, Improvement.ImprovementSource objSource)
		{
			bool blnBioware = objSource == Improvement.ImprovementSource.Bioware;
			_objCharacter = objCharacter;
			_objXmlDocument = XmlManager.Instance.Load(blnBioware ? "bioware.xml" : "cyberware.xml");
			_strEntries = blnBioware ? "/chummer/biowares/bioware" : "/chummer/cyberwares/cyberware";
		}

		/// <summary>
		/// Only pieces that fit into another one.
		/// </summary>
		public bool OnlySubsystems { get; set; }

		/// <summary>
		/// The holder takes modular plugins: they have categories of their own.
		/// </summary>
		public bool ModularPlugins { get; set; }

		/// <summary>
		/// Entries of the categories.
		/// </summary>
		public IEnumerable<XmlNode> Categories => CatalogLookup.Categories(_objXmlDocument)
			.Where(objXmlCategory => ModularPlugins || objXmlCategory.Attributes["show"] == null);

		/// <summary>
		/// Entries of the pieces in a category.
		/// </summary>
		public IEnumerable<XmlNode> Implants(string strCategory)
		{
			string strFilter = CatalogLookup.InCategory(strCategory, _objCharacter.Options);
			if (OnlySubsystems)
				strFilter += " and contains(capacity, \"[\")";
			return _objXmlDocument.SelectNodes(_strEntries + "[" + strFilter + "]").Cast<XmlNode>();
		}

		/// <summary>
		/// Whether the pieces of a category come in the Standard Grade only.
		/// </summary>
		public static bool HasOnlyStandardGrade(string strCategory)
		{
			return strCategory.StartsWith("Genetech:") || strCategory == "Symbiont" || strCategory == "Genetic Infusions";
		}

		/// <summary>
		/// The only Grade a piece comes in, null if there is a choice.
		/// </summary>
		public static string FixedGradeOf(XmlNode objXmlImplant)
		{
			return objXmlImplant["forcegrade"]?.InnerText ?? FixedGradeOf(objXmlImplant["category"].InnerText);
		}

		/// <summary>
		/// The only Grade the pieces of a category come in, null if there is a choice.
		/// </summary>
		public static string FixedGradeOf(string strCategory)
		{
			return HasOnlyStandardGrade(strCategory) ? "Standard" : null;
		}

		/// <summary>
		/// Grades the character can get a piece in: Cultured Bioware is never second-hand.
		/// </summary>
		public static List<ListItem> Grades(Character objCharacter, Improvement.ImprovementSource objSource, string strCategory)
		{
			GradeList objGrades = objSource == Improvement.ImprovementSource.Bioware ? GlobalOptions.BiowareGrades : GlobalOptions.CyberwareGrades;
			bool blnAdapsin = objCharacter.AdapsinEnabled;
			return objGrades
				.Where(objGrade => (blnAdapsin || !objGrade.Adapsin) && (strCategory != "Cultured" || !objGrade.SecondHand))
				.Select(objGrade => new ListItem { Value = objGrade.Name, Name = objGrade.DisplayName }).ToList();
		}
	}
}
