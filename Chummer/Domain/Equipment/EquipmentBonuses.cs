using System.Xml;

namespace Chummer
{
	/// <summary>
	/// Keeps the bonuses of equipment in step with whether it is in use and with its Rating.
	/// </summary>
	public sealed class EquipmentBonuses
	{
		private readonly Character _objCharacter;
		private readonly ImprovementManager _objImprovementManager;

		public EquipmentBonuses(Character objCharacter, ImprovementManager objImprovementManager)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = objImprovementManager;
		}

		/// <summary>
		/// Put a piece of Armor on or off, with its mods and the Gear in it.
		/// </summary>
		public void SetEquipped(Armor objArmor, bool blnEquipped)
		{
			objArmor.Equipped = blnEquipped;
			Switch(Improvement.ImprovementSource.Armor, objArmor.InternalId, objArmor.Bonus, 1, objArmor.DisplayNameShort, blnEquipped);
			foreach (ArmorMod objMod in objArmor.ArmorMods)
			{
				if (!blnEquipped || objMod.Equipped)
					Switch(objMod, blnEquipped);
			}
			foreach (Gear objGear in objArmor.Gear)
			{
				if (!blnEquipped || objGear.Equipped)
					Switch(objGear, blnEquipped);
			}
		}

		/// <summary>
		/// Put a mod of a piece of Armor on or off.
		/// </summary>
		public void SetEquipped(ArmorMod objMod, bool blnEquipped)
		{
			objMod.Equipped = blnEquipped;
			if (!blnEquipped || objMod.Parent.Equipped)
				Switch(objMod, blnEquipped);
		}

		/// <summary>
		/// Put Gear in a piece of Armor on or off.
		/// </summary>
		public void SetEquipped(Gear objGear, Armor objArmor, bool blnEquipped)
		{
			objGear.Equipped = blnEquipped;
			if (!blnEquipped || objArmor.Equipped)
				Switch(objGear, blnEquipped);
		}

		/// <summary>
		/// Change the Rating of a piece of Cyberware or Bioware.
		/// </summary>
		public void SetRating(Cyberware objCyberware, int intRating)
		{
			objCyberware.Rating = intRating;
			if (DependsOnRating(objCyberware.Bonus))
				Renew(objCyberware.SourceType, objCyberware.InternalId, objCyberware.Bonus, intRating, objCyberware.DisplayNameShort);
		}

		/// <summary>
		/// Change the Rating of a mod of a piece of Armor.
		/// </summary>
		public void SetRating(ArmorMod objMod, int intRating)
		{
			objMod.Rating = intRating;
			if (DependsOnRating(objMod.Bonus))
				Renew(Improvement.ImprovementSource.ArmorMod, objMod.InternalId, objMod.Bonus, intRating, objMod.DisplayNameShort);
		}

		/// <summary>
		/// Change the Rating of a piece of Gear.
		/// </summary>
		public void SetRating(Gear objGear, int intRating)
		{
			objGear.Rating = intRating;
			if (!DependsOnRating(objGear.Bonus))
				return;
			_objImprovementManager.ForcedValue = objGear.Extra;
			Renew(Improvement.ImprovementSource.Gear, objGear.InternalId, objGear.Bonus, intRating, objGear.DisplayNameShort);
		}

		private static bool DependsOnRating(XmlNode nodBonus)
		{
			return nodBonus != null && nodBonus.InnerXml.Contains("Rating");
		}

		private void Switch(ArmorMod objMod, bool blnEquipped)
		{
			Switch(Improvement.ImprovementSource.ArmorMod, objMod.InternalId, objMod.Bonus, objMod.Rating, objMod.DisplayNameShort, blnEquipped);
		}

		private void Switch(Gear objGear, bool blnEquipped)
		{
			Switch(Improvement.ImprovementSource.Gear, objGear.InternalId, objGear.Bonus, objGear.Rating, objGear.DisplayNameShort, blnEquipped);
		}

		private void Switch(Improvement.ImprovementSource enmSource, string strId, XmlNode nodBonus, int intRating, string strName, bool blnEquipped)
		{
			if (!blnEquipped)
				_objImprovementManager.RemoveImprovements(enmSource, strId);
			else if (nodBonus != null)
				_objImprovementManager.CreateImprovements(enmSource, strId, nodBonus, false, intRating, strName);
		}

		private void Renew(Improvement.ImprovementSource enmSource, string strId, XmlNode nodBonus, int intRating, string strName)
		{
			_objImprovementManager.RemoveImprovements(enmSource, strId);
			_objImprovementManager.CreateImprovements(enmSource, strId, nodBonus, false, intRating, strName);
		}
	}
}
