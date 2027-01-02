using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Gives a character Qualities and takes them away, with everything they bring along.
	/// </summary>
	public sealed class QualityEditor
	{
		private readonly Character _objCharacter;
		private readonly ImprovementManager _objImprovementManager;
		private readonly CommonFunctions _objFunctions;

		public QualityEditor(Character objCharacter, ImprovementManager objImprovementManager)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = objImprovementManager;
			_objFunctions = new CommonFunctions(objCharacter);
		}

		/// <summary>
		/// Get a Quality ready, so that its limits and its price can be checked. It has to be added or discarded.
		/// </summary>
		/// <param name="strName">Name in qualities.xml.</param>
		/// <param name="blnFree">Whether it costs nothing.</param>
		/// <returns>Null if the user cancelled a choice the Quality asks for.</returns>
		public QualityCandidate Prepare(string strName, bool blnFree = false)
		{
			QualityCandidate objCandidate = Create(Entry(strName));
			if (objCandidate.Quality.InternalId == Guid.Empty.ToString())
				return null;
			if (blnFree)
				objCandidate.Quality.BP = 0;
			return objCandidate;
		}

		/// <summary>
		/// Take back the bonus of a Quality that is not added after all.
		/// </summary>
		public void Discard(QualityCandidate objCandidate)
		{
			RemoveBonus(objCandidate.Quality);
		}

		/// <summary>
		/// Give the character a Quality with the Qualities, Critter Powers and Weapons it brings along.
		/// </summary>
		public QualityChange Add(QualityCandidate objCandidate)
		{
			QualityChange objChange = new QualityChange();
			Add(objCandidate, objChange);
			return objChange;
		}

		/// <summary>
		/// Give the character the Qualities of a PACKS Kit.
		/// </summary>
		/// <param name="objXmlKit">Entry in packs.xml.</param>
		public QualityChange AddKit(XmlNode objXmlKit)
		{
			QualityChange objChange = new QualityChange();
			List<XmlNode> lstEntries = ListedEntries(objXmlKit).ToList();
			// A Kit saved from a character lists what a Quality brought along as well.
			List<string> lstGranted = lstEntries.SelectMany(objXmlEntry => GrantedEntries(Entry(objXmlEntry.InnerText)))
				.Select(NameAndExtra).ToList();
			foreach (XmlNode objXmlEntry in lstEntries.Where(objXmlEntry => !lstGranted.Contains(NameAndExtra(objXmlEntry))
				&& !HasGranted(objXmlEntry.InnerText, ExtraOf(objXmlEntry))))
				Add(Create(Entry(objXmlEntry.InnerText), ExtraOf(objXmlEntry)), objChange);
			return objChange;
		}

		/// <summary>
		/// Give the character the Qualities that belong to its Metatype.
		/// </summary>
		/// <param name="objXmlOwner">Entry of the Metatype or Metavariant.</param>
		public QualityChange AddOfMetatype(XmlNode objXmlOwner)
		{
			QualityChange objChange = new QualityChange();
			foreach (XmlNode objXmlEntry in ListedEntries(objXmlOwner))
			{
				QualitySource objSource = objXmlEntry.Attributes["removable"] == null ? QualitySource.Metatype : QualitySource.MetatypeRemovable;
				Add(Create(Entry(objXmlEntry.InnerText), ExtraOf(objXmlEntry), objSource), objChange);
			}
			return objChange;
		}

		/// <summary>
		/// Give the character back a Quality it got rid of, if the data still has it.
		/// </summary>
		/// <param name="strExtra">What was chosen for it.</param>
		/// <param name="strGrantedBy">InternalId of the Quality that brought it along, empty if none did.</param>
		public QualityChange Restore(string strName, string strExtra, string strGrantedBy = "")
		{
			XmlNode objXmlQuality = Entry(strName);
			// Its giver was brought back first and gave it again.
			bool blnBack = strGrantedBy != "" && HasGranted(strName, strExtra);
			if (objXmlQuality == null || blnBack)
				return new QualityChange();

			QualityCandidate objCandidate = Create(objXmlQuality, strExtra);
			objCandidate.Quality.GrantedBy = strGrantedBy;
			return Add(objCandidate);
		}

		/// <summary>
		/// Take a Quality from the character with the Qualities, Critter Powers and the Weapon it brought along.
		/// </summary>
		public QualityChange Remove(Quality objQuality)
		{
			QualityChange objChange = new QualityChange();
			Remove(objQuality, objChange);
			return objChange;
		}

		/// <summary>
		/// Replace a Quality by another one.
		/// </summary>
		public QualityChange Swap(Quality objOld, QualityCandidate objNew)
		{
			// A latent Quality that awakens: the special Attribute starts at 1 despite lost Essence.
			if (objNew.Entry["latentsource"] != null && objNew.Entry["latentsource"].InnerText == objOld.Name)
				_objCharacter.OverrideSpecialAttributeEssenceLoss = true;

			// The old one goes first: losing its critter tab takes all Critter Powers away.
			QualityChange objChange = new QualityChange();
			Remove(objOld, objChange);
			Add(objNew, objChange);
			return objChange;
		}

		/// <summary>
		/// Buy off a Quality of the Metatype in creation. A hidden one in its place keeps the price.
		/// </summary>
		public QualityChange BuyOff(Quality objQuality)
		{
			// A clone keeps the emptied bonus out of the cached qualities.xml.
			XmlNode objXmlReplacement = Entry(objQuality.Name).Clone();
			if (objXmlReplacement["bonus"] != null)
				objXmlReplacement["bonus"].InnerText = "";

			Quality objReplacement = Create(objXmlReplacement).Quality;
			objReplacement.BP *= -1;
			objReplacement.Type = QualityType.Positive;
			objReplacement.AllowPrint = false;
			objReplacement.ContributeToLimit = false;
			_objCharacter.Qualities.Add(objReplacement);

			return Remove(objQuality);
		}

		private void Add(QualityCandidate objCandidate, QualityChange objChange)
		{
			objCandidate.Quality.KeepWithoutChoice();
			_objCharacter.Qualities.Add(objCandidate.Quality);
			_objCharacter.Weapons.AddRange(objCandidate.Weapons);
			objChange.Qualities.Add(objCandidate.Quality);
			objChange.Weapons.AddRange(objCandidate.Weapons);

			foreach (XmlNode objXmlGranted in GrantedEntries(objCandidate.Entry))
			{
				if (_objCharacter.Qualities.Any(objOwned => IsGranted(objXmlGranted, objOwned)))
					continue;
				QualityCandidate objGranted = Create(Entry(objXmlGranted.InnerText), ExtraOf(objXmlGranted));
				objGranted.Quality.GrantedBy = objCandidate.Quality.InternalId;
				Add(objGranted, objChange);
			}

			objChange.CritterPowers.AddRange(CritterPower.AddGranted(_objCharacter, objCandidate.Entry));
		}

		private void Remove(Quality objQuality, QualityChange objChange)
		{
			RemoveBonus(objQuality);
			_objCharacter.Qualities.Remove(objQuality);
			objChange.RemovedIds.Add(objQuality.InternalId);
			objChange.RemovedIds.AddRange(CommonFunctions.RemoveBroughtWeapon(objQuality.WeaponID, _objCharacter.Weapons,
				objGear => _objFunctions.DeleteGear(objGear, _objImprovementManager)));

			// Null: it came from a custom file that is gone.
			XmlNode objXmlQuality = Entry(objQuality.Name);
			if (objXmlQuality != null)
				objChange.RemovedIds.AddRange(CritterPower.RemoveGranted(_objCharacter, _objImprovementManager, objXmlQuality));

			foreach (Quality objGranted in _objCharacter.Qualities.Where(objOwned => objOwned.GrantedBy == objQuality.InternalId).ToList())
			{
				// Another Quality that brings it along as well keeps it.
				Quality objHeir = _objCharacter.Qualities.FirstOrDefault(objOwned => Grants(objOwned, objGranted));
				if (objHeir == null)
					Remove(objGranted, objChange);
				else
					objGranted.GrantedBy = objHeir.InternalId;
			}
		}

		// Whether the character has the Quality because another one brought it along.
		private bool HasGranted(string strName, string strExtra)
		{
			return _objCharacter.Qualities.Any(objOwned => objOwned.GrantedBy != "" && objOwned.Name == strName && objOwned.Extra == strExtra);
		}

		private static bool Grants(Quality objQuality, Quality objGranted)
		{
			XmlNode objXmlQuality = Entry(objQuality.Name);
			return objXmlQuality != null && GrantedEntries(objXmlQuality).Any(objXmlGranted => IsGranted(objXmlGranted, objGranted));
		}

		private static IEnumerable<XmlNode> GrantedEntries(XmlNode objXmlQuality)
		{
			return objXmlQuality.SelectNodes("addqualities/addquality").Cast<XmlNode>();
		}

		// Those of a PACKS Kit, a Metatype or a Metavariant.
		private static IEnumerable<XmlNode> ListedEntries(XmlNode objXmlOwner)
		{
			return objXmlOwner.SelectNodes("qualities/positive/quality | qualities/negative/quality").Cast<XmlNode>();
		}

		private static bool IsGranted(XmlNode objXmlGranted, Quality objQuality)
		{
			return objQuality.Name == objXmlGranted.InnerText && objQuality.Extra == ExtraOf(objXmlGranted);
		}

		private static string NameAndExtra(XmlNode objXmlEntry)
		{
			return objXmlEntry.InnerText + "|" + ExtraOf(objXmlEntry);
		}

		private static string ExtraOf(XmlNode objXmlGranted)
		{
			return objXmlGranted.Attributes["select"]?.InnerText ?? "";
		}

		private void RemoveBonus(Quality objQuality)
		{
			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Quality, objQuality.InternalId);
		}

		private QualityCandidate Create(XmlNode objXmlQuality, string strExtra = "", QualitySource objSource = QualitySource.Selected)
		{
			Quality objQuality = new Quality(_objCharacter);
			List<Weapon> lstWeapons = new List<Weapon>();
			objQuality.Create(objXmlQuality, _objCharacter, objSource, lstWeapons, strExtra);
			return new QualityCandidate(objQuality, objXmlQuality, lstWeapons);
		}

		private static XmlNode Entry(string strName)
		{
			return CatalogLookup.Find("qualities.xml", "qualities/quality", strName);
		}
	}
}
