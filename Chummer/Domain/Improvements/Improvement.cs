using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using System.Xml.XPath;

namespace Chummer
{
    public class Improvement
    {
        public enum ImprovementType
        {
            Skill = 0,
            Attribute = 1,
            Text = 2,
			BallisticArmor = 3,
			ImpactArmor = 4,
			Reach = 5,
			Nuyen = 6,
			Essence = 7,
			Reaction = 8,
			PhysicalCM = 9,
			StunCM = 10,
			UnarmedDV = 11,
			SkillGroup = 12,
			SkillCategory = 13,
			SkillAttribute = 14,
			InitiativePass = 15,
			MatrixInitiative = 16,
			MatrixInitiativePass = 17,
			LifestyleCost = 18,
			CMThreshold = 19,
			EnhancedArticulation = 20,
			WeaponCategoryDV = 21,
			CyberwareEssCost = 22,
			SpecialTab = 23,
			Initiative = 24,
			Uneducated = 25,
			LivingPersonaResponse = 26,
			LivingPersonaSignal = 27,
			LivingPersonaFirewall = 28,
			LivingPersonaSystem = 29,
			LivingPersonaBiofeedback = 30,
			Smartlink = 31,
			BiowareEssCost = 32,
			GenetechCostMultiplier = 33,
			BasicBiowareEssCost = 34,
			TransgenicsBiowareCost = 35,
			SoftWeave = 36,
			SensitiveSystem = 37,
			ConditionMonitor = 38,
			UnarmedDVPhysical = 39,
			MovementPercent = 40,
			Adapsin = 41,
			FreePositiveQualities = 42,
			FreeNegativeQualities = 43,
			NuyenMaxBP = 44,
			CMOverflow = 45,
			FreeSpiritPowerPoints = 46,
			AdeptPowerPoints = 47,
			ArmorEncumbrancePenalty = 48,
			Uncouth = 49,
			Initiation = 50,
			Submersion = 51,
			Infirm = 52,
			Skillwire = 53,
			DamageResistance = 54,
			RestrictedItemCount = 55,
			AdeptLinguistics = 56,
			SwimPercent = 57,
			FlyPercent = 58,
			FlySpeed = 59,
			JudgeIntentions = 60,
			LiftAndCarry = 61,
			Memory = 62,
			Concealability = 63,
			SwapSkillAttribute = 64,
			DrainResistance = 65,
			FadingResistance = 66,
			MatrixInitiativePassAdd = 67,
			InitiativePassAdd = 68,
			Composure = 69,
			UnarmedAP = 70,
			CMThresholdOffset = 71,
			Restricted = 72,
			Notoriety = 73,
			SpellCategory = 74,
			ThrowRange = 75,
			SkillsoftAccess = 76,
			AddSprite = 77,
			BlackMarketDiscount = 78,
			SelectWeapon = 79,
			ComplexFormLimit = 80,
			SpellLimit = 81,
			QuickeningMetamagic = 82,
			BasicLifestyleCost = 83,
			ThrowSTR = 84,
			IgnoreCMPenaltyStun = 85,
			IgnoreCMPenaltyPhysical = 86,
			CyborgEssence = 87,
			EssenceMax = 88,
        }

        public enum ImprovementSource
        {
            Quality = 0,
            Power = 1,
			Metatype = 2,
			Cyberware = 3,
			Metavariant = 4,
			Bioware = 5,
			Nanotech = 6,
			Genetech = 7,
			ArmorEncumbrance = 8,
			Gear = 9,
			Spell = 10,
			MartialArtAdvantage = 11,
			Initiation = 12,
			Submersion = 13,
			Metamagic = 14,
			Echo = 15,
			Armor = 16, 
			ArmorMod = 17,
			EssenceLoss = 18,
			ConditionMonitor = 19,
			CritterPower = 20,
			ComplexForm = 21,
			EdgeUse = 22,
			MutantCritter = 23,
			Cyberzombie = 24,
			StackedFocus = 25,
			AttributeLoss = 26,
			Custom = 999,
        }

