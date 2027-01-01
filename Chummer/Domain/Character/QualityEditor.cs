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
		/// Give the character back a Quality it got rid of, if the data still has it.
		/// </summary>
		/// <param name="strExtra">What was chosen for it.</param>
		public QualityChange Restore(string strName, string strExtra)
		{
			XmlNode objXmlQuality = Entry(strName);
			return objXmlQuality == null ? new QualityChange() : Add(Create(objXmlQuality, strExtra));
		}

		/// <summary>
		/// Take a Quality from the character with the Critter Powers and the Weapon it brought along.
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

			foreach (XmlNode objXmlGranted in objCandidate.Entry.SelectNodes("addqualities/addquality"))
			{
				string strExtra = objXmlGranted.Attributes["select"]?.InnerText ?? "";
				if (!_objCharacter.Qualities.Any(objOwned => objOwned.Name == objXmlGranted.InnerText && objOwned.Extra == strExtra))
					Add(Create(Entry(objXmlGranted.InnerText), strExtra), objChange);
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
		}

		private void RemoveBonus(Quality objQuality)
		{
			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Quality, objQuality.InternalId);
		}

		private QualityCandidate Create(XmlNode objXmlQuality, string strExtra = "")
		{
			Quality objQuality = new Quality(_objCharacter);
			List<Weapon> lstWeapons = new List<Weapon>();
			objQuality.Create(objXmlQuality, _objCharacter, QualitySource.Selected, lstWeapons, strExtra);
			return new QualityCandidate(objQuality, objXmlQuality, lstWeapons);
		}

		private static XmlNode Entry(string strName)
		{
			return CatalogLookup.Find("qualities.xml", "qualities/quality", strName);
		}
	}
}
