using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using Microsoft.Win32;

namespace Chummer
{
	public class CommonFunctions
	{
		#region Constructor and Instance
		private Character _objCharacter;

		public CommonFunctions(Character objCharacter)
		{
			_objCharacter = objCharacter;
		}

		CommonFunctions()
		{
		}
		#endregion

		#region Find Functions
		/// <summary>
		/// Locate a piece of Gear.
		/// </summary>
		/// <param name="strGuid">InternalId of the Gear to find.</param>
		/// <param name="lstGear">List of Gear to search.</param>
		public Gear FindGear(string strGuid, List<Gear> lstGear)
		{
			Gear objReturn = new Gear(_objCharacter);
			foreach (Gear objGear in lstGear)
			{
				if (objGear.InternalId == strGuid)
					objReturn = objGear;
				else
				{
					if (objGear.Children.Count > 0)
						objReturn = FindGear(strGuid, objGear.Children);
				}

				if (objReturn != null)
				{
					if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
						return objReturn;
				}
			}

			objReturn = null;
			return objReturn;
		}

		/// <summary>
		/// Locate a piece of Gear by matching on its Weapon ID.
		/// </summary>
		/// <param name="strGuid">InternalId of the Weapon to find.</param>
		/// <param name="lstGear">List of Gear to search.</param>
		public Gear FindGearByWeaponID(string strGuid, List<Gear> lstGear)
		{
			Gear objReturn = new Gear(_objCharacter);
			foreach (Gear objGear in lstGear)
			{
				if (objGear.WeaponID == strGuid)
					objReturn = objGear;
				else
				{
					if (objGear.Children.Count > 0)
						objReturn = FindGearByWeaponID(strGuid, objGear.Children);
				}

				if (objReturn != null)
				{
					if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
						return objReturn;
				}
			}

			objReturn = null;
			return objReturn;
		}

		/// <summary>
		/// Locate a piece of Gear within the character's Vehicles.
		/// </summary>
		/// <param name="strGuid">InternalId of the Gear to find.</param>
		/// <param name="lstVehicles">List of Vehicles to search.</param>
		/// <param name="objFoundVehicle">Vehicle that the Gear was found in.</param>
		public Gear FindVehicleGear(string strGuid, List<Vehicle> lstVehicles, out Vehicle objFoundVehicle)
		{
			Gear objReturn = new Gear(_objCharacter);
			foreach (Vehicle objVehicle in lstVehicles)
			{
				objReturn = FindGear(strGuid, objVehicle.Gear);

				if (objReturn != null)
				{
					if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
					{
						objFoundVehicle = objVehicle;
						return objReturn;
					}
				}

				// Look for any Gear that might be attached to this Vehicle through Weapon Accessories or Cyberware.
				WeaponAccessory objAccessory;
				objReturn = FindWeaponGear(strGuid, WeaponsOf(objVehicle), out objAccessory);
				if (objAccessory != null)
				{
					objFoundVehicle = objVehicle;
					return objReturn;
				}

				foreach (VehicleMod objMod in objVehicle.Mods)
				{
					// Cyberware.
					Cyberware objCyberware = new Cyberware(_objCharacter);
					objReturn = FindCyberwareGear(strGuid, objMod.Cyberware, out objCyberware);

					if (objReturn != null)
					{
						if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
						{
							objFoundVehicle = objVehicle;
							return objReturn;
						}
					}
				}
			}

			objFoundVehicle = null;
			objReturn = null;
			return objReturn;
		}

		/// <summary>
		/// Weapons that Gear or Cyberware brought into a Vehicle, and those mounted on its mods.
		/// </summary>
		internal static List<Weapon> WeaponsOf(Vehicle objVehicle)
		{
			return objVehicle.Weapons.Concat(objVehicle.Mods.SelectMany(objMod => objMod.Weapons)).ToList();
		}

		/// <summary>
		/// Locate a Vehicle within the character's Vehicles.
		/// </summary>
		/// <param name="strGuid">InternalId of the Vehicle to Find.</param>
		/// <param name="lstArmors">List of Vehicles to search.</param>
		public Vehicle FindVehicle(string strGuid, List<Vehicle> lstVehicles)
		{
			foreach (Vehicle objVehicle in lstVehicles)
			{
				if (objVehicle.InternalId == strGuid)
					return objVehicle;
			}

			return null;
		}