		private string _strImprovedName = "";
        private string _strSourceName = "";
		private int _intMin = 0;
		private int _intMax = 0;
        private int _intAug = 0;
        private int _intAugMax = 0;
        private int _intVal = 0;
        private int _intRating = 1;
		private string _strExclude = "";
		private string _strUniqueName = "";
        private ImprovementType _objImprovementType;
		// Type of a fork or a newer version, empty for a known one.
		private string _strUnknownType = "";
        private ImprovementSource _objImprovementSource;
		private bool _blnCustom = false;
		private string _strCustomName = "";
		private string _strCustomId = "";
		private string _strCustomGroup = "";
		private string _strNotes = "";
		private bool _blnAddToRating = false;
		private bool _blnEnabled = true;
		private int _intOrder = 0;

		#region Helper Methods
		/// <summary>
		/// Convert a string to an ImprovementType.
		/// </summary>
		/// <param name="strValue">String value to convert.</param>
		private ImprovementType ConvertToImprovementType(string strValue)
		{
			switch (strValue)
			{
				case "Attribute":
					return ImprovementType.Attribute;
				case "Text":
					return ImprovementType.Text;
				case "BallisticArmor":
					return ImprovementType.BallisticArmor;
				case "ImpactArmor":
					return ImprovementType.ImpactArmor;
				case "Reach":
					return ImprovementType.Reach;
				case "Nuyen":
					return ImprovementType.Nuyen;
				case "Essence":
					return ImprovementType.Essence;
				case "Reaction":
					return ImprovementType.Reaction;
				case "PhysicalCM":
					return ImprovementType.PhysicalCM;
				case "StunCM":
					return ImprovementType.StunCM;
				case "UnarmedDV":
					return ImprovementType.UnarmedDV;
				case "SkillGroup":
					return ImprovementType.SkillGroup;
				case "SkillCategory":
					return ImprovementType.SkillCategory;
				case "SkillAttribute":
					return ImprovementType.SkillAttribute;
				case "InitiativePass":
					return ImprovementType.InitiativePass;
				case "MatrixInitiative":
					return ImprovementType.MatrixInitiative;
				case "MatrixInitiativePass":
					return ImprovementType.MatrixInitiativePass;
				case "LifestyleCost":
					return ImprovementType.LifestyleCost;
				case "CMThreshold":
					return ImprovementType.CMThreshold;
				case "EnhancedArticulation":
					return ImprovementType.EnhancedArticulation;
				case "WeaponCategoryDV":
					return ImprovementType.WeaponCategoryDV;
				case "CyberwareEssCost":
					return ImprovementType.CyberwareEssCost;
				case "SpecialTab":
					return ImprovementType.SpecialTab;
				case "Initiative":
					return ImprovementType.Initiative;
				case "Uneducated":
					return ImprovementType.Uneducated;
				case "LivingPersonaResponse":
					return ImprovementType.LivingPersonaResponse;
				case "LivingPersonaSignal":
					return ImprovementType.LivingPersonaSignal;
				case "LivingPersonaFirewall":
					return ImprovementType.LivingPersonaFirewall;
				case "LivingPersonaSystem":
					return ImprovementType.LivingPersonaSystem;
				case "LivingPersonaBiofeedback":
					return ImprovementType.LivingPersonaBiofeedback;
				case "Smartlink":
					return ImprovementType.Smartlink;
				case "BiowareEssCost":
					return ImprovementType.BiowareEssCost;
				case "GenetechCostMultiplier":
					return ImprovementType.GenetechCostMultiplier;
				case "BasicBiowareEssCost":
					return ImprovementType.BasicBiowareEssCost;
				case "TransgenicsBiowareCost":
					return ImprovementType.TransgenicsBiowareCost;
				case "SoftWeave":
					return ImprovementType.SoftWeave;
				case "SensitiveSystem":
					return ImprovementType.SensitiveSystem;
				case "ConditionMonitor":
					return ImprovementType.ConditionMonitor;
				case "UnarmedDVPhysical":
					return ImprovementType.UnarmedDVPhysical;
				case "MovementPercent":
					return ImprovementType.MovementPercent;
				case "Adapsin":
					return ImprovementType.Adapsin;
				case "FreePositiveQualities":
					return ImprovementType.FreePositiveQualities;
				case "FreeNegativeQualities":
					return ImprovementType.FreeNegativeQualities;
				case "NuyenMaxBP":
					return ImprovementType.NuyenMaxBP;
				case "CMOverflow":
					return ImprovementType.CMOverflow;
				case "FreeSpiritPowerPoints":
					return ImprovementType.FreeSpiritPowerPoints;
				case "AdeptPowerPoints":
					return ImprovementType.AdeptPowerPoints;
				case "ArmorEncumbrancePenalty":
					return ImprovementType.ArmorEncumbrancePenalty;
				case "Uncouth":
					return ImprovementType.Uncouth;
				case "Initiation":
					return ImprovementType.Initiation;
				case "Submersion":
					return ImprovementType.Submersion;
				case "Infirm":
					return ImprovementType.Infirm;
				case "Skillwire":
					return ImprovementType.Skillwire;
				case "DamageResistance":
					return ImprovementType.DamageResistance;
				case "RestrictedItemCount":
					return ImprovementType.RestrictedItemCount;
				case "AdeptLinguistics":
					return ImprovementType.AdeptLinguistics;
				case "SwimPercent":
					return ImprovementType.SwimPercent;
				case "FlyPercent":
					return ImprovementType.FlyPercent;
				case "FlySpeed":
					return ImprovementType.FlySpeed;
				case "JudgeIntentions":
					return ImprovementType.JudgeIntentions;
				case "LiftAndCarry":
					return ImprovementType.LiftAndCarry;
				case "Memory":
					return ImprovementType.Memory;
				case "Concealability":
					return ImprovementType.Concealability;
				case "SwapSkillAttribute":
					return ImprovementType.SwapSkillAttribute;
				case "DrainResistance":
					return ImprovementType.DrainResistance;
				case "FadingResistance":
					return ImprovementType.FadingResistance;
				case "MatrixInitiativePassAdd":
					return ImprovementType.MatrixInitiativePassAdd;
				case "InitiativePassAdd":
					return ImprovementType.InitiativePassAdd;
				case "Composure":
					return ImprovementType.Composure;
				case "UnarmedAP":
					return ImprovementType.UnarmedAP;
				case "CMThresholdOffset":
					return ImprovementType.CMThresholdOffset;
				case "Restricted":
					return ImprovementType.Restricted;
				case "Notoriety":
					return ImprovementType.Notoriety;
				case "SpellCategory":
					return ImprovementType.SpellCategory;
				case "ThrowRange":
					return ImprovementType.ThrowRange;
				case "SkillsoftAccess":
					return ImprovementType.SkillsoftAccess;
				case "AddSprite":
					return ImprovementType.AddSprite;
				case "BlackMarketDiscount":
					return ImprovementType.BlackMarketDiscount;
				case "SelectWeapon":
					return ImprovementType.SelectWeapon;
				case "ComplexFormLimit":
					return ImprovementType.ComplexFormLimit;
				case "SpellLimit":
					return ImprovementType.SpellLimit;
				case "QuickeningMetamagic":
					return ImprovementType.QuickeningMetamagic;
				case "BasicLifestyleCost":
					return ImprovementType.BasicLifestyleCost;
				case "ThrowSTR":
					return ImprovementType.ThrowSTR;
				case "IgnoreCMPenaltyStun":
					return ImprovementType.IgnoreCMPenaltyStun;
				case "IgnoreCMPenaltyPhysical":
					return ImprovementType.IgnoreCMPenaltyPhysical;
				case "CyborgEssence":
					return ImprovementType.CyborgEssence;
				case "EssenceMax":
					return ImprovementType.EssenceMax;
				default:
					return ImprovementType.Skill;
			}
		}

