using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using static Chummer.CritterFormula;

namespace Chummer
{
	/// <summary>
	/// Gives a character its Metatype, with everything that comes with it.
	/// </summary>
	public sealed class MetatypeEditor
	{
		private static readonly IReadOnlyList<string> LimitedAttributes =
			Array.AsReadOnly(BuildPointCalculator.AllAttributes.Concat(new[] { "INI", "ESS" }).ToArray());

		private readonly Character _objCharacter;
		private readonly ImprovementManager _objImprovementManager;
		private readonly QualityEditor _objQualityEditor;

		public MetatypeEditor(Character objCharacter)
		{
			_objCharacter = objCharacter;
			_objImprovementManager = new ImprovementManager(objCharacter);
			_objQualityEditor = new QualityEditor(objCharacter, _objImprovementManager);
		}

		/// <summary>
		/// Give a new character its Metatype.
		/// </summary>
		/// <returns>The Qualities, Critter Powers and Weapons that came with it.</returns>
		public QualityChange Assign(MetatypeChoice objChoice)
		{
			XmlNode objXmlMetatype = objChoice.Entry;
			_objCharacter.Metatype = objXmlMetatype["name"].InnerText;
			_objCharacter.MetatypeCategory = objXmlMetatype["category"].InnerText;
			_objCharacter.Metavariant = objChoice.Metavariant;
			// A Shapeshifter always has a second form.
			if (_objCharacter.MetatypeCategory == "Shapeshifter" && objChoice.Metavariant == "")
				_objCharacter.Metavariant = "Human";
			XmlNode objXmlMetavariant = MetavariantOf(objXmlMetatype, _objCharacter.Metavariant);
			XmlNode objXmlOwner = objXmlMetavariant ?? objXmlMetatype;

			AssignAttributes(objChoice);
			_objCharacter.MetatypeBP = Convert.ToInt32(objXmlOwner["bp"].InnerText);
			if (objXmlMetatype["movement"] != null)
				_objCharacter.Movement = objXmlMetatype["movement"].InnerText;

			string strOwner = objXmlOwner["name"].InnerText;
			if (objXmlOwner["bonus"] != null)
				_objImprovementManager.CreateImprovements(objXmlMetavariant == null ? Improvement.ImprovementSource.Metatype : Improvement.ImprovementSource.Metavariant,
					strOwner, objXmlOwner["bonus"], false, 1, strOwner);
			QualityChange objChange = _objQualityEditor.AddOfMetatype(objXmlOwner);

			// Bonuses and Qualities can raise the minimum.
			if (!objChoice.IsCritter)
			{
				foreach (Attribute objAttribute in BuildPointCalculator.PrimaryAttributes.Select(_objCharacter.GetAttribute))
					objAttribute.Value = objAttribute.TotalMinimum;
			}

			objChange.CritterPowers.AddRange(AddPowers(objChoice, objXmlMetavariant));
			CritterSkills.AddGranted(_objCharacter, objXmlMetatype, objChoice.Force);
			TechProgram.AddGranted(_objCharacter, objXmlMetatype, objChoice.Force);
			Gear.AddGranted(_objCharacter, objXmlMetatype, objChoice.Force);
			return objChange;
		}

		/// <summary>
		/// The chosen Qualities that only the current Metatype or Metavariant may have. They forbid another.
		/// </summary>
		public List<Quality> QualitiesTiedToMetatype()
		{
			return _objCharacter.Qualities.Where(objQuality => !IsOfMetatype(objQuality) && IsTiedToMetatype(objQuality)).ToList();
		}

		private bool IsTiedToMetatype(Quality objQuality)
		{
			// Null: it came from a custom file that is gone.
			XmlNode objXmlQuality = CatalogLookup.Find("qualities.xml", "qualities/quality", objQuality.Name);
			return objXmlQuality != null
				&& (Names(objXmlQuality, "required/oneof/metatype | required/allof/metatype").Contains(_objCharacter.Metatype)
					|| Names(objXmlQuality, "required/oneof/metavariant | required/allof/metavariant").Contains(_objCharacter.Metavariant));
		}

		private static IEnumerable<string> Names(XmlNode objXmlQuality, string strPath)
		{
			return objXmlQuality.SelectNodes(strPath).Cast<XmlNode>().Select(objXmlName => objXmlName.InnerText);
		}

