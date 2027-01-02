using System.Collections.Generic;
using System.Linq;
using Xunit;
using static Chummer.GoldenMaster.Tests.CritterPowerTests;
using static Chummer.GoldenMaster.Tests.KarmaPurchaseTests;

namespace Chummer.GoldenMaster.Tests
{
	// The skills a critter comes with.
	[Collection(AppHost.Collection)]
	public class CritterSkillsTests
	{
		// - each line: skills, skill groups, maximum for new skills, skill points of a mutant
		// - a skill is "name rating of maximum"
		[Theory]
		[InlineData("Paranormal Critters", "Sasquatch", 1,
			"Artisan 4 of 6, Assensing 3 of 6, Infiltration 3 of 6, Perception 4 of 6, Animal Calls 5 of 6 knowledge Professional",
			"others of 6",
			"Athletics 2 of 2",
			"others of 4",
			"new skills of 0, mutant 0")]
		[InlineData("Dracoforms", "Great Western Dragon", 1,
			"Assensing 8 of 8, Flight 6 of 6, Perception 6 of 6, Unarmed Combat 6 of 6, Exotic Ranged Weapon 6 of 6 exotic AGI",
			"others of 6",
			"Conjuring 8 of 8, Sorcery 12 of 12",
			"others of 4",
			"new skills of 0, mutant 0")]
		[InlineData("Paranormal Critters", "Demon Rat", 1,
			"Climbing 2 of 6, Infiltration 3 of 6, Perception 3 of 6, Unarmed Combat 3 of 6, Exotic Ranged Weapon (Corrosive Spit) 3 of 6 exotic AGI",
			"others of 6",
			"",
			"others of 4",
			"new skills of 0, mutant 0")]
		[InlineData("Paranormal Critters", "Centaur", 1,
			"Etiquette (Tribal) 3 of 6, Infiltration 2 of 6, Perception 3 of 6, Running 4 of 6",
			"others of 6",
			"Close Combat 2 of 2, Outdoors 3 of 3",
			"others of 4",
			"new skills of 0, mutant 0")]
		[InlineData("Mutant Critters", "Hellcow", 1,
			"Perception 2 of 6, Running 2 of 6, Unarmed Combat 4 of 6, Exotic Ranged Weapon 2 of 6 exotic AGI",
			"others of 6",
			"",
			"others of 4",
			"new skills of 0, mutant 10")]
		[InlineData("Fey", "Kappa", 4,
			"Assensing 4 of 6, Astral Combat 4 of 6, Dodge 4 of 6, Perception 4 of 6, Unarmed Combat 4 of 6, Exotic Ranged Weapon 4 of 6 exotic AGI",
			"others of 6",
			"",
			"others of 6",
			"new skills of 6, mutant 0")]
		[InlineData("Fey", "Kappa", 8,
			"Assensing 8 of 8, Astral Combat 8 of 8, Dodge 8 of 8, Perception 8 of 8, Unarmed Combat 8 of 8, Exotic Ranged Weapon 8 of 8 exotic AGI",
			"others of 8",
			"",
			"others of 8",
			"new skills of 8, mutant 0")]
		[InlineData("A.I.s", "Metasapient A.I.", 3,
			"",
			"others of 6",
			"Cracking 4 of 6, Electronics 4 of 6",
			"others of 6",
			"new skills of 6, mutant 0")]
		[InlineData("A.I.s", "Metasapient A.I.", 7,
			"",
			"others of 7",
			"Cracking 8 of 7, Electronics 8 of 7",
			"others of 7",
			"new skills of 7, mutant 0")]
		[InlineData("A.I.s", "Predator A.I.", 7,
			"Computer 7 of 9, Cybercombat 9 of 9, Hacking 7 of 9",
			"others of 9",
			"",
			"others of 9",
			"new skills of 9, mutant 0")]
		public void ACritterComesWithItsSkills(string category, string metatype, int force, params string[] expected)
		{
			Character character = new Character();
			ProbeObjects.EnableUnwired(character);

			MetatypeForm.ChooseCritter(character, category, metatype, force);

			PinnedLines.AssertEqual(metatype, expected, Describe(character));
		}

		// - no critter in the data has these, a custom file can
		// - a name that is no skill must not stop the others
		[Fact]
		public void AnUnusualEntryGivesItsSkills()
		{
			Character character = Grant("<skills><skill rating=\"2\">No Skill</skill><skill rating=\"7\">Dodge</skill>"
				+ "<group rating=\"2\">No Group</group><group rating=\"3\">Stealth</group>"
				+ "<knowledge rating=\"7\" category=\"Street\" spec=\"Harbor\">Smuggling</knowledge></skills>",
				(added, owner) => CritterSkills.AddGranted(added, owner, 0));

			PinnedLines.AssertEqual("unusual entry", new[]
			{
				"Dodge 7 of 7, Smuggling (Harbor) 7 of 7 knowledge Street", "others of 6",
				"Stealth 3 of 3", "others of 4", "new skills of 0, mutant 0",
			}, Describe(character));
		}

		private static IEnumerable<string> Describe(Character character)
		{
			return new[]
			{
				Names(character.Skills.Where(skill => skill.Rating > 0).Select(skill => skill.Name
					+ (skill.Specialization == "" ? "" : " (" + skill.Specialization + ")") + " " + skill.Rating + " of " + skill.RatingMaximum
					+ (skill.ExoticSkill ? " exotic " + skill.Attribute : "") + (skill.KnowledgeSkill ? " knowledge " + skill.SkillCategory : ""))),
				"others of " + Names(character.Skills.Where(skill => skill.Rating == 0).Select(skill => skill.RatingMaximum.ToString()).Distinct()),
				Names(character.SkillGroups.Where(group => group.Rating > 0).Select(group => group.Name + " " + group.Rating + " of " + group.RatingMaximum)),
				"others of " + Names(character.SkillGroups.Where(group => group.Rating == 0).Select(group => group.RatingMaximum.ToString()).Distinct()),
				"new skills of " + character.MaxSkillRating + ", mutant " + character.MutantCritterBaseSkills,
			};
		}
	}
}