		/// <summary>
		/// Locate a VehicleMod within the character's Vehicles.
		/// </summary>
		/// <param name="strGuid">InternalId of the VehicleMod to find.</param>
		/// <param name="lstArmors">List of Vehicles to search.</param>
		/// <param name="objFoundArmor">Vehicle that the VehicleMod was found in.</param>
		public VehicleMod FindVehicleMod(string strGuid, List<Vehicle> lstVehicles, out Vehicle objFoundVehicle)
		{
			foreach (Vehicle objVehicle in lstVehicles)
			{
				foreach (VehicleMod objMod in objVehicle.Mods)
				{
					if (objMod.InternalId == strGuid)
					{
						objFoundVehicle = objVehicle;
						return objMod;
					}
				}
			}

			objFoundVehicle = null;
			return null;
		}

		/// <summary>
		/// Locate a Weapon within the character's Vehicles.
		/// </summary>
		/// <param name="strGuid">InteralId of the Weapon to find.</param>
		/// <param name="lstVehicles">List of Vehicles to search.</param>
		/// <param name="objFoundVehicle">Vehicle that the Weapon was found in.</param>
		public Weapon FindVehicleWeapon(string strGuid, List<Vehicle> lstVehicles, out Vehicle objFoundVehicle)
		{
			Weapon objReturn = new Weapon(_objCharacter);
			foreach (Vehicle objVehicle in lstVehicles)
			{
				objReturn = FindWeapon(strGuid, objVehicle.Weapons);
				if (objReturn != null)
				{
					objFoundVehicle = objVehicle;
					return objReturn;
				}

				foreach (VehicleMod objMod in objVehicle.Mods)
				{
					objReturn = FindWeapon(strGuid, objMod.Weapons);
					if (objReturn != null)
					{
						objFoundVehicle = objVehicle;
						return objReturn;
					}
				}
			}

			objFoundVehicle = null;
			return null;
		}

		/// <summary>
		/// Locate a Weapon Accessory within the character's Vehicles.
		/// </summary>
		/// <param name="strGuid">InternalId of the Weapon Accessory to find.</param>
		/// <param name="lstVehicles">List of Vehicles to search.</param>
		public WeaponAccessory FindVehicleWeaponAccessory(string strGuid, List<Vehicle> lstVehicles)
		{
			WeaponAccessory objReturn = new WeaponAccessory(_objCharacter);
			foreach (Vehicle objVehicle in lstVehicles)
			{
				objReturn = FindWeaponAccessory(strGuid, objVehicle.Weapons);
				if (objReturn != null)
					return objReturn;

				foreach (VehicleMod objMod in objVehicle.Mods)
				{
					objReturn = FindWeaponAccessory(strGuid, objMod.Weapons);
					if (objReturn != null)
						return objReturn;
				}
			}

			return null;
		}

		/// <summary>
		/// Locate a Weapon Mod within the character's Vehicles.
		/// </summary>
		/// <param name="strGuid">InternalId of the Weapon Accessory to find.</param>
		/// <param name="lstVehicles">List of Vehicles to search.</param>
		public WeaponMod FindVehicleWeaponMod(string strGuid, List<Vehicle> lstVehicles)
		{
			WeaponMod objReturn = new WeaponMod(_objCharacter);
			foreach (Vehicle objVehicle in lstVehicles)
			{
				objReturn = FindWeaponMod(strGuid, objVehicle.Weapons);
				if (objReturn != null)
					return objReturn;

				foreach (VehicleMod objMod in objVehicle.Mods)
				{
					objReturn = FindWeaponMod(strGuid, objMod.Weapons);
					if (objReturn != null)
						return objReturn;
				}
			}

			return null;
		}

		/// <summary>
		/// Locate a piece of Cyberware within the character's Vehicles.
		/// </summary>
		/// <param name="strGuid">InternalId of the Cyberware to find.</param>
		/// <param name="lstVehicles">List of Vehicles to search.</param>
		public Cyberware FindVehicleCyberware(string strGuid, List<Vehicle> lstVehicles)
		{
			Cyberware objReturn = new Cyberware(_objCharacter);
			foreach (Vehicle objVehicle in lstVehicles)
			{
				foreach (VehicleMod objMod in objVehicle.Mods)
				{
					objReturn = FindCyberware(strGuid, objMod.Cyberware);
					if (objReturn != null)
						return objReturn;
				}
			}

			return null;
		}

		/// <summary>
		/// Locate a piece of Gear within the character's Armors.
		/// </summary>
		/// <param name="strGuid">InternalId of the Gear to find.</param>
		/// <param name="lstArmors">List of Armors to search.</param>
		/// <param name="objFoundArmor">Armor that the Gear was found in.</param>
		public Gear FindArmorGear(string strGuid, List<Armor> lstArmors, out Armor objFoundArmor)
		{
			foreach (Armor objArmor in lstArmors)
			{
				Gear objReturn = FindGear(strGuid, objArmor.Gear);

				if (objReturn != null)
				{
					if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
					{
						objFoundArmor = objArmor;
						return objReturn;
					}
				}
			}

			objFoundArmor = null;
			return null;
		}

