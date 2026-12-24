using System;
using System.Collections.Generic;
using System.Linq;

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
		// - RemoveQuality is only refunded: the form still reverses it
		// - a purchase deleted since is refunded all the same
		// - qualities and critter powers that came with a quality stay on the character
		public static List<string> TakeBack(Character objCharacter, ImprovementManager objImprovementManager, ExpenseLogEntry objEntry)
		{
			List<string> lstRemoved = Reverse(objCharacter, objImprovementManager, objEntry.Undo);
			objCharacter.Karma -= objEntry.Amount;
			objCharacter.ExpenseEntries.Remove(objEntry);
			return lstRemoved;
		}

		/// <summary>
		/// The Skill Group whose raise cannot be undone: a later purchase broke it and still stands. Otherwise null.
		/// </summary>
		// - a broken mark alone does not refuse: without the regrouping option it outlasts the undone purchase
		// - by date, not by place: printing sorts the log
		public static SkillGroup BrokenSince(Character objCharacter, ExpenseLogEntry objEntry)
		{
			if (objEntry.Undo.KarmaType != KarmaExpenseType.ImproveSkillGroup)
				return null;
			SkillGroup objGroup = SkillGroupRules.Find(objCharacter, objEntry.Undo.ObjectId);
			if (objGroup == null || !objGroup.Broken)
				return null;
			return IsBrokenByPurchase(objCharacter, objGroup, objEntry) || !SkillGroupRules.FittingRating(objCharacter, objGroup).HasValue
				? objGroup : null;
		}

		private static bool IsBrokenByPurchase(Character objCharacter, SkillGroup objGroup, ExpenseLogEntry objRaise)
		{
			return objGroup.Broken && objCharacter.ExpenseEntries.Any(objLater => objLater.Date >= objRaise.Date
				&& IsPurchaseIn(objCharacter, objGroup, objLater.Undo));
		}

		/// <summary>
		/// The Skill Group whose later raise keeps this purchase of one of its skills from being undone. Otherwise null.
		/// </summary>
		// - undone first, the purchase would leave skills that no longer fit: the group raise could never be undone
		// - a raise that is stuck already refuses nothing: neither of the two could be undone
		public static SkillGroup RaisedSince(Character objCharacter, ExpenseLogEntry objEntry)
		{
			return objCharacter.SkillGroups.FirstOrDefault(objGroup => IsPurchaseIn(objCharacter, objGroup, objEntry.Undo)
				&& objCharacter.ExpenseEntries.Any(objLater => objLater.Date > objEntry.Date && IsRaiseOf(objGroup, objLater.Undo)
					&& (BrokenSince(objCharacter, objLater) == null || IsBrokenByPurchase(objCharacter, objGroup, objLater))));
		}

		private static bool IsRaiseOf(SkillGroup objGroup, ExpenseUndo objUndo)
		{
			return objUndo != null && objUndo.KarmaType == KarmaExpenseType.ImproveSkillGroup && objUndo.ObjectId == objGroup.Name;
		}

		private static bool IsPurchaseIn(Character objCharacter, SkillGroup objGroup, ExpenseUndo objUndo)
		{
			return objUndo != null && objUndo.Knowledge != true
				&& (objUndo.KarmaType == KarmaExpenseType.ImproveSkill || objUndo.KarmaType == KarmaExpenseType.SkillSpec)
				&& SkillGroupRules.Members(objCharacter, objGroup.Name).Any(objSkill => objSkill.Name == objUndo.ObjectId);
		}

		/// <summary>
		/// The name a skill raise is booked under.
		/// </summary>
		// - exotic skills share a name: the specialization tells them apart
		// - old saves store this same form: their undo entries still match
		public static string SkillId(Skill objSkill)
		{
			if (!objSkill.KnowledgeSkill && objSkill.Name.Contains("Exotic"))
				return objSkill.Name + " (" + objSkill.Specialization + ")";
			return objSkill.Name;
		}

		// - entries from before the mark can mean either skill of a name
		// - then one with something to take back goes first, the active one before the knowledge skill
		// - none is left out for having nothing: an emptied specialization was a purchase too
		private static Skill FindSkill(Character objCharacter, ExpenseUndo objUndo, Func<Skill, string> objId, Func<Skill, bool> objBought)
		{
			return objCharacter.Skills
				.Where(objSkill => objId(objSkill) == objUndo.ObjectId && objSkill.KnowledgeSkill == (objUndo.Knowledge ?? objSkill.KnowledgeSkill))
				.OrderByDescending(objBought).ThenBy(objSkill => objSkill.KnowledgeSkill).FirstOrDefault();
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
				case KarmaExpenseType.ImproveSkill:
					Skill objRaised = FindSkill(objCharacter, objUndo, SkillId, objSkill => objSkill.Rating > 0);
					if (objRaised == null || objRaised.Rating == 0)
						break;
					objRaised.Rating--;
					SkillGroupRules.FollowUndo(objCharacter, objRaised.SkillGroup);
					break;
				case KarmaExpenseType.SkillSpec:
					Skill objSpecialized = FindSkill(objCharacter, objUndo, objSkill => objSkill.Name, objSkill => objSkill.Specialization != "");
					if (objSpecialized == null)
						break;
					objSpecialized.Specialization = objUndo.Extra;
					SkillGroupRules.FollowUndo(objCharacter, objSpecialized.SkillGroup);
					break;
				case KarmaExpenseType.ImproveSkillGroup:
					SkillGroup objGroup = SkillGroupRules.Find(objCharacter, strId);
					if (objGroup == null)
						break;
					// It was whole when it was raised.
					int? intRating = objGroup.Broken ? SkillGroupRules.FittingRating(objCharacter, objGroup) : objGroup.Rating;
					if (intRating > 0)
						SkillGroupRules.Restore(objCharacter, objGroup, intRating.Value - 1);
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