		private static bool IsOfMetatype(Quality objQuality)
		{
			return objQuality.OriginSource == QualitySource.Metatype || objQuality.OriginSource == QualitySource.MetatypeRemovable;
		}

		/// <summary>
		/// Give a character in creation another Metatype. It keeps the points in its Attributes.
		/// </summary>
		/// <returns>What came and what went.</returns>
		public QualityChange Replace(MetatypeChoice objChoice)
		{
			Dictionary<string, int> dicPoints = BuildPointCalculator.AllAttributes.ToDictionary(strAttribute => strAttribute,
				strAttribute => _objCharacter.GetAttribute(strAttribute).Value - _objCharacter.GetAttribute(strAttribute).MetatypeMinimum);
			List<Quality> lstQualities = _objCharacter.Qualities.Where(IsOfMetatype).ToList();
			List<string> lstRemovedPowers = RemovePowers();
			List<Improvement> lstBonuses = SetBonusesAside();

			QualityChange objChange = Assign(objChoice);

			// After the new ones exist: a tab that both Metatypes open would close and lose its content.
			foreach (Improvement objBonus in lstBonuses)
				_objImprovementManager.RemoveImprovements(objBonus.ImproveSource, objBonus.SourceName);
			foreach (Quality objQuality in lstQualities)
				objChange.RemovedIds.AddRange(_objQualityEditor.Remove(objQuality).RemovedIds);
			objChange.RemovedIds.AddRange(lstRemovedPowers);

			objChange.MetLimits.AddRange(SpendPoints(dicPoints));
			return objChange;
		}

		private IEnumerable<CreationLimit> SpendPoints(Dictionary<string, int> dicPoints)
		{
			foreach (KeyValuePair<string, int> objPoints in dicPoints)
			{
				Attribute objAttribute = _objCharacter.GetAttribute(objPoints.Key);
				objAttribute.Value = objAttribute.MetatypeMinimum + objPoints.Value;
			}
			// Before the bounds of the others: MAG is the maximum of a Free Spirit's Attributes.
			_objCharacter.MAG.Value = _objCharacter.MAG.WithinBounds(_objCharacter.MAG.Value);
			_objCharacter.FollowFreeSpiritMaxima();

			// The bounds of some Attributes follow from others, such as the EDG of an A.I.
			DependentValues objDependentValues = new DependentValues(_objCharacter);
			objDependentValues.Update();

			// A value within its new bounds can still break a rule about all Attributes together.
			CreationLimits objLimits = new CreationLimits(_objCharacter);
			return BuildPointCalculator.AllAttributes
				.Select(strAttribute => objLimits.AssignAttribute(strAttribute, _objCharacter.GetAttribute(strAttribute).Value)).ToList()
				.Concat(objDependentValues.MetLimits).Where(enmLimit => enmLimit != CreationLimit.None).Distinct();
		}

		// The new bonuses can have the same source: a name of their own keeps the old ones apart.
		private List<Improvement> SetBonusesAside()
		{
			List<Improvement> lstBonuses = _objCharacter.Improvements.Where(objBonus => objBonus.ImproveSource == Improvement.ImprovementSource.Metatype
				|| objBonus.ImproveSource == Improvement.ImprovementSource.Metavariant).ToList();
			foreach (Improvement objBonus in lstBonuses)
				objBonus.SourceName = "Replaced " + objBonus.SourceName;
			return lstBonuses;
		}

		private List<string> RemovePowers()
		{
			List<string> lstRemoved = new List<string>();
			XmlNode objXmlMetatype = EntryOf(_objCharacter);
			foreach (XmlNode objXmlOwner in new[] { objXmlMetatype, MetavariantOf(objXmlMetatype, _objCharacter.Metavariant) }.Where(objXmlOwner => objXmlOwner != null))
				lstRemoved.AddRange(CritterPower.RemoveOfMetatype(_objCharacter, _objImprovementManager, objXmlOwner));
			return lstRemoved;
		}