		/// <summary>
		/// Locate a piece of Armor within the character's Armors.
		/// </summary>
		/// <param name="strGuid">InternalId of the Armor to Find.</param>
		/// <param name="lstArmors">List of Armors to search.</param>
		public Armor FindArmor(string strGuid, List<Armor> lstArmors)
		{
			foreach (Armor objArmor in lstArmors)
			{
				if (objArmor.InternalId == strGuid)
					return objArmor;
			}

			return null;
		}

		/// <summary>
		/// Locate an Armor Mod within the character's Armors.
		/// </summary>
		/// <param name="strGuid">InternalId of the ArmorMod to Find.</param>
		/// <param name="lstArmors">List of Armors to search.</param>
		public ArmorMod FindArmorMod(string strGuid, List<Armor> lstArmors)
		{
			foreach (Armor objArmor in lstArmors)
			{
				foreach (ArmorMod objMod in objArmor.ArmorMods)
				{
					if (objMod.InternalId == strGuid)
						return objMod;
				}
			}

			return null;
		}

		/// <summary>
		/// Locate a piece of Gear within the character's Cyberware.
		/// </summary>
		/// <param name="strGuid">InternalId of the Gear to find.</param>
		/// <param name="lstCyberware">List of Cyberware to search.</param>
		/// <param name="objFoundCyberware">Cyberware that the Gear was found in.</param>
		public Gear FindCyberwareGear(string strGuid, List<Cyberware> lstCyberware, out Cyberware objFoundCyberware)
		{
			foreach (Cyberware objCyberware in lstCyberware)
			{
				Gear objReturn = FindGear(strGuid, objCyberware.Gear);

				if (objReturn != null)
				{
					if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
					{
						objFoundCyberware = objCyberware;
						return objReturn;
					}
				}

				if (objCyberware.Children.Count > 0)
				{
					objReturn = FindCyberwareGear(strGuid, objCyberware.Children, out objFoundCyberware);
					if (objReturn != null)
					{
						if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
							return objReturn;
					}
				}
			}

			objFoundCyberware = null;
			return null;
		}

		/// <summary>
		/// Locate a Weapon within the character's Weapons.
		/// </summary>
		/// <param name="strGuid">InternalId of the Weapon to find.</param>
		/// <param name="lstWeaopns">List of Weapons to search.</param>
		public Weapon FindWeapon(string strGuid, List<Weapon> lstWeaopns)
		{
			Weapon objReturn = new Weapon(_objCharacter);
			foreach (Weapon objWeapon in lstWeaopns)
			{
				if (objWeapon.InternalId == strGuid)
					return objWeapon;

				// Look within Underbarrel Weapons.
				objReturn = FindWeapon(strGuid, objWeapon.UnderbarrelWeapons);
				if (objReturn != null)
					return objReturn;
			}

			return null;
		}

		/// <summary>
		/// Locate a WeaponAccessory within the character's Weapons.
		/// </summary>
		/// <param name="strGuid">InternalId of the WeaponAccessory to find.</param>
		/// <param name="lstWeapons">List of Weapons to search.</param>
		public WeaponAccessory FindWeaponAccessory(string strGuid, List<Weapon> lstWeapons)
		{
			WeaponAccessory objReturn = new WeaponAccessory(_objCharacter);
			foreach (Weapon objWeapon in lstWeapons)
			{
				foreach (WeaponAccessory objAccessory in objWeapon.WeaponAccessories)
				{
					if (objAccessory.InternalId == strGuid)
						return objAccessory;
				}

				// Look within Underbarrel Weapons.
				objReturn = FindWeaponAccessory(strGuid, objWeapon.UnderbarrelWeapons);
				if (objReturn != null)
					return objReturn;
			}

			return null;
		}

		/// <summary>
		/// Locate a WeaponMod within the character's Weapons.
		/// </summary>
		/// <param name="strGuid">InternalId of the WeaponMod to find.</param>
		/// <param name="lstWeapons">List of Weapons to search.</param>
		public WeaponMod FindWeaponMod(string strGuid, List<Weapon> lstWeapons)
		{
			WeaponMod objReturn = new WeaponMod(_objCharacter);
			foreach (Weapon objWeapon in lstWeapons)
			{
				foreach (WeaponMod objMod in objWeapon.WeaponMods)
				{
					if (objMod.InternalId == strGuid)
						return objMod;
				}

				// Look within Underbarrel Weapons.
				objReturn = FindWeaponMod(strGuid, objWeapon.UnderbarrelWeapons);
				if (objReturn != null)
					return objReturn;
			}

			return null;
		}

