using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// The Critter Powers a character can choose from.
	/// </summary>
	public sealed class CritterPowerOffer
	{
		// A spirit has at most one of them.
		private static readonly string[] PhysicalForms = { "Materialization", "Possession", "Inhabitation" };

		private readonly Character _objCharacter;
		private readonly XmlDocument _objXmlDocument = XmlManager.Instance.Load("critterpowers.xml");
		private readonly XmlNode _objXmlMetatype;

		public CritterPowerOffer(Character objCharacter)
		{
			_objCharacter = objCharacter;
			if (objCharacter.IsCritter)
				_objXmlMetatype = CatalogLookup.Find("critters.xml", "metatypes/metatype", objCharacter.Metatype);
			if (_objXmlMetatype == null)
				_objXmlMetatype = CatalogLookup.Find("metatypes.xml", "metatypes/metatype", objCharacter.Metatype);
		}

		/// <summary>
		/// Entries of the categories.
		/// </summary>
		public IEnumerable<XmlNode> Categories => _objXmlDocument.SelectNodes("/chummer/categories/category").Cast<XmlNode>()
			.Where(objXmlCategory => IsOpen(objXmlCategory.InnerText));

		/// <summary>
		/// Entries of the powers in a category. A metatype with powers of its own has the same ones in most of them.
		/// </summary>
		public IEnumerable<XmlNode> Powers(string strCategory)
		{
			if (strCategory == "Toxic Critter Powers")
				return _objXmlDocument.SelectNodes("/chummer/powers/power[toxic = \"yes\"]").Cast<XmlNode>();
			if (strCategory == "Weakness" || !HasOptionalPowers)
				return _objXmlDocument.SelectNodes("/chummer/powers/power[category = " + XPathLiteral.Of(strCategory) + "]").Cast<XmlNode>();
			return OwnPowers()
				.Select(strName => _objXmlDocument.SelectSingleNode("/chummer/powers/power[name = " + XPathLiteral.Of(strName) + "]"))
				.Where(objXmlPower => objXmlPower != null);
		}

		/// <summary>
		/// Power Points a Free Spirit pays for a power, null if it has no price.
		/// </summary>
		public double? PriceOf(string strPower)
		{
			if (_objCharacter.Metatype != "Free Spirit" || _objCharacter.IsCritter)
				return null;

			XmlNode objXmlPower = _objXmlMetatype.SelectSingleNode("optionalpowers/power[. = " + XPathLiteral.Of(strPower) + "]");
			return objXmlPower == null ? (double?)null : XmlConvert.ToDouble(objXmlPower.Attributes["cost"].InnerText);
		}

		private bool HasOptionalPowers => _objXmlMetatype?["optionalpowers"] != null;

		private bool IsOpen(string strCategory)
		{
			string strKind = _objCharacter.MetatypeCategory;
			switch (strCategory)
			{
				case "Allowed Optional Powers":
					return HasOptionalPowers;
				case "Free Spirit":
					return _objCharacter.Metatype == "Free Spirit";
				case "Toxic Critter Powers":
					return strKind == "Toxic Critters";
				case "Emergent":
					return strKind.EndsWith("Sprites") || strKind.EndsWith("Sprite") || strKind.EndsWith("A.I.s")
						|| strKind == "Technocritters" || strKind == "Protosapients";
				case "Echoes":
					return _objCharacter.IsFreeSprite;
				case "Shapeshifter":
					return strKind == "Shapeshifter";
				default:
					return true;
			}
		}

		// The optional ones and those the metatype comes with that were deleted.
		private IEnumerable<string> OwnPowers()
		{
			List<string> lstNames = _objXmlMetatype.SelectNodes("optionalpowers/power").Cast<XmlNode>()
				.Select(objXmlPower => objXmlPower.InnerText).ToList();
			bool blnHasForm = PhysicalForms.Any(HasPower);
			foreach (XmlNode objXmlPower in _objXmlMetatype.SelectNodes("powers/power"))
			{
				string strName = objXmlPower.InnerText;
				if (HasPower(strName) || (blnHasForm && PhysicalForms.Contains(strName)))
					continue;

				lstNames.Add(strName);
				if (strName == "Materialization")
					lstNames.AddRange(PhysicalForms.Except(lstNames).ToList());
			}
			return lstNames;
		}

		private bool HasPower(string strName)
		{
			return _objCharacter.CritterPowers.Any(objPower => objPower.Name == strName);
		}
	}
}
