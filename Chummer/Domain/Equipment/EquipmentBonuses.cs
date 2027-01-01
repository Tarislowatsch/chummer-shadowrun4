using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Keeps the bonuses of equipment in step with whether it is in use and with its Rating.
	/// </summary>
	// - renewed, never only added: an item that is already in use would count twice
	public sealed class EquipmentBonuses
	{
		private readonly Character _objCharacter;
		private readonly ImprovementManager _objImprovementManager;
		private readonly CommonFunctions _objFunctions;

		public EquipmentBonuses(Character objCharacter, ImprovementManager objImprovementManager)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = objImprovementManager;
			_objFunctions = new CommonFunctions(objCharacter);
		}

		/// <summary>
		/// Put a piece of Armor on or off, with its mods and the Gear in it.
		/// </summary>
		public void SetEquipped(Armor objArmor, bool blnEquipped)
		{
			objArmor.Equipped = blnEquipped;
			Renew(objArmor, objArmor.Bonus);
			foreach (ArmorMod objMod in objArmor.ArmorMods)
				Renew(objMod, objMod.Bonus);
			foreach (Gear objGear in objArmor.Gear)
				RenewWithParts(objGear);
		}

		/// <summary>
		/// Put a mod of a piece of Armor on or off.
		/// </summary>
		public void SetEquipped(ArmorMod objMod, bool blnEquipped)
		{
			objMod.Equipped = blnEquipped;
			Renew(objMod, objMod.Bonus);
		}

		/// <summary>
		/// Put Gear on or off, with the Gear in it.
		/// </summary>
		public void SetEquipped(Gear objGear, bool blnEquipped)
		{
			objGear.Equipped = blnEquipped;
			RenewWithParts(objGear);
		}

		/// <summary>
		/// Change the Rating of a piece of Cyberware or Bioware.
		/// </summary>
		public void SetRating(Cyberware objCyberware, int intRating)
		{
			objCyberware.Rating = intRating;
			if (DependsOnRating(objCyberware.Bonus))
				Renew(objCyberware, objCyberware.Bonus);
		}

		/// <summary>
		/// Change the Rating of a mod of a piece of Armor.
		/// </summary>
		public void SetRating(ArmorMod objMod, int intRating)
		{
			objMod.Rating = intRating;
			if (DependsOnRating(objMod.Bonus))
				Renew(objMod, objMod.Bonus);
		}

		/// <summary>
		/// Change the Rating of a piece of Gear.
		/// </summary>
		public void SetRating(Gear objGear, int intRating)
		{
			objGear.Rating = intRating;
			if (DependsOnRating(objGear.Bonus))
				Renew(objGear, objGear.Bonus);
		}

		/// <summary>
		/// Give a Stacked Focus the bonuses of its Foci while it is bonded and its Gear is in use.
		/// </summary>
		public void Renew(StackedFocus objStack)
		{
			_objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.StackedFocus, objStack.InternalId);
			Gear objStackItem = _objFunctions.FindGear(objStack.GearId, _objCharacter.Gear);
			if (objStack.Bonded && objStackItem != null && IsInUse(objStackItem))
				CommonFunctions.AddStackedFocusBonus(objStack, _objImprovementManager);
		}

		internal void Renew(Armor objArmor, XmlNode nodBonus)
		{
			objArmor.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.Armor, objArmor.InternalId,
				objArmor.Equipped ? nodBonus : null, 1, objArmor.DisplayNameShort, objArmor.Extra);
		}

		internal void Renew(ArmorMod objMod, XmlNode nodBonus)
		{
			objMod.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.ArmorMod, objMod.InternalId,
				objMod.Equipped && objMod.Parent.Equipped ? nodBonus : null, objMod.Rating, objMod.DisplayNameShort, objMod.Extra);
		}

		internal void Renew(Cyberware objCyberware, XmlNode nodBonus)
		{
			objCyberware.Location = _objImprovementManager.Renew(objCyberware.SourceType, objCyberware.InternalId,
				nodBonus, objCyberware.Rating, objCyberware.DisplayNameShort, objCyberware.Location);
		}

		internal void Renew(Gear objGear, XmlNode nodBonus)
		{
			// The mark of a hacked program is no part of the choice.
			string strMark = ", " + LanguageManager.Instance.GetString("Label_SelectGear_Hacked");
			bool blnHacked = objGear.Extra.EndsWith(strMark, StringComparison.Ordinal);
			string strChoice = blnHacked ? objGear.Extra.Substring(0, objGear.Extra.Length - strMark.Length) : objGear.Extra;
			objGear.Extra = _objImprovementManager.Renew(Improvement.ImprovementSource.Gear, objGear.InternalId,
				IsInUse(objGear) ? nodBonus : null, objGear.Rating, objGear.DisplayNameShort, strChoice) + (blnHacked ? strMark : "");
		}

		private void RenewWithParts(Gear objGear)
		{
			Renew(objGear, objGear.Bonus);
			foreach (StackedFocus objStack in _objCharacter.StackedFoci.Where(objStack => objStack.GearId == objGear.InternalId))
				Renew(objStack);
			foreach (Gear objChild in objGear.Children)
				RenewWithParts(objChild);
		}

		// - gear in something that is off gives nothing either
		// - a Focus needs its bond
		private bool IsInUse(Gear objGear)
		{
			if (objGear.IsFocus && !objGear.Bonded)
				return false;
			Gear objOutermost = objGear;
			while (objOutermost.Equipped && objOutermost.Parent != null)
				objOutermost = objOutermost.Parent;
			return objOutermost.Equipped && !_objCharacter.Armor.Any(objArmor => !objArmor.Equipped && objArmor.Gear.Contains(objOutermost));
		}

		private static bool DependsOnRating(XmlNode nodBonus)
		{
			return nodBonus != null && nodBonus.InnerXml.Contains("Rating");
		}
	}
}