		/// <summary>
		/// Convert a string to an ImprovementSource.
		/// </summary>
		/// <param name="strValue">String value to convert.</param>
		public ImprovementSource ConvertToImprovementSource(string strValue)
		{
			switch (strValue)
			{
				case "Power":
					return ImprovementSource.Power;
				case "Metatype":
					return ImprovementSource.Metatype;
				case "Cyberware":
					return ImprovementSource.Cyberware;
				case "Metavariant":
					return ImprovementSource.Metavariant;
				case "Bioware":
					return ImprovementSource.Bioware;
				case "Nanotech":
					return ImprovementSource.Nanotech;
				case "Genetech":
					return ImprovementSource.Genetech;
				case "ArmorEncumbrance":
					return ImprovementSource.ArmorEncumbrance;
				case "Gear":
					return ImprovementSource.Gear;
				case "Spell":
					return ImprovementSource.Spell;
				case "MartialArtAdvantage":
					return ImprovementSource.MartialArtAdvantage;
				case "Initiation":
					return ImprovementSource.Initiation;
				case "Submersion":
					return ImprovementSource.Submersion;
				case "Metamagic":
					return ImprovementSource.Metamagic;
				case "Echo":
					return ImprovementSource.Echo;
				case "Armor":
					return ImprovementSource.Armor;
				case "ArmorMod":
					return ImprovementSource.ArmorMod;
				case "EssenceLoss":
					return ImprovementSource.EssenceLoss;
				case "ConditionMonitor":
					return ImprovementSource.ConditionMonitor;
				case "CritterPower":
					return ImprovementSource.CritterPower;
				case "ComplexForm":
					return ImprovementSource.ComplexForm;
				case "EdgeUse":
					return ImprovementSource.EdgeUse;
				case "MutantCritter":
					return ImprovementSource.MutantCritter;
				case "Cyberzombie":
					return ImprovementSource.Cyberzombie;
				case "StackedFocus":
					return ImprovementSource.StackedFocus;
				case "AttributeLoss":
					return ImprovementSource.AttributeLoss;
				case "Custom":
					return ImprovementSource.Custom;
				default:
			return ImprovementSource.Quality;
			}
		}
		#endregion

