using System.Collections.Generic;

namespace Chummer
{
	/// <summary>
	/// Takes back what a character bought with karma in career mode.
	/// </summary>
	public static class KarmaUndo
	{
		/// <summary>
		/// Reverse the purchase, refund its karma and remove the log entry. Returns the ids of what left the character.
		/// </summary>
		// - skills and RemoveQuality are only refunded: the form still reverses them
		// - a purchase deleted since is refunded all the same
		// - qualities and critter powers that came with a quality stay on the character
		public static List<string> TakeBack(Character objCharacter, ImprovementManager objImprovementManager, ExpenseLogEntry objEntry)
		{
			List<string> lstRemoved = Reverse(objCharacter, objImprovementManager, objEntry.Undo);
			objCharacter.Karma -= objEntry.Amount;
			objCharacter.ExpenseEntries.Remove(objEntry);
			return lstRemoved;
		}

		private static List<string> Reverse(Character objCharacter, ImprovementManager objImprovementManager, ExpenseUndo objUndo)
		{
			CommonFunctions objFunctions = new CommonFunctions(objCharacter);
			List<string> lstRemoved = new List<string>();
			string strId = objUndo.ObjectId;

			switch (objUndo.KarmaType)
			{
				case KarmaExpenseType.ImproveAttribute:
					Attribute objAttribute = objCharacter.GetAttribute(strId);
					objAttribute.Value -= 1;
					if (objAttribute.Abbrev == "MAG")
						objCharacter.FollowFreeSpiritMaxima();
					break;
				case KarmaExpenseType.AddQuality:
					Quality objQuality = objFunctions.FindQuality(strId, objCharacter.Qualities);
					if (objQuality == null)
						break;
					objImprovementManager.RemoveImprovements(Improvement.ImprovementSource.Quality, strId);
					objCharacter.Qualities.Remove(objQuality);
					objCharacter.Weapons.RemoveAll(objWeapon => objWeapon.InternalId == objQuality.WeaponID);
					lstRemoved.Add(strId);
					lstRemoved.Add(objQuality.WeaponID);
					break;
				case KarmaExpenseType.AddSpell:
					Spell objSpell = objFunctions.FindSpell(strId, objCharacter.Spells);
					if (objSpell == null)
						break;
					objFunctions.DeleteSpell(objSpell, objImprovementManager);
					lstRemoved.Add(strId);
					break;
				case KarmaExpenseType.AddMetamagic:
					Metamagic objMetamagic = objFunctions.FindMetamagic(strId, objCharacter.Metamagics);
					if (objMetamagic == null)
						break;
					objFunctions.DeleteMetamagic(objMetamagic, objImprovementManager);
					lstRemoved.Add(strId);
					break;
				case KarmaExpenseType.ImproveInitiateGrade:
					if (objCharacter.InitiationGrades.RemoveAll(objGrade => objGrade.InternalId == strId) == 0)
						break;
					if (objCharacter.MAGEnabled)
						objCharacter.InitiateGrade--;
					else
						objCharacter.SubmersionGrade--;
					objImprovementManager.FollowGrade(objCharacter.MAGEnabled);
					break;
				case KarmaExpenseType.AddMartialArt:
					MartialArt objMartialArt = objFunctions.FindMartialArt(strId, objCharacter.MartialArts);
					if (objMartialArt == null)
						break;
					objFunctions.DeleteMartialArt(objMartialArt, objImprovementManager);
					lstRemoved.Add(strId);
					break;
				case KarmaExpenseType.ImproveMartialArt:
					MartialArt objRaisedArt = objFunctions.FindMartialArt(strId, objCharacter.MartialArts);
					if (objRaisedArt != null)
						objRaisedArt.Rating--;
					break;
				case KarmaExpenseType.AddMartialArtManeuver:
					if (objCharacter.MartialArtManeuvers.RemoveAll(objManeuver => objManeuver.InternalId == strId) > 0)
						lstRemoved.Add(strId);
					break;
				case KarmaExpenseType.AddComplexForm:
					TechProgram objProgram = objFunctions.FindTechProgram(strId, objCharacter.TechPrograms);
					if (objProgram == null)
						break;
					objFunctions.DeleteComplexForm(objProgram, objImprovementManager);
					lstRemoved.Add(strId);
					break;
				case KarmaExpenseType.ImproveComplexForm:
					TechProgram objRaisedProgram = objFunctions.FindTechProgram(strId, objCharacter.TechPrograms);
					if (objRaisedProgram != null)
						objRaisedProgram.Rating--;
					break;
				case KarmaExpenseType.AddComplexFormOption:
					TechProgram objParent;
					TechProgramOption objOption = objFunctions.FindTechProgramOption(strId, objCharacter.TechPrograms, out objParent);
					if (objOption == null)
						break;
					objFunctions.DeleteComplexFormOption(objParent, objOption, objImprovementManager);
					lstRemoved.Add(strId);
					break;
				case KarmaExpenseType.ImproveComplexFormOption:
					TechProgramOption objRaisedOption = objFunctions.FindTechProgramOption(strId, objCharacter.TechPrograms, out objParent);
					if (objRaisedOption != null)
						objRaisedOption.Rating--;
					break;
				case KarmaExpenseType.BindFocus:
					objFunctions.UnbindFocus(strId, objImprovementManager);
					break;
				case KarmaExpenseType.JoinGroup:
					objCharacter.GroupMember = false;
					break;
				case KarmaExpenseType.LeaveGroup:
					objCharacter.GroupMember = true;
					break;
			}
			return lstRemoved;
		}
	}
}
