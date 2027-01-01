using System;
using System.Collections.Generic;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Gives everything the character has the bonuses that the data files list now.
	/// </summary>
	// - an item the data no longer knows keeps the bonuses it has
	// - gear in cyberware, weapons and vehicles is left alone, as it always was
	public sealed class BonusRefresh
	{
		private readonly Character _objCharacter;
		private readonly ImprovementManager _objImprovementManager;
		private readonly EquipmentBonuses _objBonuses;
		private readonly Dictionary<string, string> _dicNames = new Dictionary<string, string>();

		public BonusRefresh(Character objCharacter, ImprovementManager objImprovementManager)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = objImprovementManager;
			_objBonuses = new EquipmentBonuses(objCharacter, objImprovementManager);
		}

		/// <summary>
		/// Renew the bonuses of everything the data files know.
		/// </summary>
		/// <returns>The names the renewed items have now, by their InternalId.</returns>
		public IReadOnlyDictionary<string, string> Run()
		{
			foreach (Quality objQuality in _objCharacter.Qualities)
				Renew(CatalogLookup.Find("qualities.xml", "qualities/quality", objQuality.Name), objQuality.InternalId, () => objQuality.DisplayName,
					nodBonus => objQuality.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.Quality, objQuality.InternalId, nodBonus, 1, objQuality.DisplayNameShort, objQuality.Extra));

			foreach (MartialArt objMartialArt in _objCharacter.MartialArts)
			{
				string strPath = "martialarts/martialart[name = " + XPathLiteral.Of(objMartialArt.Name) + "]/advantages/advantage";
				foreach (MartialArtAdvantage objAdvantage in objMartialArt.Advantages)
					Renew(CatalogLookup.Find("martialarts.xml", strPath, objAdvantage.Name), objAdvantage.InternalId, () => objAdvantage.DisplayName,
						nodBonus => _objImprovementManager.Renew(Improvement.ImprovementSource.MartialArtAdvantage, objAdvantage.InternalId, nodBonus, 1, objAdvantage.DisplayNameShort, ""));
			}

			foreach (Spell objSpell in _objCharacter.Spells)
				Renew(CatalogLookup.Find("spells.xml", "spells/spell", objSpell.Name), objSpell.InternalId, () => objSpell.DisplayName,
					nodBonus => objSpell.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.Spell, objSpell.InternalId, nodBonus, 1, objSpell.DisplayNameShort, objSpell.Extra));

			foreach (Power objPower in _objCharacter.Powers)
				Renew(CatalogLookup.Find("powers.xml", "powers/power", objPower.Name), objPower.InternalId, () => objPower.FullName,
					nodBonus => objPower.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.Power, objPower.InternalId, nodBonus, Convert.ToInt32(objPower.Rating), objPower.DisplayNameShort, objPower.Extra));

			foreach (TechProgram objProgram in _objCharacter.TechPrograms)
			{
				Renew(CatalogLookup.Find("programs.xml", "programs/program", objProgram.Name), objProgram.InternalId, () => objProgram.DisplayName,
					nodBonus => objProgram.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.ComplexForm, objProgram.InternalId, nodBonus, objProgram.Rating, objProgram.DisplayNameShort, objProgram.Extra));
				foreach (TechProgramOption objOption in objProgram.Options)
					Renew(CatalogLookup.Find("programs.xml", "options/option", objOption.Name), objOption.InternalId, () => objOption.DisplayName,
						nodBonus => objOption.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.ComplexForm, objOption.InternalId, nodBonus, objOption.Rating, objOption.DisplayNameShort, objOption.Extra));
			}

			foreach (CritterPower objPower in _objCharacter.CritterPowers)
			{
				// A power with a Rating keeps it where others keep their choice.
				int.TryParse(objPower.Extra, out int intRating);
				Renew(CatalogLookup.Find("critterpowers.xml", "powers/power", objPower.Name), objPower.InternalId, () => objPower.DisplayName,
					nodBonus => objPower.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.CritterPower, objPower.InternalId, nodBonus, intRating, objPower.DisplayNameShort, objPower.Extra));
			}

			foreach (Metamagic objMetamagic in _objCharacter.Metamagics)
			{
				bool blnMagic = objMetamagic.SourceType == Improvement.ImprovementSource.Metamagic;
				XmlNode objNode = blnMagic
					? CatalogLookup.Find("metamagic.xml", "metamagics/metamagic", objMetamagic.Name) : CatalogLookup.Find("echoes.xml", "echoes/echo", objMetamagic.Name);
				int intGrade = blnMagic ? _objCharacter.InitiateGrade : _objCharacter.SubmersionGrade;
				Renew(objNode, objMetamagic.InternalId, () => objMetamagic.DisplayName,
					nodBonus => _objImprovementManager.Renew(objMetamagic.SourceType, objMetamagic.InternalId, nodBonus, intGrade, objMetamagic.DisplayNameShort, ""));
			}

			RenewAll(_objCharacter.Cyberware);

			foreach (Armor objArmor in _objCharacter.Armor)
			{
				Renew(CatalogLookup.Find("armor.xml", "armors/armor", objArmor.Name), objArmor.InternalId, () => objArmor.DisplayName, nodBonus => _objBonuses.Renew(objArmor, nodBonus));
				foreach (ArmorMod objMod in objArmor.ArmorMods)
					Renew(CatalogLookup.Find("armor.xml", "mods/mod", objMod.Name), objMod.InternalId, () => objMod.DisplayName, nodBonus => _objBonuses.Renew(objMod, nodBonus));
				RenewAll(objArmor.Gear);
			}

			RenewAll(_objCharacter.Gear);
			return _dicNames;
		}

		private void RenewAll(IEnumerable<Cyberware> lstCyberware)
		{
			foreach (Cyberware objCyberware in lstCyberware)
			{
				string strType = objCyberware.SourceType == Improvement.ImprovementSource.Cyberware ? "cyberware" : "bioware";
				Renew(CatalogLookup.Find(strType + ".xml", strType + "s/" + strType, objCyberware.Name), objCyberware.InternalId, () => objCyberware.DisplayName,
					nodBonus => _objBonuses.Renew(objCyberware, nodBonus));
				RenewAll(objCyberware.Children);
			}
		}

		private void RenewAll(IEnumerable<Gear> lstGear)
		{
			foreach (Gear objGear in lstGear)
			{
				Renew(CatalogLookup.Find("gear.xml", "gears/gear", objGear.Name, objGear.Category), objGear.InternalId, () => objGear.DisplayName,
					nodBonus => _objBonuses.Renew(objGear, nodBonus));
				RenewAll(objGear.Children);
			}
		}

		private void Renew(XmlNode objNode, string strId, Func<string> strName, Action<XmlNode> objRenew)
		{
			if (objNode == null)
				return;
			objRenew(objNode["bonus"]);
			_dicNames[strId] = strName();
		}
	}
}