		#region Save and Load Methods
		/// <summary>
		/// Save the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Save(XmlTextWriter objWriter)
		{
			objWriter.WriteStartElement("improvement");
			if (_strUniqueName != "")
				objWriter.WriteElementString("unique", _strUniqueName);
			objWriter.WriteElementString("improvedname", _strImprovedName);
			objWriter.WriteElementString("sourcename", _strSourceName);
			objWriter.WriteElementString("min", _intMin.ToString());
			objWriter.WriteElementString("max", _intMax.ToString());
			objWriter.WriteElementString("aug", _intAug.ToString());
			objWriter.WriteElementString("augmax", _intAugMax.ToString());
			objWriter.WriteElementString("val", _intVal.ToString());
			objWriter.WriteElementString("rating", _intRating.ToString());
			objWriter.WriteElementString("exclude", _strExclude);
			objWriter.WriteElementString("improvementttype", _strUnknownType == "" ? _objImprovementType.ToString() : _strUnknownType);
			objWriter.WriteElementString("improvementsource", _objImprovementSource.ToString());
			objWriter.WriteElementString("custom", _blnCustom.ToString());
			objWriter.WriteElementString("customname", _strCustomName);
			objWriter.WriteElementString("customid", _strCustomId);
			objWriter.WriteElementString("customgroup", _strCustomGroup);
			objWriter.WriteElementString("addtorating", _blnAddToRating.ToString());
			objWriter.WriteElementString("enabled", _blnEnabled.ToString());
			objWriter.WriteElementString("order", _intOrder.ToString());
			objWriter.WriteElementString("notes", _strNotes);
			objWriter.WriteEndElement();
		}

