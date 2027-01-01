using System;
using System.Linq;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
	/// <summary>
	/// One condition an entry of a data file sets for the character.
	/// </summary>
	public sealed class Requirement
	{
		private static readonly string[] AttributeCodes = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL", "MAG", "RES", "EDG" };

		private readonly Character _objCharacter;
		private readonly XmlNode _objNode;

		internal Requirement(Character objCharacter, XmlNode objNode)
		{
			_objCharacter = objCharacter;
			_objNode = objNode;
		}

		/// <summary>
		/// The tag in the data, such as metatype or careerkarma.
		/// </summary>
		public string Kind
		{
			get { return _objNode.Name; }
		}

		/// <summary>
		/// The translated name of what is needed, or the amount of Karma. Empty for a condition without a name.
		/// </summary>
		public string Name
		{
			get
			{
				switch (Kind)
				{
					case "quality":
						return EntryName("qualities/quality", "qualities.xml");
					case "metamagic":
						return EntryName("metamagics/metamagic", "metamagic.xml");
					case "echo":
						return EntryName("echoes/echo", "echoes.xml");
					case "metatype":
						return EntryName("metatypes/metatype", "metatypes.xml", "critters.xml");
					case "metavariant":
						return EntryName("metatypes/metatype/metavariants/metavariant", "metatypes.xml", "critters.xml");
					case "metatypecategory":
						return CategoryName("metatypes.xml", "critters.xml");
					case "careerkarma":
						return _objNode.InnerText;
					default:
						return "";
				}
			}
		}

		/// <summary>
		/// Whether the character meets it. A condition of an unknown kind is never met.
		/// </summary>
		internal bool IsMet()
		{
			string strValue = _objNode.InnerText;
			switch (Kind)
			{
				case "quality":
					return _objCharacter.Qualities.Any(objQuality => objQuality.Name == strValue);
				case "metamagic":
				case "echo":
					return _objCharacter.Metamagics.Any(objMetamagic => objMetamagic.Name == strValue);
				case "metatype":
					return _objCharacter.Metatype == strValue;
				case "metatypecategory":
					return _objCharacter.MetatypeCategory == strValue;
				case "metavariant":
					return _objCharacter.Metavariant == strValue;
				case "inherited":
					// Only a metatype brings it along.
					return false;
				case "careerkarma":
					return _objCharacter.CareerKarma >= Convert.ToInt32(strValue);
				case "ess":
					return IsEssenceMet(strValue);
				case "skill":
					return _objCharacter.Skills.Any(objSkill => objSkill.Name == _objNode["name"].InnerText && objSkill.Rating >= Number("val"));
				case "attribute":
					return _objNode["total"] != null && _objCharacter.GetAttribute(_objNode["name"].InnerText).TotalValue >= Number("total");
				case "attributetotal":
					return AttributeTotal(_objNode["attributes"].InnerText) >= Number("val");
				case "skillgrouptotal":
					return _objNode["skillgroups"].InnerText.Split('+').Sum(strGroup => GroupRating(strGroup)) >= Number("val");
				case "cyberwares":
					return ImplantCount() >= Number("count");
				case "streetcredvsnotoriety":
					return _objCharacter.StreetCred >= _objCharacter.Notoriety;
				case "damageresistance":
					int intBonus = new ImprovementManager(_objCharacter).ValueOf(Improvement.ImprovementType.DamageResistance);
					return _objCharacter.BOD.TotalValue + intBonus >= Convert.ToInt32(strValue);
				default:
					return false;
			}
		}

		private int Number(string strField)
		{
			return Convert.ToInt32(_objNode[strField].InnerText);
		}

		// A leading minus asks for less than the value.
		private bool IsEssenceMet(string strValue)
		{
			decimal decValue = Convert.ToDecimal(strValue.Replace("-", string.Empty), GlobalOptions.Instance.CultureInfo);
			return strValue.StartsWith("-") ? _objCharacter.Essence < decValue : _objCharacter.Essence >= decValue;
		}

		private int AttributeTotal(string strFormula)
		{
			foreach (string strCode in AttributeCodes)
				strFormula = strFormula.Replace(strCode, _objCharacter.GetAttribute(strCode).Value.ToString());
			XPathNavigator objNavigator = new XmlDocument().CreateNavigator();
			return Convert.ToInt32(objNavigator.Evaluate(strFormula));
		}

		private int GroupRating(string strName)
		{
			SkillGroup objGroup = _objCharacter.SkillGroups.FirstOrDefault(objFind => objFind.Name == strName);
			return objGroup == null ? 0 : objGroup.Rating;
		}

		// - a name counts once, however often the character has it
		// - a category and a plugin count once per implant
		private int ImplantCount()
		{
			return NamesFound(_objNode.SelectNodes("cyberware"), (objImplant, objName) => objImplant.Name == objName.InnerText && IsAt(objImplant, objName))
				+ NamesFound(_objNode.SelectNodes("bioware"), (objImplant, objName) => objImplant.Name == objName.InnerText)
				+ NamesFound(_objNode.SelectNodes("cyberwarecontains"), IsPartOfName)
				+ NamesFound(_objNode.SelectNodes("biowarecontains"), IsPartOfName)
				+ _objNode.SelectNodes("cyberwareplugin").Cast<XmlNode>().Sum(objName =>
					_objCharacter.Cyberware.Count(objImplant => objImplant.Children.Any(objPlugin => objPlugin.Name == objName.InnerText)))
				+ _objNode.SelectNodes("cyberwarecategory").Cast<XmlNode>().Sum(objName =>
					_objCharacter.Cyberware.Count(objImplant => objImplant.Category == objName.InnerText));
		}

		private int NamesFound(XmlNodeList objNames, Func<Cyberware, XmlNode, bool> funIsMatch)
		{
			return objNames.Cast<XmlNode>().Count(objName => _objCharacter.Cyberware.Any(objImplant => funIsMatch(objImplant, objName)));
		}

		private static bool IsPartOfName(Cyberware objImplant, XmlNode objName)
		{
			return objImplant.Name.Contains(objName.InnerText) && IsAt(objImplant, objName);
		}

		// Without a select any location will do.
		private static bool IsAt(Cyberware objImplant, XmlNode objName)
		{
			return objName.Attributes["select"] == null || objName.Attributes["select"].InnerText == objImplant.Location;
		}

		// An entry the data does not have keeps its English name.
		private string EntryName(string strPath, params string[] strFileNames)
		{
			XmlNode objEntry = strFileNames.Select(strFileName => CatalogLookup.Find(strFileName, strPath, _objNode.InnerText))
				.FirstOrDefault(objFound => objFound != null);
			return objEntry == null || objEntry["translate"] == null ? _objNode.InnerText : objEntry["translate"].InnerText;
		}

		private string CategoryName(params string[] strFileNames)
		{
			XmlNode objCategory = strFileNames
				.Select(strFileName => XmlManager.Instance.Load(strFileName)
					.SelectSingleNode("/chummer/categories/category[. = " + XPathLiteral.Of(_objNode.InnerText) + "]"))
				.FirstOrDefault(objFound => objFound != null);
			return objCategory == null || objCategory.Attributes["translate"] == null
				? _objNode.InnerText : objCategory.Attributes["translate"].InnerText;
		}
	}
}
