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
			if (EnforcesCapacity && objArmor.CapacityRemaining < 0)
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
		/// Why a piece of Cyberware takes no further plugin, None if it does.
		/// </summary>
		public AdditionRefusal RefusalForPlugin(Cyberware objHolder)
		{
			// Brackets: it takes up Capacity itself.
			return EnforcesCapacity && !objHolder.Capacity.Contains("[") && objHolder.CapacityRemaining < 0
				? AdditionRefusal.CapacityReached : AdditionRefusal.None;
		}

		/// <summary>
		/// Add a piece of Cyberware or Bioware.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="objSource">Whether it is Cyberware or Bioware.</param>
		/// <param name="intRating">Rating, 0 if it has none.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		/// <param name="blnTransgenic">Whether it counts as Transgenics, whatever the data says.</param>
		/// <param name="intESSDiscount">Essence discount in percent, ignored unless the options allow it.</param>
		/// <param name="objHolder">Cyberware it is a plugin of, null if it is none.</param>
		public EquipmentAddition<Cyberware> AddCyberware(string strName, Improvement.ImprovementSource objSource, Grade objGrade, int intRating, bool blnFree, bool blnTransgenic, int intESSDiscount, Cyberware objHolder)
		{
			AdditionRefusal enmRefusal = objHolder == null ? AdditionRefusal.None : RefusalForPlugin(objHolder);
			if (enmRefusal != AdditionRefusal.None)
				return new EquipmentAddition<Cyberware>(enmRefusal);

			List<Weapon> lstWeapons = new List<Weapon>();
			Cyberware objCyberware = CreateCyberware(strName, objSource, objGrade, intRating, lstWeapons);
			if (IsCancelled(objCyberware))
				return new EquipmentAddition<Cyberware>(AdditionRefusal.ChoiceCancelled);

			if (blnTransgenic)
				objCyberware.Category = "Genetech: Transgenics";
			if (_objCharacter.Options.AllowCyberwareESSDiscounts)
				objCyberware.ESSDiscount = intESSDiscount;
			// After creation it keeps its value for a sale.
			if (blnFree && !_objCharacter.Created)
				objCyberware.Cost = "0";

			string strReason = objSource == Improvement.ImprovementSource.Bioware
				? LanguageManager.Instance.GetString("String_ExpensePurchaseBioware")
				: LanguageManager.Instance.GetString("String_ExpensePurchaseCyberware");
			if (!Pay(objCyberware, blnFree, strReason, NuyenExpenseType.AddCyberware))
			{
				_objRemover.RemoveBonuses(objCyberware);
				return new EquipmentAddition<Cyberware>(AdditionRefusal.NotEnoughNuyen);
			}

			objCyberware.Parent = objHolder;
			(objHolder == null ? _objCharacter.Cyberware : objHolder.Children).Add(objCyberware);
			return Added(objCyberware, lstWeapons);
		}

		/// <summary>
		/// Add a piece of Cyberware to a mod of a Vehicle. The character gets no bonus from it.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intRating">Rating, 0 if it has none.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		/// <param name="objVehicle">Vehicle that has the mod. It gets the Weapons.</param>
		public EquipmentAddition<Cyberware> AddVehicleCyberware(string strName, Grade objGrade, int intRating, bool blnFree, VehicleMod objMod, Vehicle objVehicle)
		{
			List<Weapon> lstWeapons = new List<Weapon>();
			Cyberware objCyberware = CreateCyberware(strName, Improvement.ImprovementSource.Cyberware, objGrade, intRating, lstWeapons, false);
			if (blnFree)
				objCyberware.Cost = "0";
			if (!Pay(objCyberware, blnFree, LanguageManager.Instance.GetString("String_ExpensePurchaseVehicleCyberware"), NuyenExpenseType.AddVehicleModCyberware))
				return new EquipmentAddition<Cyberware>(AdditionRefusal.NotEnoughNuyen);

			objMod.Cyberware.Add(objCyberware);
			foreach (Weapon objWeapon in lstWeapons)
				objWeapon.VehicleMounted = true;
			objVehicle.Weapons.AddRange(lstWeapons);
			return new EquipmentAddition<Cyberware>(objCyberware, lstWeapons);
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
			string strType = DataTag(objSource);
			XmlNode objXmlSuite = CatalogLookup.Find(strType + ".xml", "suites/suite", strName);
			Grade objGrade = new Cyberware(_objCharacter).ConvertToCyberwareGrade(objXmlSuite["grade"].InnerText, objSource);
			return CreateSuitePieces(objXmlSuite, strType, objGrade, objSource, lstWeapons, blnComplete, null);
		}

		private List<Cyberware> CreateSuitePieces(XmlNode objXmlParent, string strType, Grade objGrade, Improvement.ImprovementSource objSource, List<Weapon> lstWeapons, bool blnComplete, Cyberware objParent)
		{
			List<Cyberware> lstPieces = new List<Cyberware>();
			foreach (XmlNode objXmlItem in objXmlParent.SelectNodes(strType + "s/" + strType))
			{
				int intRating = objXmlItem["rating"] == null ? 0 : Convert.ToInt32(objXmlItem["rating"].InnerText);
				string strForced = objXmlItem["name"].GetAttribute("select");

				Cyberware objPiece = CreateCyberware(objXmlItem["name"].InnerText, objSource, objGrade, intRating, lstWeapons, blnComplete, blnComplete, strForced);
				objPiece.KeepWithoutChoice();
				objPiece.Suite = true;
				objPiece.Parent = objParent;
				objPiece.Children.AddRange(CreateSuitePieces(objXmlItem, strType, objGrade, objSource, lstWeapons, blnComplete, objPiece));
				lstPieces.Add(objPiece);
			}
			return lstPieces;
		}

		private Cyberware CreateCyberware(string strName, Improvement.ImprovementSource objSource, Grade objGrade, int intRating, List<Weapon> lstWeapons, bool blnBonuses = true, bool blnParts = true, string strForced = "")
		{
			string strType = DataTag(objSource);
			Cyberware objCyberware = new Cyberware(_objCharacter);
			objCyberware.Create(CatalogLookup.Find(strType + ".xml", strType + "s/" + strType, strName), _objCharacter, objGrade, objSource, intRating, lstWeapons, blnBonuses, blnParts, strForced);
			return objCyberware;
		}

		private static string DataTag(Improvement.ImprovementSource objSource)
		{
			return objSource == Improvement.ImprovementSource.Bioware ? "bioware" : "cyberware";
		}

		// Creation checks the Capacity once, at its end.
		private bool EnforcesCapacity
		{
			get
			{
				return _objCharacter.Created && _objCharacter.Options.EnforceCapacity;
			}
		}

		private static bool IsCancelled(CatalogEntity objItem)
		{
			return objItem.InternalId == Guid.Empty.ToString();
		}

		private bool Pay(Cyberware objCyberware, bool blnFree, string strReason, NuyenExpenseType enmType)
		{
			return Pay(objCyberware.TotalCost, objCyberware.TotalAvail, 0, blnFree, strReason + " " + objCyberware.DisplayNameShort, enmType, objCyberware);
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
