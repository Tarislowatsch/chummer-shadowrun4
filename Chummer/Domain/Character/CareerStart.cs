using System;
using System.Linq;
using System.Xml;

namespace Chummer
{
	/// <summary>
	/// What a character takes from creation into its career.
	/// </summary>
	public sealed class CareerStart
	{
		/// <param name="objCharacter">Character that starts its career.</param>
		/// <param name="lngNuyenLeft">Nuyen left from creation, negative for a debt.</param>
		public CareerStart(Character objCharacter, long lngNuyenLeft)
		{
			// The multiplier decides, not the dice.
			Lifestyle objBest = objCharacter.Lifestyles.Where(objLifestyle => objLifestyle.Multiplier > 0)
				.OrderByDescending(objLifestyle => objLifestyle.Multiplier).FirstOrDefault();
			if (objBest != null)
			{
				Dice = objBest.Dice;
				Multiplier = objBest.Multiplier;
			}

			// Each 100 Nuyen left add 1 to the roll, up to three times the number of dice.
			Bonus = Convert.ToInt32(Math.Min(Math.Floor(lngNuyenLeft / 100.0), Dice * 3));
		}

		/// <summary>
		/// Dice to roll for the starting Nuyen.
		/// </summary>
		public int Dice { get; }

		/// <summary>
		/// Nuyen for each point of the roll.
		/// </summary>
		public int Multiplier { get; }

		/// <summary>
		/// Added to the roll, negative for a debt.
		/// </summary>
		public int Bonus { get; }

		/// <summary>
		/// Whether the character has more Karma left than it may keep.
		/// </summary>
		public static bool LosesKarma(Character objCharacter, int intPointsLeft)
		{
			return objCharacter.BuildMethod == CharacterBuildMethod.Karma && intPointsLeft > objCharacter.Options.KarmaCarryover;
		}

		/// <summary>
		/// Give a character without a Lifestyle the Street one.
		/// </summary>
		/// <returns>The new Lifestyle, null if the character already has one.</returns>
		public static Lifestyle AddStreetLifestyle(Character objCharacter)
		{
			if (objCharacter.Lifestyles.Count > 0)
				return null;

			XmlNode objXmlLifestyle = XmlManager.Instance.Load("lifestyles.xml").SelectSingleNode("/chummer/lifestyles/lifestyle[name = \"Street\"]");
			Lifestyle objStreet = new Lifestyle(objCharacter);
			objStreet.Create(objXmlLifestyle);
			objCharacter.Lifestyles.Add(objStreet);
			return objStreet;
		}

		/// <summary>
		/// Pay the starting Nuyen and break the Skill Groups whose Skills have another Rating.
		/// </summary>
		public static void Begin(Character objCharacter, int intStartingNuyen)
		{
			objCharacter.Nuyen = Math.Max(0, intStartingNuyen);

			// The rating stays: only the mark says that the group is broken.
			foreach (SkillGroup objGroup in objCharacter.SkillGroups)
			{
				if (SkillGroupRules.Members(objCharacter, objGroup.Name).Any(objSkill => objSkill.Rating != objGroup.Rating))
					objGroup.Broken = true;
			}
		}
	}
}
