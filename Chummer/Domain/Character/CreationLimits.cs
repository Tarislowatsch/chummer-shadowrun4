using System;
using System.Linq;

namespace Chummer
{
	/// <summary>
	/// The limits that hold while the user changes a value, some of them also after creation.
	/// </summary>
	public sealed class CreationLimits
	{
		// A rating point of a Martial Art, counted like the points of a Positive Quality.
		private const int MartialArtPoints = 5;
		private const int ManeuversPerRating = 2;

		private readonly Character _objCharacter;
		private readonly CharacterOptions _objOptions;
		private readonly BuildPointCalculator _objBuildPoints;
		private readonly bool _blnKarma;

		public CreationLimits(Character objCharacter)
		{
			_objCharacter = objCharacter;
			_objOptions = objCharacter.Options;
			_objBuildPoints = new BuildPointCalculator(objCharacter);
			_blnKarma = objCharacter.BuildMethod == CharacterBuildMethod.Karma;
		}

		/// <summary>
		/// BP or Karma the character may spend on Attributes.
		/// </summary>
		public int AttributePointMaximum
		{
			get { return _blnKarma ? _objCharacter.BuildKarma / 2 + _objCharacter.MetatypeBP * 2 : _objCharacter.BuildPoints / 2; }
		}

		/// <summary>
		/// BP or Karma the character may spend on Positive Qualities and Martial Arts together.
		/// </summary>
		public int PositiveQualityMaximum
		{
			get { return _blnKarma ? 70 : 35; }
		}

		/// <summary>
		/// Give an Attribute the wanted value, or the next lower one the rules allow.
		/// </summary>
		/// <returns>The limit that kept the Attribute below the wanted value.</returns>
		public CreationLimit AssignAttribute(string strAttribute, int intWanted)
		{
			CreationLimit enmLimit = LowerUntilAllowed(strAttribute, intWanted);
			if (strAttribute == "MAG")
				_objCharacter.FollowFreeSpiritMaxima();
			return enmLimit;
		}

		private CreationLimit LowerUntilAllowed(string strAttribute, int intWanted)
		{
			Attribute objAttribute = _objCharacter.GetAttribute(strAttribute);
			objAttribute.Value = intWanted;
			if (_objCharacter.IgnoreRules)
				return CreationLimit.None;

			CreationLimit enmLimit = CreationLimit.None;
			int intMinimum = objAttribute.TotalMinimum;
			bool blnPrimary = BuildPointCalculator.PrimaryAttributes.Contains(strAttribute);
			if (blnPrimary && intWanted > intMinimum && intWanted >= objAttribute.TotalMaximum && IsOtherAttributeAtMaximum(strAttribute))
			{
				objAttribute.Value = Math.Max(intMinimum, objAttribute.TotalMaximum - 1);
				enmLimit = CreationLimit.OneAttributeAtMaximum;
			}

			if (blnPrimary || SpecialAttributesCount)
			{
				while (objAttribute.Value > intMinimum && AreAttributesTooExpensive())
				{
					objAttribute.Value--;
					enmLimit = CreationLimit.AttributePoints;
				}
			}
			return enmLimit;
		}

		private bool IsOtherAttributeAtMaximum(string strAttribute)
		{
			return BuildPointCalculator.PrimaryAttributes
				.Where(strOther => strOther != strAttribute && !_objCharacter.IsAttributeLocked(strOther))
				.Select(strOther => _objCharacter.GetAttribute(strOther))
				.Any(objOther => objOther.TotalMaximum != 0 && objOther.Value == objOther.TotalMaximum);
		}

		private bool SpecialAttributesCount
		{
			get { return _blnKarma && !_objOptions.SpecialAttributeKarmaLimit; }
		}

		private bool AreAttributesTooExpensive()
		{
			if (_objOptions.AllowExceedAttributeBP || BuildPointCalculator.IsFreestyle(_objCharacter))
				return false;
			int intPoints = _objBuildPoints.PrimaryAttributeBP();
			if (SpecialAttributesCount)
				intPoints += _objBuildPoints.SpecialAttributeBP();
			return intPoints > AttributePointMaximum;
		}

		/// <summary>
		/// Give a Martial Art the wanted rating, or the next one the rules allow.
		/// </summary>
		/// <returns>The limit that kept the Martial Art from the wanted rating.</returns>
		public CreationLimit AssignRating(MartialArt objMartialArt, int intWanted)
		{
			int intBefore = objMartialArt.Rating;
			objMartialArt.Rating = intWanted;
			if (_objCharacter.IgnoreRules)
				return CreationLimit.None;

			CreationLimit enmLimit = CreationLimit.None;
			int intAdvantages = objMartialArt.Advantages.Count;
			int intManeuvers = Math.Max(0, _objCharacter.MartialArtManeuvers.Count - ManeuverMaximumWithout(objMartialArt));
			// Rounds up: a maneuver left over needs a rating point of its own.
			int intNeeded = Math.Max(intAdvantages, (intManeuvers + ManeuversPerRating - 1) / ManeuversPerRating);
			// A rating that was too low before must not go up when the user lowers it.
			int intLowest = Math.Max(1, Math.Min(intNeeded, intBefore));
			if (intWanted < intLowest)
			{
				objMartialArt.Rating = intLowest;
				enmLimit = intLowest <= intAdvantages ? CreationLimit.MartialArtAdvantages : CreationLimit.MartialArtManeuvers;
			}

			while (objMartialArt.Rating > intLowest && IsAboveQualityLimit(0))
			{
				objMartialArt.Rating--;
				enmLimit = CreationLimit.PositiveQualities;
			}
			return enmLimit;
		}

