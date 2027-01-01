using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml;
using static Chummer.CritterFormula;

namespace Chummer
{
	/// <summary>
	/// Gives a character its Metatype, with the limits, bonuses, Qualities and Critter Powers that belong to it.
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
			return objChange;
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

		// Null for none.
		private static XmlNode MetavariantOf(XmlNode objXmlMetatype, string strMetavariant)
		{
			return objXmlMetatype.SelectSingleNode("metavariants/metavariant[name = " + XPathLiteral.Of(strMetavariant) + "]");
		}
	}
}