		/// <summary>
		/// Locate a piece of Gear within the character's Weapons.
		/// </summary>
		/// <param name="strGuid">InternalId of the Gear to find.</param>
		/// <param name="lstWeapons">List of Weapons to search.</param>
		/// <param name="objFoundAccessory">WeaponAccessory that the Gear was found in.</param>
		public Gear FindWeaponGear(string strGuid, List<Weapon> lstWeapons, out WeaponAccessory objFoundAccessory)
		{
			foreach (Weapon objWeapon in lstWeapons)
			{
				foreach (WeaponAccessory objAccessory in objWeapon.WeaponAccessories)
				{
					Gear objReturn = FindGear(strGuid, objAccessory.Gear);

					if (objReturn != null)
					{
						if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
						{
							objFoundAccessory = objAccessory;
							return objReturn;
						}
					}
				}

				if (objWeapon.UnderbarrelWeapons.Count > 0)
				{
					Gear objReturn = FindWeaponGear(strGuid, objWeapon.UnderbarrelWeapons, out objFoundAccessory);

					if (objReturn != null)
					{
						if (objReturn.InternalId != Guid.Empty.ToString() && objReturn.Name != "")
							return objReturn;
					}
				}
			}

			objFoundAccessory = null;
			return null;
		}

		/// <summary>
		/// Locate a Lifestyle within the character's Lifestyles.
		/// </summary>
		/// <param name="strGuid">InternalId of the Lifestyle to find.</param>
		/// <param name="lstLifestyles">List of Lifestyles to search.</param>
		public Lifestyle FindLifestyle(string strGuid, List<Lifestyle> lstLifestyles)
		{
			foreach (Lifestyle objLifestyle in lstLifestyles)
			{
				if (objLifestyle.InternalId == strGuid)
					return objLifestyle;
			}

			return null;
		}

		/// <summary>
		/// Locate a piece of Cyberware within the character's Cyberware.
		/// </summary>
		/// <param name="strGuid">InternalId of the Cyberware to find.</param>
		/// <param name="lstCyberware">List of Cyberware to search.</param>
		public Cyberware FindCyberware(string strGuid, List<Cyberware> lstCyberware)
		{
			Cyberware objReturn = new Cyberware(_objCharacter);
			foreach (Cyberware objCyberware in lstCyberware)
			{
				if (objCyberware.InternalId == strGuid)
					return objCyberware;

				objReturn = FindCyberware(strGuid, objCyberware.Children);
				if (objReturn != null)
					return objReturn;
			}

			return null;
		}

		/// <summary>
		/// Locate a Complex Form within the character's Complex Forms.
		/// </summary>
		/// <param name="strGuid">InternalId of the Complex Form to find.</param>
		/// <param name="lstPrograms">List of Complex Forms to search.</param>
		public TechProgram FindTechProgram(string strGuid, List<TechProgram> lstPrograms)
		{
			foreach (TechProgram objProgram in lstPrograms)
			{
				if (objProgram.InternalId == strGuid)
					return objProgram;
			}

			return null;
		}

		/// <summary>
		/// Locate a Complex Form Option within the character's Complex Forms.
		/// </summary>
		/// <param name="strGuid">InternalId of the Complex Form Option to Find.</param>
		/// <param name="lstPrograms">List of Complex Forms to search.</param>
		/// <param name="objFoundProgram">Complex Form that the Option was found in.</param>
		public TechProgramOption FindTechProgramOption(string strGuid, List<TechProgram> lstPrograms, out TechProgram objFoundProgram)
		{
			foreach (TechProgram objProgram in lstPrograms)
			{
				foreach (TechProgramOption objOption in objProgram.Options)
				{
					if (objOption.InternalId == strGuid)
					{
						objFoundProgram = objProgram;
						return objOption;
					}
				}
			}

			objFoundProgram = null;
			return null;
		}

		/// <summary>
		/// Locate a Spell within the character's Spells.
		/// </summary>
		/// <param name="strGuid">InternalId of the Spell to find.</param>
		/// <param name="lstSpells">List of Spells to search.</param>
		public Spell FindSpell(string strGuid, List<Spell> lstSpells)
		{
			foreach (Spell objSpell in lstSpells)
			{
				if (objSpell.InternalId == strGuid)
					return objSpell;
			}

			return null;
		}

		/// <summary>
		/// Locate a Critter Power within the character's Critter Powers.
		/// </summary>
		/// <param name="strGuid">InternalId of the Critter Power to find.</param>
		/// <param name="lstCritterPowers">List of Critter Powers to search.</param>
		public CritterPower FindCritterPower(string strGuid, List<CritterPower> lstCritterPowers)
		{
			foreach (CritterPower objPower in lstCritterPowers)
			{
				if (objPower.InternalId == strGuid)
					return objPower;
			}

			return null;
		}