		/// <summary>
		/// The limit that keeps the character from getting another Quality. Its bonus may count already.
		/// </summary>
		public CreationLimit ForNewQuality(Quality objQuality)
		{
			int intPoints = objQuality.ContributeToLimit ? objQuality.BP : 0;
			if (objQuality.Type == QualityType.Negative)
				return new EnemyLimit(_objCharacter, intNewQualityPoints: -intPoints).TotalOver > 0 ? CreationLimit.NegativeQualities : CreationLimit.None;
			return ForNewPositivePoints(intPoints);
		}

		/// <summary>
		/// The limit that keeps the character from learning another Martial Art.
		/// </summary>
		public CreationLimit ForNewMartialArt()
		{
			return ForNewPositivePoints(MartialArtPoints);
		}

		private CreationLimit ForNewPositivePoints(int intPoints)
		{
			return !_objCharacter.IgnoreRules && IsAboveQualityLimit(intPoints) ? CreationLimit.PositiveQualities : CreationLimit.None;
		}

		/// <summary>
		/// The limit that keeps the character from learning another Maneuver, also after creation.
		/// </summary>
		public CreationLimit ForNewManeuver()
		{
			return AreManeuversLimited && _objCharacter.MartialArtManeuvers.Count >= ManeuverMaximum ? CreationLimit.MartialArtManeuvers : CreationLimit.None;
		}

		/// <summary>
		/// The limit that keeps the character from giving up a Martial Art, also after creation.
		/// </summary>
		public CreationLimit ForLosingMartialArt(MartialArt objMartialArt)
		{
			return AreManeuversLimited && _objCharacter.MartialArtManeuvers.Count > ManeuverMaximumWithout(objMartialArt)
				? CreationLimit.MartialArtManeuvers : CreationLimit.None;
		}

		/// <summary>
		/// The limit that keeps the character from learning another Advantage of a Martial Art, also after creation.
		/// </summary>
		public CreationLimit ForNewAdvantage(MartialArt objMartialArt)
		{
			return !_objCharacter.IgnoreRules && objMartialArt.Advantages.Count >= objMartialArt.Rating ? CreationLimit.MartialArtAdvantages : CreationLimit.None;
		}

		/// <summary>
		/// The limit that keeps a Complex Form from getting another Option, also after creation.
		/// </summary>
		public CreationLimit ForNewOption(TechProgram objProgram)
		{
			int intCapacity = objProgram.CalculatedCapacity;
			if (intCapacity == 0)
				return CreationLimit.NoComplexFormOptions;
			return !_objCharacter.IgnoreRules && objProgram.Options.Count >= intCapacity ? CreationLimit.ComplexFormCapacity : CreationLimit.None;
		}

		/// <summary>
		/// The highest rating a Complex Form can have, also after creation.
		/// </summary>
		public int RatingMaximum(TechProgram objProgram)
		{
			int intResonance = _objCharacter.RES.TotalValue;
			return objProgram.MaxRating == 0 ? intResonance : Math.Min(objProgram.MaxRating, intResonance);
		}

		// Only creation lets the user ignore this rule.
		private bool AreManeuversLimited
		{
			get { return _objCharacter.Created || !_objCharacter.IgnoreRules; }
		}

		private int ManeuverMaximum
		{
			get { return _objCharacter.MartialArts.Sum(objMartialArt => objMartialArt.Rating) * ManeuversPerRating; }
		}

		private int ManeuverMaximumWithout(MartialArt objMartialArt)
		{
			return ManeuverMaximum - objMartialArt.Rating * ManeuversPerRating;
		}

		private bool IsAboveQualityLimit(int intNewPoints)
		{
			if (_objOptions.ExceedPositiveQualities)
				return false;
			int intPoints = intNewPoints
				+ _objCharacter.Qualities.Where(objQuality => objQuality.Type == QualityType.Positive && objQuality.ContributeToLimit).Sum(objQuality => objQuality.BP)
				+ _objCharacter.MartialArts.Sum(objMartialArt => objMartialArt.Rating) * MartialArtPoints
				- new ImprovementManager(_objCharacter).ValueOf(Improvement.ImprovementType.FreePositiveQualities);
			return intPoints * (_blnKarma ? _objOptions.KarmaQuality : 1) > PositiveQualityMaximum;
		}
	}
}