		private void AssignAttributes(MetatypeChoice objChoice)
		{
			XmlNode objXmlMetatype = objChoice.Entry;
			bool blnHasRanges = !objChoice.IsCritter || _objCharacter.Metatype == "Ally Spirit";
			int intBelow = _objCharacter.MetatypeCategory == "Mutant Critters" ? 0 : -3;
			foreach (string strAttribute in LimitedAttributes)
			{
				string strField = strAttribute.ToLowerInvariant();
				Attribute objAttribute = _objCharacter.GetAttribute(strAttribute);
				string strMinimum = ExpressionToString(objXmlMetatype[strField + "min"].InnerText, objChoice.Force, 0);
				string strMaximum = ExpressionToString(objXmlMetatype[strField + "max"].InnerText, objChoice.Force, 0);

				// An ordinary Critter has one value per Attribute: its limits lie around it.
				if (blnHasRanges || strAttribute == "INI" || strAttribute == "ESS")
					objAttribute.AssignLimits(strMinimum, strMaximum, ExpressionToString(objXmlMetatype[strField + "aug"].InnerText, objChoice.Force, 0));
				else
				{
					string strHighest = ExpressionToString(objXmlMetatype[strField + "min"].InnerText, objChoice.Force, 3);
					objAttribute.AssignLimits(ExpressionToString(objXmlMetatype[strField + "min"].InnerText, objChoice.Force, intBelow), strHighest, strHighest);
				}

				if (objChoice.IsCritter && strAttribute != "INI")
					objAttribute.Value = Convert.ToInt32(strAttribute == "ESS" ? strMaximum : strMinimum);
			}

			// Sprites can never have Physical Attributes or WIL.
			if (_objCharacter.Metatype.EndsWith("Sprite"))
			{
				foreach (string strAttribute in new[] { "BOD", "AGI", "REA", "STR", "WIL" })
					_objCharacter.GetAttribute(strAttribute).AssignLimits("0", "0", "0");
				_objCharacter.INI.MetatypeMinimum = _objCharacter.INI.MetatypeMaximum;
			}
		}

		private List<CritterPower> AddPowers(MetatypeChoice objChoice, XmlNode objXmlMetavariant)
		{
			List<CritterPower> lstPowers = CritterPower.AddGranted(_objCharacter, objChoice.Entry);
			if (objXmlMetavariant != null)
				lstPowers.AddRange(CritterPower.AddGranted(_objCharacter, objXmlMetavariant));

			if (objChoice.BloodSpirit)
			{
				lstPowers.Add(CritterPower.AddIfMissing(_objCharacter, "Energy Drain"));
				lstPowers.Add(CritterPower.AddIfMissing(_objCharacter, "Fear"));
				lstPowers.Add(CritterPower.Add(_objCharacter, "Natural Weapon", strExtra: "DV " + objChoice.Force + "P, AP 0"));
				lstPowers.Add(CritterPower.AddIfMissing(_objCharacter, "Evanescence"));
				// AddIfMissing returns null for a Power the Critter already has.
				lstPowers.RemoveAll(objPower => objPower == null);
			}

			if (objChoice.PossessionPower != "")
			{
				CritterPower objMaterialization = lstPowers.FirstOrDefault(objPower => objPower.Name == "Materialization");
				_objCharacter.CritterPowers.Remove(objMaterialization);
				lstPowers.Remove(objMaterialization);
				lstPowers.Add(CritterPower.Add(_objCharacter, objChoice.PossessionPower));
			}

			foreach (CritterPower objPower in lstPowers)
				objPower.CountTowardsLimit = false;
			return lstPowers;
		}

		/// <summary>
		/// The entry of a character's Metatype, null if the data no longer has it.
		/// </summary>
		public static XmlNode EntryOf(Character objCharacter)
		{
			return CatalogLookup.Find("metatypes.xml", "metatypes/metatype", objCharacter.Metatype)
				?? CatalogLookup.Find("critters.xml", "metatypes/metatype", objCharacter.Metatype);
		}

		/// <summary>
		/// The entry of a Metavariant, null for none.
		/// </summary>
		public static XmlNode MetavariantOf(XmlNode objXmlMetatype, string strMetavariant)
		{
			return objXmlMetatype.SelectSingleNode("metavariants/metavariant[name = " + XPathLiteral.Of(strMetavariant) + "]");
		}
	}
}