		/// <summary>
		/// Load the Attribute from the XmlNode.
		/// </summary>
		/// <param name="objNode">XmlNode to load.</param>
		public void Load(XmlNode objNode)
		{
			try
			{
				_strUniqueName = objNode["unique"].InnerText;
			}
			catch
			{
			}
			_strImprovedName = objNode["improvedname"].InnerText;
			_strSourceName = objNode["sourcename"].InnerText;
			try
			{
				_intMin = Convert.ToInt32(objNode["min"].InnerText);
			}
			catch
			{
			}
			_intMax = Convert.ToInt32(objNode["max"].InnerText);
			_intAug = Convert.ToInt32(objNode["aug"].InnerText);
			_intAugMax = Convert.ToInt32(objNode["augmax"].InnerText);
			_intVal = Convert.ToInt32(objNode["val"].InnerText);
			_intRating = Convert.ToInt32(objNode["rating"].InnerText);
			_strExclude = objNode["exclude"].InnerText;
			string strSavedType = objNode["improvementttype"].InnerText;
			_objImprovementType = ConvertToImprovementType(strSavedType);
			_strUnknownType = _objImprovementType.ToString() == strSavedType ? "" : strSavedType;
			// - older versions read Concealability as Skill and saved it that way
			// - a real skill bonus always names its skill
			// - the saved text decides: an unknown type converts to Skill as well
			if (strSavedType == "Skill" && _strImprovedName == "")
				_objImprovementType = ImprovementType.Concealability;
			_objImprovementSource = ConvertToImprovementSource(objNode["improvementsource"].InnerText);
			_blnCustom = Convert.ToBoolean(objNode["custom"].InnerText);
			_strCustomName = objNode["customname"].InnerText;
			try
			{
				_strCustomId = objNode["customid"].InnerText;
			}
			catch
			{
			}
			try
			{
				_strCustomGroup = objNode["customgroup"].InnerText;
			}
			catch
			{
			}
			try
			{
				_blnAddToRating = Convert.ToBoolean(objNode["addtorating"].InnerText);
			}
			catch
			{
			}
			try
			{
				_blnEnabled = Convert.ToBoolean(objNode["enabled"].InnerText);
			}
			catch
			{
			}
			try
			{
				_strNotes = objNode["notes"].InnerText;
			}
			catch
			{
			}
			try
			{
				_intOrder = Convert.ToInt32(objNode["order"].InnerText);
			}
			catch
			{
			}
		}

		/// <summary>
		/// Print the object's XML to the XmlWriter.
		/// </summary>
		/// <param name="objWriter">XmlTextWriter to write with.</param>
		public void Print(XmlTextWriter objWriter)
		{
			string strSourceGuid = "";
			string strPrintedName = _strSourceName;
			Guid guiSource;
			if (_objImprovementSource == ImprovementSource.Custom)
			{
				// A custom improvement has an id of its own that no printed entry carries.
				strPrintedName = _strCustomName;
			}
			// Critter powers and metamagics add the user's choice: "<guid> (<choice>)".
			else if (Guid.TryParse(_strSourceName.Split(' ')[0], out guiSource))
			{
				strSourceGuid = guiSource.ToString();
				strPrintedName = "";
			}

			objWriter.WriteStartElement("improvement");
			objWriter.WriteElementString("type", _objImprovementType.ToString());
			objWriter.WriteElementString("target", _strImprovedName);
			objWriter.WriteElementString("exclude", _strExclude);
			objWriter.WriteElementString("value", _intVal.ToString());
			// Attributes count these four times the rating.
			objWriter.WriteElementString("min", (_intMin * _intRating).ToString());
			objWriter.WriteElementString("max", (_intMax * _intRating).ToString());
			objWriter.WriteElementString("aug", (_intAug * _intRating).ToString());
			objWriter.WriteElementString("augmax", (_intAugMax * _intRating).ToString());
			objWriter.WriteElementString("unique", _strUniqueName);
			objWriter.WriteElementString("addtorating", _blnAddToRating.ToString());
			objWriter.WriteElementString("enabled", _blnEnabled.ToString());
			objWriter.WriteElementString("custom", _blnCustom.ToString());
			objWriter.WriteElementString("source", _objImprovementSource.ToString());
			objWriter.WriteElementString("sourceguid", strSourceGuid);
			objWriter.WriteElementString("sourcename", strPrintedName);
			objWriter.WriteEndElement();
		}
		#endregion

		#region Properties
		/// <summary>
		/// Whether or not this is a custom-made (manually created) Improvement.
		/// </summary>
		public bool Custom
		{
			get
			{
				return _blnCustom;
			}
			set
			{
				_blnCustom = value;
			}
		}

		/// <summary>
		/// User-entered name for the custom Improvement.
		/// </summary>
		public string CustomName
		{
			get
			{
				return _strCustomName;
			}
			set
			{
				_strCustomName = value;
			}
		}