		/// <summary>
		/// Locate a Quality within the character's Qualities.
		/// </summary>
		/// <param name="strGuid">InternalId of the Quality to find.</param>
		/// <param name="lstQualities">List of Qualities to search.</param>
		public Quality FindQuality(string strGuid, List<Quality> lstQualities)
		{
			foreach (Quality objQuality in lstQualities)
			{
				if (objQuality.InternalId == strGuid)
					return objQuality;
			}

			return null;
		}

		/// <summary>
		/// Locate a Metamagic within the character's Metamagics.
		/// </summary>
		/// <param name="strGuid">InternalId of the Metamagic to find.</param>
		/// <param name="lstMetamagics">List of Metamagics to search.</param>
		public Metamagic FindMetamagic(string strGuid, List<Metamagic> lstMetamagics)
		{
			foreach (Metamagic objMetamagic in lstMetamagics)
			{
				if (objMetamagic.InternalId == strGuid)
					return objMetamagic;
			}

			return null;
		}

		/// <summary>
		/// Locate a Martial Art within the character's Martial Arts.
		/// </summary>
		/// <param name="strName">Name of the Martial Art to find.</param>
		/// <param name="lstMartialArts">List of Martial Arts to search.</param>
		public MartialArt FindMartialArt(string strName, List<MartialArt> lstMartialArts)
		{
			foreach (MartialArt objArt in lstMartialArts)
			{
				if (objArt.Name == strName)
					return objArt;
			}

			return null;
		}

		/// <summary>
		/// Locate a Martial Art Advantage within the character's Martial Arts.
		/// </summary>
		/// <param name="strGuid">InternalId of the Martial Art Advantage to find.</param>
		/// <param name="lstMartialArts">List of Martial Arts to search.</param>
		/// <param name="objFoundMartialArt">MartialArt the Advantage was found in.</param>
		public MartialArtAdvantage FindMartialArtAdvantage(string strGuid, List<MartialArt> lstMartialArts, out MartialArt objFoundMartialArt)
		{
			foreach (MartialArt objArt in lstMartialArts)
			{
				foreach (MartialArtAdvantage objAdvantage in objArt.Advantages)
				{
					if (objAdvantage.InternalId == strGuid)
					{
						objFoundMartialArt = objArt;
						return objAdvantage;
					}
				}
			}

			objFoundMartialArt = null;
			return null;
		}

		/// <summary>
		/// Locate a Martial Art Maneuver within the character's Martial Art Maneuvers.
		/// </summary>
		/// <param name="strGuid">InternalId of the Martial Art Maneuver to find.</param>
		/// <param name="lstManeuvers">List of Martial Art Maneuvers to search.</param>
		public MartialArtManeuver FindMartialArtManeuver(string strGuid, List<MartialArtManeuver> lstManeuvers)
		{
			foreach (MartialArtManeuver objManeuver in lstManeuvers)
			{
				if (objManeuver.InternalId == strGuid)
					return objManeuver;
			}

			return null;
		}

		/// <summary>
		/// Find all of the Commlinks carried by the character.
		/// </summary>
		/// <param name="lstGear">List of Gear to search within for Commlinks.</param>
		public List<Commlink> FindCharacterCommlinks(List<Gear> lstGear)
		{
			List<Commlink> lstReturn = new List<Commlink>();
			foreach (Gear objGear in lstGear)
			{
				if (objGear.GetType() == typeof(Commlink))
					lstReturn.Add((Commlink)objGear);

				if (objGear.Children.Count > 0)
				{
					// Retrieve the list of Commlinks in child items.
					List<Commlink> lstAppend = FindCharacterCommlinks(objGear.Children);
					if (lstAppend.Count > 0)
					{
						// Append the entries to the current list.
						foreach (Commlink objCommlink in lstAppend)
							lstReturn.Add(objCommlink);
					}
				}
			}

			return lstReturn;
		}
		#endregion

		#region Delete Functions
		/// <summary>
		/// Remove a Spell and its Improvements from the character.
		/// </summary>
		public void DeleteSpell(Spell objSpell, ImprovementManager objImprovementManager)
		{
			objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Spell, objSpell.InternalId);
			_objCharacter.Spells.Remove(objSpell);
		}

