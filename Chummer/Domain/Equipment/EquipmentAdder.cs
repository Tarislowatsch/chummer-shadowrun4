using System;
using System.Collections.Generic;
using System.Linq;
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

			EquipmentAddition<ArmorMod> objAddition = AddPart(objMod, objArmor.ArmorMods, () => objArmor.TotalCost, objMod.TotalAvail, intMarkup, blnFree,
				LanguageManager.Instance.GetString("String_ExpensePurchaseArmorMod") + " " + objMod.DisplayNameShort, NuyenExpenseType.AddArmorMod, () => objArmor.CapacityRemaining < 0,
				() => _objRemover.RemoveArmor(objMod.InternalId));
			if (objAddition.Refusal != AdditionRefusal.None)
				return objAddition;

			return Added(objMod, lstWeapons);
		}

		/// <summary>
		/// Add a Weapon.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<Weapon> AddWeapon(string strName, int intMarkup, bool blnFree)
		{
			return AddWeapon(NewWeapon(strName, false), _objCharacter.Weapons, intMarkup, blnFree);
		}

		/// <summary>
		/// Why a Vehicle Mod takes no Weapon, None if it does.
		/// </summary>
		public AdditionRefusal RefusalForWeapon(VehicleMod objMod)
		{
			return objMod.AllowWeapons ? AdditionRefusal.None : AdditionRefusal.NoWeaponMount;
		}

		/// <summary>
		/// Add a Weapon to a mod of a Vehicle.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<Weapon> AddVehicleWeapon(string strName, int intMarkup, bool blnFree, VehicleMod objMod)
		{
			AdditionRefusal enmRefusal = RefusalForWeapon(objMod);
			return enmRefusal == AdditionRefusal.None
				? AddWeapon(NewWeapon(strName, true), objMod.Weapons, intMarkup, blnFree)
				: new EquipmentAddition<Weapon>(enmRefusal);
		}

		/// <summary>
		/// Why a Weapon takes no Underbarrel Weapon, None if it does.
		/// </summary>
		/// <param name="blnOnVehicle">Whether a Vehicle carries the Weapon.</param>
		public AdditionRefusal RefusalForUnderbarrel(Weapon objHolder, bool blnOnVehicle)
		{
			return !blnOnVehicle && objHolder.IsCyberweapon ? AdditionRefusal.NoUnderbarrelOnCyberweapon : AdditionRefusal.None;
		}

		/// <summary>
		/// Add an Underbarrel Weapon to a Weapon.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		/// <param name="blnOnVehicle">Whether a Vehicle carries the Weapon.</param>
		public EquipmentAddition<Weapon> AddUnderbarrelWeapon(string strName, int intMarkup, bool blnFree, Weapon objHolder, bool blnOnVehicle)
		{
			AdditionRefusal enmRefusal = RefusalForUnderbarrel(objHolder, blnOnVehicle);
			if (enmRefusal != AdditionRefusal.None)
				return new EquipmentAddition<Weapon>(enmRefusal);

			Weapon objWeapon = NewWeapon(strName, blnOnVehicle);
			objWeapon.IsUnderbarrelWeapon = true;
			return AddWeapon(objWeapon, objHolder.UnderbarrelWeapons, intMarkup, blnFree);
		}

		private Weapon NewWeapon(string strName, bool blnOnVehicle)
		{
			Weapon objWeapon = new Weapon(_objCharacter);
			objWeapon.Create(CatalogLookup.Find("weapons.xml", "weapons/weapon", strName));
			objWeapon.VehicleMounted = blnOnVehicle;
			return objWeapon;
		}

		private EquipmentAddition<Weapon> AddWeapon(Weapon objWeapon, List<Weapon> lstWeapons, int intMarkup, bool blnFree)
		{
			string strReason = objWeapon.VehicleMounted
				? LanguageManager.Instance.GetString("String_ExpensePurchaseVehicleWeapon")
				: LanguageManager.Instance.GetString("String_ExpensePurchaseWeapon");
			if (!Pay(objWeapon.TotalCost, objWeapon.TotalAvail, intMarkup, blnFree, strReason + " " + objWeapon.DisplayNameShort,
				objWeapon.VehicleMounted ? NuyenExpenseType.AddVehicleWeapon : NuyenExpenseType.AddWeapon, objWeapon))
				return new EquipmentAddition<Weapon>(AdditionRefusal.NotEnoughNuyen);

			lstWeapons.Add(objWeapon);
			return new EquipmentAddition<Weapon>(objWeapon);
		}

		/// <summary>
		/// Why a Weapon takes no Accessory, None if it does.
		/// </summary>
		/// <param name="blnOnVehicle">Whether a Vehicle carries the Weapon.</param>
		public AdditionRefusal RefusalForAccessory(Weapon objHolder, bool blnOnVehicle)
		{
			if (!blnOnVehicle && objHolder.IsCyberweapon)
				return AdditionRefusal.NoAccessoryOnCyberweapon;
			return Convert.ToBoolean(DataOf(objHolder)?["allowaccessory"].InnerText) ? AdditionRefusal.None : AdditionRefusal.WeaponTakesNoAccessory;
		}

		/// <summary>
		/// The mounts of a Weapon an Accessory can go on.
		/// </summary>
		/// <remarks>Only a Weapon on a Vehicle leaves out the used ones.</remarks>
		/// <param name="blnOnVehicle">Whether a Vehicle carries the Weapon.</param>
		public IEnumerable<string> AccessoryMounts(Weapon objHolder, bool blnOnVehicle)
		{
			return DataOf(objHolder).SelectNodes("accessorymounts/mount").Cast<XmlNode>().Select(objMount => objMount.InnerText)
				.Where(strMount => !blnOnVehicle || objHolder.WeaponAccessories.All(objAccessory => objAccessory.Mount != strMount));
		}

		/// <summary>
		/// Add an Accessory to a Weapon.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="strMount">Mount it takes up.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		/// <param name="blnOnVehicle">Whether a Vehicle carries the Weapon.</param>
		public EquipmentAddition<WeaponAccessory> AddWeaponAccessory(string strName, string strMount, int intMarkup, bool blnFree, Weapon objHolder, bool blnOnVehicle)
		{
			AdditionRefusal enmRefusal = RefusalForAccessory(objHolder, blnOnVehicle);
			if (enmRefusal != AdditionRefusal.None)
				return new EquipmentAddition<WeaponAccessory>(enmRefusal);

			WeaponAccessory objAccessory = new WeaponAccessory(_objCharacter);
			objAccessory.Create(CatalogLookup.Find("weapons.xml", "accessories/accessory", strName), strMount);
			objAccessory.Parent = objHolder;

			string strReason = blnOnVehicle
				? LanguageManager.Instance.GetString("String_ExpensePurchaseVehicleWeaponAccessory")
				: LanguageManager.Instance.GetString("String_ExpensePurchaseWeaponAccessory");
			return AddPart(objAccessory, objHolder.WeaponAccessories, () => objHolder.TotalCost, objAccessory.TotalAvail, intMarkup, blnFree, strReason + " " + objAccessory.DisplayNameShort,
				blnOnVehicle ? NuyenExpenseType.AddVehicleWeaponAccessory : NuyenExpenseType.AddWeaponAccessory);
		}

		/// <summary>
		/// Why a Weapon takes no Mod, None if it does.
		/// </summary>
		public AdditionRefusal RefusalForMod(Weapon objHolder)
		{
			XmlNode objXmlWeapon = DataOf(objHolder);
			return objXmlWeapon == null || objXmlWeapon["allowmod"]?.InnerText == "false" ? AdditionRefusal.WeaponTakesNoMod : AdditionRefusal.None;
		}

		/// <summary>
		/// Add a Mod to a Weapon.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intRating">Rating, 0 if it has none.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		/// <param name="blnOnVehicle">Whether a Vehicle carries the Weapon.</param>
		public EquipmentAddition<WeaponMod> AddWeaponMod(string strName, int intRating, int intMarkup, bool blnFree, Weapon objHolder, bool blnOnVehicle)
		{
			AdditionRefusal enmRefusal = RefusalForMod(objHolder);
			if (enmRefusal != AdditionRefusal.None)
				return new EquipmentAddition<WeaponMod>(enmRefusal);

			WeaponMod objMod = new WeaponMod(_objCharacter);
			objMod.Create(CatalogLookup.Find("weapons.xml", "mods/mod", strName));
			objMod.Rating = intRating;
			objMod.Parent = objHolder;
			if (EnforcesCapacity && objHolder.SlotsRemaining < objMod.Slots)
				return new EquipmentAddition<WeaponMod>(AdditionRefusal.CapacityReached);

			string strReason = blnOnVehicle
				? LanguageManager.Instance.GetString("String_ExpensePurchaseVehicleWeaponMod")
				: LanguageManager.Instance.GetString("String_ExpensePurchaseWeaponMod");
			return AddPart(objMod, objHolder.WeaponMods, () => objHolder.TotalCost, objMod.TotalAvail, intMarkup, blnFree, strReason + " " + objMod.DisplayNameShort,
				blnOnVehicle ? NuyenExpenseType.AddVehicleWeaponMod : NuyenExpenseType.AddWeaponMod);
		}

		// - a part can change the price of the others: the character pays what the holder costs more
		// - a part can add room as well: whether the holder is overfull shows only with the part in it
		// - a part that brought bonuses needs its own way back
		private EquipmentAddition<T> AddPart<T>(T objPart, List<T> lstParts, Func<int> funcHolderCost, string strAvail, int intMarkup, bool blnFree, string strReason, NuyenExpenseType enmType, Func<bool> funcIsOverfull = null, Action actTakeBack = null) where T : CatalogEntity
		{
			int intOriginalCost = funcHolderCost();
			lstParts.Add(objPart);
			AdditionRefusal enmRefusal = AdditionRefusal.None;
			if (EnforcesCapacity && funcIsOverfull != null && funcIsOverfull())
				enmRefusal = AdditionRefusal.CapacityReached;
			else if (!Pay(funcHolderCost() - intOriginalCost, strAvail, intMarkup, blnFree, strReason, enmType, objPart, (objPart as Gear)?.Quantity ?? 0))
				enmRefusal = AdditionRefusal.NotEnoughNuyen;
			if (enmRefusal == AdditionRefusal.None)
				return new EquipmentAddition<T>(objPart);

			if (actTakeBack == null)
				lstParts.Remove(objPart);
			else
				actTakeBack();
			return new EquipmentAddition<T>(enmRefusal);
		}

		private static XmlNode DataOf(Weapon objWeapon)
		{
			return CatalogLookup.Find("weapons.xml", "weapons/weapon", objWeapon.Name);
		}

		/// <summary>
		/// Add a new Vehicle.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<Vehicle> AddVehicle(string strName, int intMarkup, bool blnFree)
		{
			return AddVehicle(NewVehicle(strName), intMarkup, blnFree);
		}

		/// <summary>
		/// Add a used Vehicle.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="strAvail">Its Availability, as the data writes it.</param>
		/// <param name="intCost">Its price before the markup.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<Vehicle> AddUsedVehicle(string strName, string strAvail, int intCost, int intMarkup, bool blnFree)
		{
			Vehicle objVehicle = NewVehicle(strName);
			objVehicle.Avail = strAvail;
			objVehicle.Cost = intCost.ToString();
			return AddVehicle(objVehicle, intMarkup, blnFree);
		}

		private Vehicle NewVehicle(string strName)
		{
			Vehicle objVehicle = new Vehicle(_objCharacter);
			objVehicle.Create(CatalogLookup.Find("vehicles.xml", "vehicles/vehicle", strName));
			return objVehicle;
		}

		private EquipmentAddition<Vehicle> AddVehicle(Vehicle objVehicle, int intMarkup, bool blnFree)
		{
			if (!Pay(objVehicle.TotalCost, objVehicle.CalculatedAvail, intMarkup, blnFree, LanguageManager.Instance.GetString("String_ExpensePurchaseVehicle") + " " + objVehicle.DisplayNameShort,
				NuyenExpenseType.AddVehicle, objVehicle))
				return new EquipmentAddition<Vehicle>(AdditionRefusal.NotEnoughNuyen);

			_objCharacter.Vehicles.Add(objVehicle);
			return new EquipmentAddition<Vehicle>(objVehicle);
		}

		/// <summary>
		/// Add a mod to a Vehicle.
		/// </summary>
		/// <param name="strName">Name in the data.</param>
		/// <param name="intRating">Wanted Rating, 0 if it has none. Armor stops at what the Vehicle can hold.</param>
		/// <param name="intMarkup">Markup in percent.</param>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<VehicleMod> AddVehicleMod(string strName, int intRating, int intMarkup, bool blnFree, Vehicle objVehicle)
		{
			VehicleMod objMod = NewVehicleMod(strName, intRating);
			if (objMod.Name.StartsWith("Armor"))
				objMod.Rating = Math.Min(objMod.Rating, objVehicle.MaxArmor);
			if (objMod.Bonus?["selecttext"] != null)
			{
				if (!SelectionPrompt.Default.TryPickText(LanguageManager.Instance.GetString("String_Improvement_SelectText").Replace("{0}", objMod.DisplayNameShort), "", out string strText))
					return new EquipmentAddition<VehicleMod>(AdditionRefusal.ChoiceCancelled);
				objMod.Extra = strText;
			}

			EquipmentAddition<VehicleMod> objAddition = AddPart(objMod, objVehicle.Mods, () => objVehicle.TotalCost, objMod.TotalAvail, intMarkup, blnFree,
				LanguageManager.Instance.GetString("String_ExpensePurchaseVehicleMod") + " " + objMod.DisplayNameShort, NuyenExpenseType.AddVehicleMod, () => objVehicle.Slots < objVehicle.SlotsUsed);
			if (objAddition.Refusal != AdditionRefusal.None)
				return objAddition;

			if (objMod.Bonus?["improvesensor"] != null)
				objAddition.ChangedSensor = VehicleSensor.Improve(objVehicle, _objCharacter);
			return objAddition;
		}

		private VehicleMod NewVehicleMod(string strName, int intRating)
		{
			VehicleMod objMod = new VehicleMod(_objCharacter);
			objMod.Create(CatalogLookup.Find("vehicles.xml", "mods/mod", strName), intRating);
			return objMod;
		}

		/// <summary>
		/// Whether a mod of a Vehicle stands for its age, so that only a retrofit takes it away.
		/// </summary>
		public bool NeedsRetrofit(VehicleMod objMod)
		{
			return objMod.Name == "Obsolete" || (objMod.Name == "Obsolescent" && _objCharacter.Options.AllowObsolescentUpgrade);
		}

		/// <summary>
		/// Replace the mod that stands for the age of a Vehicle. After creation the character pays, without an undo.
		/// </summary>
		/// <param name="intPercent">Price in percent of the Vehicle's.</param>
		public EquipmentAddition<VehicleMod> Retrofit(VehicleMod objMod, Vehicle objVehicle, int intPercent)
		{
			int intCost = Convert.ToInt32(Convert.ToInt32(objVehicle.Cost) * (intPercent / 100.0));
			if (_objCharacter.Created && !NuyenPurchase.TryBook(_objCharacter, intCost, LanguageManager.Instance.GetString("String_ExpenseVehicleRetrofit").Replace("{0}", objVehicle.DisplayName), null))
				return new EquipmentAddition<VehicleMod>(AdditionRefusal.NotEnoughNuyen);

			VehicleMod objRetrofit = NewVehicleMod("Retrofit", 0);
			objRetrofit.Cost = intCost.ToString();
			objVehicle.Mods.Add(objRetrofit);
			_objRemover.RemoveVehicle(objMod.InternalId);
			return new EquipmentAddition<VehicleMod>(objRetrofit);
		}

		/// <summary>
		/// Why a piece of Cyberware takes no further plugin, None if it does.
		/// </summary>
		public AdditionRefusal RefusalForPlugin(Cyberware objHolder)
		{
			return EnforcesCapacity && objHolder.GrantsCapacity && objHolder.CapacityRemaining < 0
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

		/// <summary>
		/// Why nothing can be added to a holder of Gear, None if it can.
		/// </summary>
		public AdditionRefusal RefusalForGear(GearHolder objHolder)
		{
			if (objHolder.Refusal != AdditionRefusal.None)
				return objHolder.Refusal;
			Gear objParent = objHolder.Parent;
			return EnforcesCapacity && objHolder.IsOnPerson && objParent != null && objParent.GrantsCapacity && objParent.CapacityRemaining < 0
				? AdditionRefusal.CapacityReached : AdditionRefusal.None;
		}

		/// <summary>
		/// Add Gear. In or on a Vehicle, the character gets no bonus and no Weapon from it.
		/// </summary>
		public EquipmentAddition<Gear> AddGear(GearOrder objOrder, GearHolder objHolder)
		{
			AdditionRefusal enmRefusal = RefusalForGear(objHolder);
			if (enmRefusal != AdditionRefusal.None)
				return new EquipmentAddition<Gear>(enmRefusal);

			List<Weapon> lstWeapons = new List<Weapon>();
			Gear objGear = CreateGear(objOrder, objHolder, lstWeapons);
			if (IsCancelled(objGear))
				return new EquipmentAddition<Gear>(AdditionRefusal.ChoiceCancelled);

			Gear objStack = StackFor(objGear, objOrder, objHolder);
			if (objStack != null)
				return JoinStack(objGear, objStack, objOrder, objHolder, lstWeapons);

			if (!_objCharacter.Created && objHolder.Place == GearPlace.Carried && objGear is Commlink objCommlink && objGear.Category == "Commlink")
				objCommlink.IsActive = new CommonFunctions(_objCharacter).FindCharacterCommlinks(_objCharacter.Gear).Count == 0;
			EquipmentAddition<Gear> objAddition = AddGear(objGear, objHolder, objOrder.Markup, objOrder.Free);
			return objAddition.Refusal != AdditionRefusal.None || objHolder.IsOnVehicle || (objHolder.Parent != null && !objHolder.IsOnPerson) ? objAddition : Added(objGear, lstWeapons);
		}

		/// <summary>
		/// Add a Nexus that the user has put together.
		/// </summary>
		/// <param name="blnFree">Whether the character gets it without paying.</param>
		public EquipmentAddition<Gear> AddNexus(Gear objNexus, bool blnFree, GearHolder objHolder)
		{
			foreach (Gear objModule in objNexus.Children)
				objModule.Parent = objNexus;
			return AddGear(objNexus, objHolder, 0, blnFree);
		}

		private EquipmentAddition<Gear> AddGear(Gear objGear, GearHolder objHolder, int intMarkup, bool blnFree)
		{
			Gear objParent = objHolder.Parent;
			objGear.Parent = objParent;
			bool blnFits = objHolder.Place != GearPlace.Carried || objParent == null || objParent.CapacityRemaining >= objGear.PluginCapacity;
			return AddPart(objGear, objHolder.Gear, () => objHolder.Gear.Contains(objGear) ? objGear.TotalCost * (objParent?.Quantity ?? 1) : 0, objGear.TotalAvail(), intMarkup, blnFree,
				objHolder.ExpenseReason + " " + objGear.DisplayNameShort, objHolder.ExpenseType,
				() => !blnFits || objHolder.Armor?.CapacityRemaining < 0,
				() => _objRemover.RemoveGear(objGear, objHolder.Gear));
		}

		private Gear CreateGear(GearOrder objOrder, GearHolder objHolder, List<Weapon> lstWeapons)
		{
			Gear objGear = Gear.CreateByCategory(CatalogLookup.Find("gear.xml", "gears/gear", objOrder.Name, objOrder.Category), _objCharacter, objOrder.Rating, lstWeapons,
				objOrder.ForcedValue, objOrder.Hacked, objOrder.Inherent, !objHolder.IsOnVehicle, true, objOrder.Aerodynamic);
			if (IsCancelled(objGear))
				return objGear;

			objGear.Quantity = objOrder.Quantity;
			objGear.ApplyPurchaseDiscounts(objOrder.DoItYourself, objOrder.Hacked);
			// - after creation, Gear on the person keeps its value for a sale
			// - the price of a Vehicle includes its Sensors
			if ((objOrder.Free && !(_objCharacter.Created && objHolder.IsOnPerson))
				|| (objHolder.Place == GearPlace.Vehicle && objHolder.Parent == null && objGear.Category == "Sensors"))
				objGear.MakeFree();
			return objGear;
		}

		// Ammunition for a Weapon is the character's own, even if it is bought for an Armor.
		private Gear StackFor(Gear objGear, GearOrder objOrder, GearHolder objHolder)
		{
			switch (objHolder.Place)
			{
				case GearPlace.Carried:
					if (!objOrder.Stack)
						return null;
					return (objOrder.MoreOf == null ? null : objGear.FindStack(new[] { objOrder.MoreOf }))
						?? (objHolder.Parent == null ? objGear.FindStack(objHolder.Gear) : null);
				case GearPlace.Armor:
					return objGear.Category == "Ammunition" ? objGear.FindStack(_objCharacter.Gear) : null;
				case GearPlace.Vehicle:
					return objHolder.Parent == null && objGear.Category == "Ammunition" ? objGear.FindStack(objHolder.Gear) : null;
				default:
					return null;
			}
		}

		// The stack has its own bonuses and Weapons: those of the new Gear would stay behind without it.
		private EquipmentAddition<Gear> JoinStack(Gear objGear, Gear objStack, GearOrder objOrder, GearHolder objHolder, List<Weapon> lstWeapons)
		{
			objGear.Parent = objStack.Parent;
			_objRemover.RemoveGear(objGear, objHolder.Gear);
			int intCost = (objGear.TotalCost + objStack.Children.Sum(objPlugin => objPlugin.TotalCost) * objGear.Quantity) * (objStack.Parent?.Quantity ?? 1);
			// The undo of Armor Gear would not find it.
			NuyenExpenseType enmType = objHolder.Place == GearPlace.Armor ? NuyenExpenseType.AddGear : objHolder.ExpenseType;
			if (!Pay(intCost, objGear.TotalAvail(), objOrder.Markup, objOrder.Free, objHolder.ExpenseReason + " " + objGear.DisplayNameShort, enmType, objStack, objGear.Quantity))
				return new EquipmentAddition<Gear>(AdditionRefusal.NotEnoughNuyen);

			objStack.Quantity += objGear.Quantity;
			if (objHolder.Place != GearPlace.Armor)
				lstWeapons.Clear();
			_objCharacter.Weapons.AddRange(lstWeapons);
			return new EquipmentAddition<Gear>(objStack, lstWeapons) { JoinedStack = true };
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

		private bool Pay(int intCost, string strAvail, int intMarkup, bool blnFree, string strReason, NuyenExpenseType enmType, CatalogEntity objItem, int intQuantity = 0)
		{
			return !_objCharacter.Created || blnFree
				|| NuyenPurchase.TryBook(_objCharacter, NuyenPurchase.Price(_objCharacter.Options, intCost, strAvail, intMarkup), strReason, enmType, objItem.InternalId, intQuantity);
		}

		private EquipmentAddition<T> Added<T>(T objItem, IReadOnlyList<Weapon> lstWeapons) where T : CatalogEntity
		{
			_objCharacter.Weapons.AddRange(lstWeapons);
			return new EquipmentAddition<T>(objItem, lstWeapons);
		}
	}
}