		/// <summary>
		/// ID from the Improvements file. Only used for custom-made (manually created) Improvements.
		/// </summary>
		public string CustomId
		{
			get
			{
				return _strCustomId;
			}
			set
			{
				_strCustomId = value;
			}
		}

		/// <summary>
		/// Group name for the Custom Improvement.
		/// </summary>
		public string CustomGroup
		{
			get
			{
				return _strCustomGroup;
			}
			set
			{
				_strCustomGroup = value;
			}
		}

		/// <summary>
		/// User-entered notes for the custom Improvement.
		/// </summary>
		public string Notes
		{
			get
			{
				return _strNotes;
			}
			set
			{
				_strNotes = value;
			}
		}

        /// <summary>
        /// Name of the Skill or Attribute that the Improvement is improving.
        /// </summary>
        public string ImprovedName
        {
            get
            {
                return _strImprovedName;
            }
            set
            {
                _strImprovedName = value;
            }
        }

        /// <summary>
        /// Name of the source that granted this Improvement.
        /// </summary>
        public string SourceName
        {
            get
            {
                return _strSourceName;
            }
            set
            {
                _strSourceName = value;
            }
        }

        /// <summary>
        /// The type of Object that the Improvement is improving.
        /// </summary>
        public ImprovementType ImproveType
        {
            get
            {
                return _objImprovementType;
            }
            set
            {
                _objImprovementType = value;
            }
        }

        /// <summary>
        /// The type of Object that granted this Improvement.
        /// </summary>
        public ImprovementSource ImproveSource
        {
            get
            {
                return _objImprovementSource;
            }
            set
            {
                _objImprovementSource = value;
            }
        }

		/// <summary>
		/// Minimum value modifier.
		/// </summary>
		public int Minimum
		{
			get
			{
				return _intMin;
			}
			set
			{
				_intMin = value;
			}
		}

        /// <summary>
        /// Maximum value modifier.
        /// </summary>
        public int Maximum
        {
            get
            {
                return _intMax;
            }
            set
            {
                _intMax = value;
            }
        }

        /// <summary>
        /// Augmented Maximum value modifier.
        /// </summary>
        public int AugmentedMaximum
        {
            get
            {
                return _intAugMax;
            }
            set
            {
                _intAugMax = value;
            }
        }

        /// <summary>
        /// Augmented score modifier.
        /// </summary>
        public int Augmented
        {
            get
            {
                return _intAug;
            }
            set
            {
                _intAug = value;
            }
        }

        /// <summary>
        /// Value modifier.
        /// </summary>
        public int Value
        {
            get
            {
                return _intVal;
            }
            set
            {
                _intVal = value;
            }
        }

        /// <summary>
        /// The Rating value for the Improvement. This is 1 by default.
        /// </summary>
        public int Rating
        {
            get
            {
                return _intRating;
            }
            set
            {
                _intRating = value;
            }
        }

		/// <summary>
		/// A list of child items that should not receive the Improvement's benefit (typically for excluding a Skill from a Skill Group bonus).
		/// </summary>
		public string Exclude
		{
			get
			{
				return _strExclude;
			}
			set
			{
				_strExclude = value;
			}
		}

		/// <summary>
		/// A Unique name for the Improvement. Only the highest value of any one Improvement that is part of this Unique Name group will be applied.
		/// </summary>
		public string UniqueName
		{
			get
			{
				return _strUniqueName;
			}
			set
			{
				_strUniqueName = value;
			}
		}

		/// <summary>
		/// Whether or not the bonus applies directly to a Skill's Rating
		/// </summary>
		public bool AddToRating
		{
			get
			{
				return _blnAddToRating;
			}
			set
			{
				_blnAddToRating = value;
			}
		}

		/// <summary>
		/// Whether or not the Improvement is enabled and provided its bonus.
		/// </summary>
		public bool Enabled
		{
			get
			{
				return _blnEnabled;
			}
			set
			{
				_blnEnabled = value;
			}
		}

		/// <summary>
		/// Sort order for Custom Improvements.
		/// </summary>
		public int SortOrder
		{
			get
			{
				return _intOrder;
			}
			set
			{
				_intOrder = value;
			}
		}
		#endregion
	}
}