		/// <summary>
		/// Remove a Complex Form, its Options and their Improvements from the character.
		/// </summary>
		public void DeleteComplexForm(TechProgram objProgram, ImprovementManager objImprovementManager)
		{
			while (objProgram.Options.Count > 0)
				DeleteComplexFormOption(objProgram, objProgram.Options[0], objImprovementManager);
			objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.ComplexForm, objProgram.InternalId);
			_objCharacter.TechPrograms.Remove(objProgram);
		}

		/// <summary>
		/// Remove an Option and its Improvements from a Complex Form.
		/// </summary>
		public void DeleteComplexFormOption(TechProgram objProgram, TechProgramOption objOption, ImprovementManager objImprovementManager)
		{
			objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.ComplexForm, objOption.InternalId);
			objProgram.Options.Remove(objOption);
		}

		/// <summary>
		/// Remove a Metamagic or Echo and its Improvements from the character.
		/// </summary>
		public void DeleteMetamagic(Metamagic objMetamagic, ImprovementManager objImprovementManager)
		{
			objImprovementManager.RemoveImprovements(objMetamagic.SourceType, objMetamagic.InternalId);
			_objCharacter.Metamagics.Remove(objMetamagic);
		}

		/// <summary>
		/// Remove a Martial Art, one of its Advantages or a Maneuver from the character.
		/// </summary>
		/// <param name="strId">Name of the Martial Art, or InternalId of the Advantage or Maneuver.</param>
		/// <param name="objImprovementManager">Improvement Manager the character is using.</param>
		/// <returns>The limit that keeps the Martial Art, None if the item was removed.</returns>
		public CreationLimit DeleteMartialArt(string strId, ImprovementManager objImprovementManager)
		{
			MartialArt objMartialArt = FindMartialArt(strId, _objCharacter.MartialArts);
			if (objMartialArt != null)
			{
				CreationLimit enmLimit = new CreationLimits(_objCharacter).ForLosingMartialArt(objMartialArt);
				if (enmLimit == CreationLimit.None)
					DeleteMartialArt(objMartialArt, objImprovementManager);
				return enmLimit;
			}

			if (_objCharacter.MartialArtManeuvers.RemoveAll(objManeuver => objManeuver.InternalId == strId) == 0)
			{
				MartialArtAdvantage objAdvantage = FindMartialArtAdvantage(strId, _objCharacter.MartialArts, out objMartialArt);
				objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.MartialArtAdvantage, strId);
				objMartialArt.Advantages.Remove(objAdvantage);
			}
			return CreationLimit.None;
		}

		/// <summary>
		/// Remove a Martial Art and the Improvements of its Advantages from the character.
		/// </summary>
		public void DeleteMartialArt(MartialArt objMartialArt, ImprovementManager objImprovementManager)
		{
			foreach (MartialArtAdvantage objAdvantage in objMartialArt.Advantages)
				objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.MartialArtAdvantage, objAdvantage.InternalId);
			_objCharacter.MartialArts.Remove(objMartialArt);
		}

		/// <summary>
		/// Unbind a Focus or Stacked Focus and remove its Improvements. Nothing happens if it is not bound.
		/// </summary>
		/// <param name="strId">InternalId of the Focus's Gear or of the Stacked Focus.</param>
		public void UnbindFocus(string strId, ImprovementManager objImprovementManager)
		{
			if (_objCharacter.Foci.RemoveAll(objFocus => objFocus.GearId == strId) > 0)
			{
				Gear objGear = FindGear(strId, _objCharacter.Gear);
				if (objGear != null)
					objGear.Bonded = false;
				objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Gear, strId);
			}

			StackedFocus objStack = _objCharacter.StackedFoci.Find(objCharacterStack => objCharacterStack.InternalId == strId);
			if (objStack != null)
			{
				objStack.Bonded = false;
				objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.StackedFocus, strId);
			}
		}

		/// <summary>
		/// Create the Improvements of a piece of Gear without its plugins, of a Focus only while bonded.
		/// </summary>
		public void AddGearBonus(Gear objGear, ImprovementManager objImprovementManager)
		{
			if (objGear.Bonus == null)
				return;

			if (objGear.Category == "Stacked Focus")
			{
				foreach (StackedFocus objStack in _objCharacter.StackedFoci.Where(objStack => objStack.GearId == objGear.InternalId && objStack.Bonded))
					AddStackedFocusBonus(objStack, objImprovementManager);
			}
			else if (objGear.Bonded || !objGear.IsFocus)
				AddBonus(objGear, Improvement.ImprovementSource.Gear, objGear.InternalId, objImprovementManager);
		}

		/// <summary>
		/// Create the Improvements of all the Foci in a Stacked Focus.
		/// </summary>
		public static void AddStackedFocusBonus(StackedFocus objStack, ImprovementManager objImprovementManager)
		{
			foreach (Gear objFocus in objStack.Gear)
				AddBonus(objFocus, Improvement.ImprovementSource.StackedFocus, objStack.InternalId, objImprovementManager);
		}

		// The source name stays the plain InternalId: removing the Improvements looks for that.
		private static void AddBonus(Gear objGear, Improvement.ImprovementSource enmSource, string strSourceId, ImprovementManager objImprovementManager)
		{
			if (objGear.Extra != "")
				objImprovementManager.ForcedValue = objGear.Extra;
			objImprovementManager.CreateImprovements(enmSource, strSourceId, objGear.Bonus, false, objGear.Rating, objGear.DisplayNameShort);
		}

		/// <summary>
		/// Recursive method to delete a piece of Gear and its Improvements from the character.
		/// </summary>
		/// <param name="objGear">Gear to delete.</param>
		/// <param name="objImprovementManager">Improvement Manager the character is using.</param>
		/// <returns>InternalIds of the Weapons the Gear refers to, whether or not they were still there.</returns>
		public IReadOnlyList<string> DeleteGear(Gear objGear, ImprovementManager objImprovementManager)
		{
			// Remove any children the Gear may have.
			List<string> lstWeaponIds = objGear.Children.SelectMany(objChild => DeleteGear(objChild, objImprovementManager)).ToList();
			lstWeaponIds.AddRange(RemoveBroughtWeapon(objGear.WeaponID, _objCharacter.Weapons, objPart => DeleteGear(objPart, objImprovementManager)));

			objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Gear, objGear.InternalId);

			// If a Focus is being removed, make sure the actual Focus is being removed from the character as well.
			if (objGear.IsFocus)
			{
				List<Focus> lstRemoveFoci = new List<Focus>();
				foreach (Focus objFocus in _objCharacter.Foci)
				{
					if (objFocus.GearId == objGear.InternalId)
						lstRemoveFoci.Add(objFocus);
				}
				foreach (Focus objFocus in lstRemoveFoci)
					_objCharacter.Foci.Remove(objFocus);
			}

			// If a Stacked Focus is being removed, make sure the Stacked Foci and its bonuses are being removed.
			if (objGear.Category == "Stacked Focus")
			{
				foreach (StackedFocus objStack in _objCharacter.StackedFoci)
				{
					if (objStack.GearId == objGear.InternalId)
					{
						objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.StackedFocus, objStack.InternalId);
						_objCharacter.StackedFoci.Remove(objStack);
						break;
					}
				}
			}

			return lstWeaponIds;
		}

		/// <summary>
		/// Recursive method to delete a piece of Gear and from a Vehicle.
		/// </summary>
		/// <param name="objGear">Gear to delete.</param>
		/// <param name="objVehicle">Vehicle to remove items from.</param>
		/// <param name="objImprovementManager">Improvement Manager the character is using.</param>
		/// <returns>InternalIds of the Weapons the Gear refers to, whether or not they were still there.</returns>
		public IReadOnlyList<string> DeleteVehicleGear(Gear objGear, Vehicle objVehicle, ImprovementManager objImprovementManager)
		{
			// Remove any children the Gear may have.
			List<string> lstWeaponIds = objGear.Children.SelectMany(objChild => DeleteVehicleGear(objChild, objVehicle, objImprovementManager)).ToList();
			lstWeaponIds.AddRange(RemoveBroughtWeapon(objGear.WeaponID, objVehicle.Weapons, objPart => DeleteVehicleGear(objPart, objVehicle, objImprovementManager)));

			// Only Gear that comes with a Vehicle gives a bonus from inside it, such as in an Emotitoy.
			objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Gear, objGear.InternalId);
			return lstWeaponIds;
		}

		/// <summary>
		/// Take a piece of Gear out of whatever holds it in a Vehicle: other Gear, the Vehicle itself or a Weapon Accessory.
		/// </summary>
		/// <param name="objGear">Gear to take out.</param>
		/// <param name="objVehicle">Vehicle the Gear is in.</param>
		public void TakeOutOfVehicle(Gear objGear, Vehicle objVehicle)
		{
			// Only Gear inside other Gear has a parent.
			if (objGear.Parent != null)
				objGear.Parent.Children.Remove(objGear);
			else if (!objVehicle.Gear.Remove(objGear))
			{
				WeaponAccessory objAccessory;
				FindWeaponGear(objGear.InternalId, WeaponsOf(objVehicle), out objAccessory);
				objAccessory.Gear.Remove(objGear);
			}
		}

		/// <summary>
		/// Strength of the cyberlimb a Weapon came with, itself or by an implant in it, 0 if there is none.
		/// </summary>
		public int LimbStrengthFor(Weapon objWeapon)
		{
			return _objCharacter.Cyberware.Where(objLimb => objLimb.Children.Prepend(objLimb).Any(objPart => objPart.WeaponIDs.Contains(objWeapon.InternalId)))
				.Select(objLimb => objLimb.TotalStrength).FirstOrDefault();
		}

		/// <summary>
		/// Remove the Weapon an item brought along, and the Gear in its accessories.
		/// </summary>
		/// <returns>The InternalId as given and those of the Gear's Weapons, nothing if the item brought no Weapon.</returns>
		internal static IReadOnlyList<string> RemoveBroughtWeapon(string strWeaponId, List<Weapon> lstWeapons, Func<Gear, IEnumerable<string>> funcDeleteGear)
		{
			if (strWeaponId == Guid.Empty.ToString())
				return new string[0];

			List<Gear> lstInside = GearOf(lstWeapons.Where(objWeapon => objWeapon.InternalId == strWeaponId)).ToList();
			lstWeapons.RemoveAll(objWeapon => objWeapon.InternalId == strWeaponId);
			return lstInside.SelectMany(funcDeleteGear).Concat(new[] { strWeaponId }).ToList();
		}

		/// <summary>
		/// Save the Weapon that Gear in a Vehicle brought along, if there is one.
		/// </summary>
		internal void SaveBroughtWeapon(Gear objGear, Vehicle objVehicle, XmlTextWriter objWriter)
		{
			// - older saves can still have it with the character
			// - gear bought for a vehicle refers to a weapon that is nowhere
			FindWeapon(objGear.WeaponID, objVehicle.Weapons.Concat(_objCharacter.Weapons).ToList())?.Save(objWriter);
		}

		/// <summary>
		/// The Gear and everything inside it, at any depth.
		/// </summary>
		public static IEnumerable<Gear> WithPlugins(IEnumerable<Gear> lstGear)
		{
			return lstGear.SelectMany(objGear => new[] { objGear }.Concat(WithPlugins(objGear.Children)));
		}

		/// <summary>
		/// Gear in the accessories of the Weapons and their underbarrel Weapons.
		/// </summary>
		internal static IEnumerable<Gear> GearOf(IEnumerable<Weapon> lstWeapons)
		{
			return WithUnderbarrels(lstWeapons).SelectMany(objWeapon => objWeapon.WeaponAccessories).SelectMany(objAccessory => objAccessory.Gear);
		}

		/// <summary>
		/// The Weapons and their underbarrel Weapons.
		/// </summary>
		internal static IEnumerable<Weapon> WithUnderbarrels(IEnumerable<Weapon> lstWeapons)
		{
			return lstWeapons.SelectMany(objWeapon => new[] { objWeapon }.Concat(WithUnderbarrels(objWeapon.UnderbarrelWeapons)));
		}
		#endregion

		#region PDF Functions
		/// <summary>
		/// Open a PDF file using the provided source information.
		/// </summary>
		/// <param name="strSource">Book coode and page number to open.</param>
		public void OpenPDF(string strSource)
		{
			// The user must have specified the path of their PDF application in order to use this functionality.
			if (GlobalOptions.Instance.PDFAppPath == string.Empty)
				return;

			string[] strTemp = strSource.Split(' ');
			string strBook = "";
			string strPage = "";
			string strPath = "";
			int intPage = 0;

			try
			{
				strBook = strTemp[0];
				strPage = strTemp[1];

				// Make sure the page is actually a number that we can use as well as being 1 or higher.
				if (Convert.ToInt32(strPage) < 1)
					return;
				intPage = Convert.ToInt32(strPage);
			}
			catch
			{
				return;
			}

			// Revert the sourcebook code to the one from the XML file if necessary.
			if (_objCharacter != null)
				strBook = _objCharacter.Options.BookFromAltCode(strBook);

			// Retrieve the sourcebook information including page offset and PDF application name.
			bool blnFound = false;
			foreach (SourcebookInfo objInfo in GlobalOptions.Instance.SourcebookInfo)
			{
				if (objInfo.Code == strBook)
				{
					if (objInfo.Path != string.Empty)
					{
						blnFound = true;
						strPath = objInfo.Path;
						intPage += objInfo.Offset;
					}
				}
			}

			// If the sourcebook was not found, we can't open anything.
			if (!blnFound)
				return;

			// Open the PDF.
			// acrord32 /A "page=123" "D:\foo\bar.pdf"
			//string strFilePath = "C:\\Gaming\\Shadowrun\\Books\\Shadowrun 4th ed Anniverary.pdf";
			string strParams = " /n /A \"page=" + intPage.ToString() +"\" \"" + strPath + "\"";
			Process.Start(GlobalOptions.Instance.PDFAppPath, strParams);
		}
		#endregion
	}
}