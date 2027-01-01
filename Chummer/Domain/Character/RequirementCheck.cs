using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// What keeps a character from taking an entry of a data file.
	/// </summary>
	public sealed class RequirementCheck
	{
		private readonly Character _objCharacter;
		private readonly List<string> _lstForbidden = new List<string>();
		private readonly List<RequirementGroup> _lstMissing = new List<RequirementGroup>();

		private RequirementCheck(Character objCharacter)
		{
			_objCharacter = objCharacter;
		}

		/// <param name="objXmlQuality">Entry of qualities.xml.</param>
		/// <param name="strReplaced">Quality the character gives up for it: it forbids nothing.</param>
		public static RequirementCheck OfQuality(Character objCharacter, XmlNode objXmlQuality, string strReplaced = "")
		{
			RequirementCheck objCheck = new RequirementCheck(objCharacter);
			if (objCharacter.IgnoreRules)
				return objCheck;

			// A limit of "no" means that there is none.
			bool blnOnlyOnce = objXmlQuality["limit"] == null || objXmlQuality["limit"].InnerText != "no";
			objCheck.AlreadyTaken = blnOnlyOnce
				&& objCharacter.Qualities.Any(objQuality => objQuality.Name == objXmlQuality["name"].InnerText);
			foreach (XmlNode objGroup in objXmlQuality.SelectNodes("forbidden/oneof"))
				objCheck._lstForbidden.AddRange(objGroup.ChildNodes.OfType<XmlElement>()
					.SelectMany(objNode => objCheck.ForbiddenNames(objNode, strReplaced)));
			objCheck.AddRequired(objXmlQuality);
			return objCheck;
		}

		/// <param name="objXmlMetamagic">Entry of metamagic.xml or echoes.xml.</param>
		public static RequirementCheck OfMetamagic(Character objCharacter, XmlNode objXmlMetamagic)
		{
			RequirementCheck objCheck = new RequirementCheck(objCharacter);
			// The oneof of two metamagics is not checked: one of the choices is missing in the data.
			if (!objCharacter.IgnoreRules)
				objCheck.AddMissing(objXmlMetamagic.SelectNodes("required/allof"), false);
			return objCheck;
		}

		/// <summary>
		/// Holds even for a character that ignores the rules.
		/// </summary>
		/// <param name="objXmlPower">Entry of powers.xml.</param>
		public static RequirementCheck OfPower(Character objCharacter, XmlNode objXmlPower)
		{
			RequirementCheck objCheck = new RequirementCheck(objCharacter);
			objCheck.AddRequired(objXmlPower);
			return objCheck;
		}

		public bool Passed
		{
			get { return !AlreadyTaken && _lstForbidden.Count == 0 && _lstMissing.Count == 0; }
		}

		/// <summary>
		/// The character has it, and may have it only once.
		/// </summary>
		public bool AlreadyTaken { get; private set; }

		/// <summary>
		/// Translated names of what the character has and the entry does not go with.
		/// </summary>
		public IReadOnlyList<string> Forbidden
		{
			get { return _lstForbidden; }
		}

		/// <summary>
		/// The groups of requirements the character does not meet.
		/// </summary>
		public IReadOnlyList<RequirementGroup> Missing
		{
			get { return _lstMissing; }
		}

		private void AddRequired(XmlNode objEntry)
		{
			AddMissing(objEntry.SelectNodes("required/oneof"), true);
			AddMissing(objEntry.SelectNodes("required/allof"), false);
		}

		private void AddMissing(XmlNodeList objGroups, bool blnAnyOf)
		{
			foreach (XmlNode objGroup in objGroups)
			{
				Requirement[] objAll = objGroup.ChildNodes.OfType<XmlElement>()
					.Select(objNode => new Requirement(_objCharacter, objNode)).ToArray();
				Requirement[] objMissing = objAll.Where(objRequirement => !objRequirement.IsMet()).ToArray();
				bool blnMet = blnAnyOf ? objMissing.Length < objAll.Length : objMissing.Length == 0;
				if (!blnMet)
					_lstMissing.Add(new RequirementGroup(blnAnyOf, objMissing));
			}
		}

		private IEnumerable<string> ForbiddenNames(XmlNode objNode, string strReplaced)
		{
			switch (objNode.Name)
			{
				case "quality":
					return _objCharacter.Qualities
						.Where(objQuality => objQuality.Name == objNode.InnerText && objQuality.Name != strReplaced)
						.Select(objQuality => objQuality.DisplayNameShort);
				case "metagenetic":
					return _objCharacter.Qualities.Where(IsMetagenetic).Take(1).Select(objQuality => objQuality.DisplayName);
				case "metatype":
				case "metatypecategory":
				case "metavariant":
					Requirement objRequirement = new Requirement(_objCharacter, objNode);
					return objRequirement.IsMet() ? new[] { objRequirement.Name } : new string[0];
				default:
					return new string[0];
			}
		}

		// A quality from a removed custom file has no entry.
		private static bool IsMetagenetic(Quality objQuality)
		{
			XmlNode objEntry = CatalogLookup.Find("qualities.xml", "qualities/quality", objQuality.Name);
			return objEntry != null && objEntry["metagenetic"] != null && objEntry["metagenetic"].InnerText.ToLower() == "yes";
		}
	}
}
