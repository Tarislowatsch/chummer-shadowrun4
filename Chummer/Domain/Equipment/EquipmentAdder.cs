using System;
using System.Collections.Generic;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Adds equipment from the data to a character. After creation the character pays for it.
	/// </summary>
	/// <remarks>The caller runs DependentValues: its Update returns Skills that the user has to see.</remarks>
	public sealed class EquipmentAdder
	{
		private readonly Character _objCharacter;
		private readonly EquipmentRemover _objRemover;

		public EquipmentAdder(Character objCharacter, EquipmentRemover objRemover)
		{
			_objCharacter = objCharacter;
			_objRemover = objRemover;
		}

		/// <summary>
		/// Add a piece of Armor.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<Armor> AddArmor(string strName, int intMarkup, bool blnFree)
		{
			Armor objArmor = new Armor(_objCharacter);
			objArmor.Create(CatalogLookup.Find("armor.xml", "armors/armor", strName));
			if (IsCancelled(objArmor))
				return new EquipmentAddition<Armor>(AdditionRefusal.ChoiceCancelled);

			_objCharacter.Armor.Add(objArmor);
			if (!Pay(objArmor.TotalCost, objArmor.TotalAvail, intMarkup, blnFree, LanguageManager.Instance.GetString("String_ExpensePurchaseArmor") + " " + objArmor.DisplayNameShort,
				NuyenExpenseType.AddArmor, objArmor))
			{
				_objRemover.RemoveArmor(objArmor.InternalId);
				return new EquipmentAddition<Armor>(AdditionRefusal.NotEnoughNuyen);
			}

			return Added(objArmor, new List<Weapon>());
		}

		/// <summary>
		/// Add a mod to a piece of Armor.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intRating">Wanted Rating, ignored by a mod without one.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<ArmorMod> AddArmorMod(Armor objArmor, string strName, int intRating, int intMarkup, bool blnFree)
		{
			XmlNode objXmlMod = CatalogLookup.Find("armor.xml", "mods/mod", strName);
			ArmorMod objMod = new ArmorMod(_objCharacter);
			List<Weapon> lstWeapons = new List<Weapon>();
			objMod.Create(objXmlMod, Convert.ToInt32(objXmlMod["maxrating"].InnerText) > 1 ? intRating : 0, lstWeapons);
			objMod.Parent = objArmor;
			if (IsCancelled(objMod))
				return new EquipmentAddition<ArmorMod>(AdditionRefusal.ChoiceCancelled);

			int intOriginalCost = objArmor.TotalCost;
			objArmor.ArmorMods.Add(objMod);
			AdditionRefusal enmRefusal = AdditionRefusal.None;
			// Creation checks the Capacity once, at its end.
			if (_objCharacter.Created && _objCharacter.Options.EnforceCapacity && objArmor.CapacityRemaining < 0)
				enmRefusal = AdditionRefusal.CapacityReached;
			else if (!Pay(objArmor.TotalCost - intOriginalCost, objMod.TotalAvail, intMarkup, blnFree, LanguageManager.Instance.GetString("String_ExpensePurchaseArmorMod") + " " + objMod.DisplayNameShort,
				NuyenExpenseType.AddArmorMod, objMod))
				enmRefusal = AdditionRefusal.NotEnoughNuyen;
			if (enmRefusal != AdditionRefusal.None)
			{
				_objRemover.RemoveArmor(objMod.InternalId);
				return new EquipmentAddition<ArmorMod>(enmRefusal);
			}

			return Added(objMod, lstWeapons);
		}

		/// <summary>
		/// Add all pieces of a Cyberware or Bioware Suite. Its price is up to the caller.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="objSource">Whether it is a Cyberware or a Bioware Suite.</param>
		/// <param name="lstWeapons">Receives the Weapons the character got with the pieces.</param>
		public IReadOnlyList<Cyberware> AddSuite(string strName, Improvement.ImprovementSource objSource, List<Weapon> lstWeapons)
		{
			List<Cyberware> lstPieces = CreateSuite(strName, objSource, lstWeapons, true);
			_objCharacter.Cyberware.AddRange(lstPieces);
			_objCharacter.Weapons.AddRange(lstWeapons);
			return lstPieces;
		}

		/// <summary>
		/// The listed pieces of a Suite, without their bonuses and built-in parts. The character does not get them.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="objSource">Whether it is a Cyberware or a Bioware Suite.</param>
		public IReadOnlyList<Cyberware> PreviewSuite(string strName, Improvement.ImprovementSource objSource)
		{
			return CreateSuite(strName, objSource, new List<Weapon>(), false);
		}

		private List<Cyberware> CreateSuite(string strName, Improvement.ImprovementSource objSource, List<Weapon> lstWeapons, bool blnComplete)
		{
			string strType = objSource == Improvement.ImprovementSource.Bioware ? "bioware" : "cyberware";
			XmlNode objXmlSuite = CatalogLookup.Find(strType + ".xml", "suites/suite", strName);
			Grade objGrade = new Cyberware(_objCharacter).ConvertToCyberwareGrade(objXmlSuite["grade"].InnerText, objSource);
			return CreateSuitePieces(objXmlSuite, strType, objGrade, objSource, lstWeapons, blnComplete, null);
		}

		private List<Cyberware> CreateSuitePieces(XmlNode objXmlParent, string strType, Grade objGrade, Improvement.ImprovementSource objSource, List<Weapon> lstWeapons, bool blnComplete, Cyberware objParent)
		{
			List<Cyberware> lstPieces = new List<Cyberware>();
			foreach (XmlNode objXmlItem in objXmlParent.SelectNodes(strType + "s/" + strType))
			{
				XmlNode objXmlPiece = CatalogLookup.Find(strType + ".xml", strType + "s/" + strType, objXmlItem["name"].InnerText);
				int intRating = objXmlItem["rating"] == null ? 0 : Convert.ToInt32(objXmlItem["rating"].InnerText);
				string strForced = objXmlItem["name"].GetAttribute("select");

				Cyberware objPiece = new Cyberware(_objCharacter);
				objPiece.Create(objXmlPiece, _objCharacter, objGrade, objSource, intRating, lstWeapons, blnComplete, blnComplete, strForced);
				objPiece.KeepWithoutChoice();
				objPiece.Suite = true;
				objPiece.Parent = objParent;
				objPiece.Children.AddRange(CreateSuitePieces(objXmlItem, strType, objGrade, objSource, lstWeapons, blnComplete, objPiece));
				lstPieces.Add(objPiece);
			}
			return lstPieces;
		}

		private static bool IsCancelled(CatalogEntity objItem)
		{
			return objItem.InternalId == Guid.Empty.ToString();
		}

		private bool Pay(int intCost, string strAvail, int intMarkup, bool blnFree, string strReason, NuyenExpenseType enmType, CatalogEntity objItem)
		{
			return !_objCharacter.Created || blnFree
				|| NuyenPurchase.TryBook(_objCharacter, NuyenPurchase.Price(_objCharacter.Options, intCost, strAvail, intMarkup), strReason, enmType, objItem.InternalId);
		}

		private EquipmentAddition<T> Added<T>(T objItem, IReadOnlyList<Weapon> lstWeapons) where T : CatalogEntity
		{
			_objCharacter.Weapons.AddRange(lstWeapons);
			return new EquipmentAddition<T>(objItem, lstWeapons);
		}
	}
}
