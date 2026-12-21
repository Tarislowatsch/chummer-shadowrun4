using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// A spirit owes at most Summoning services, a sprite at most Compiling tasks.
	[Collection(AppHost.Collection)]
	public class SpiritServicesTests
	{
		private const string Fixture = @"examples\Combat Mage.chum";

		[Theory]
		[InlineData("panSpirits", 3, false, 3, "")]
		[InlineData("panSpirits", 4, false, 3, "Services Owed")]
		[InlineData("panSpirits", 4, true, 4, "")]
		[InlineData("panSprites", 2, false, 2, "")]
		[InlineData("panSprites", 3, false, 2, "Tasks Owed")]
		[InlineData("panSprites", 3, true, 3, "")]
		public void TheSkillLimitsTheServices(string panel, int services, bool ignoreRules, int owed, string dialog)
		{
			Spirit changed = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				SpiritControl row = (SpiritControl)FormHost.ControlField<Panel>(form, panel).Controls[0];
				changed = row.SpiritObject;
				FormHost.ControlField<NumericUpDown>(row, "nudServices").Value = services;
			}, answer: dialogForm => false, loaded: character => Setup(character, ignoreRules, 1, 1));

			Assert.Equal(owed, changed.ServicesOwed);
			Assert.Equal(dialog, string.Join(" | ", result.DialogTitles));
		}

		// - Summoning 3 and Compiling 2, owed services shown as "spirit/sprite"
		// - the services drop even under IgnoreRules
		// - another skill leaves services above the limit alone
		[Theory]
		[InlineData("Summoning", 2, false, 3, "2/2")]
		[InlineData("Summoning", 4, false, 3, "3/2")]
		[InlineData("Compiling", 1, false, 3, "3/1")]
		[InlineData("Counterspelling", 1, false, 3, "3/2")]
		[InlineData("Summoning", 2, true, 3, "2/2")]
		[InlineData("Compiling", 1, true, 3, "3/1")]
		[InlineData("Counterspelling", 1, true, 5, "5/2")]
		public void LoweringTheSkillLowersTheServices(
			string skill, int rating, bool ignoreRules, int services, string owed)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				SkillControl row = FormHost.ControlField<Panel>(form, "panActiveSkills").Controls
					.Cast<SkillControl>().Single(item => item.SkillName == skill);
				FormHost.ControlField<NumericUpDown>(row, "nudSkill").Value = rating;

				Assert.Equal(owed, string.Join("/", character.Spirits.Select(spirit => spirit.ServicesOwed)));
				Assert.Equal(owed, Shown(form, "panSpirits") + "/" + Shown(form, "panSprites"));
			}, loaded: character => Setup(character, ignoreRules, services, 2));
		}

		private static decimal Shown(Form form, string panel)
		{
			SpiritControl row = (SpiritControl)FormHost.ControlField<Panel>(form, panel).Controls[0];
			return FormHost.ControlField<NumericUpDown>(row, "nudServices").Value;
		}

		private static void Setup(Character character, bool ignoreRules, int services, int tasks)
		{
			character.IgnoreRules = ignoreRules;
			character.MagicianEnabled = true;
			character.TechnomancerEnabled = true;
			character.Skills.First(skill => skill.Name == "Summoning").Rating = 3;
			character.Skills.First(skill => skill.Name == "Compiling").Rating = 2;
			character.Skills.First(skill => skill.Name == "Counterspelling").Rating = 3;
			// A knowledge skill of the same name does not count.
			character.Skills.Add(new Skill(character)
			{
				Name = "Summoning", KnowledgeSkill = true, RatingMaximum = 6, Rating = 6,
			});
			character.Skills.Add(new Skill(character)
			{
				Name = "Compiling", KnowledgeSkill = true, RatingMaximum = 6, Rating = 6,
			});
			character.Spirits.Clear();
			character.Spirits.Add(new Spirit(character)
			{
				Name = "Air", EntityType = SpiritType.Spirit, Force = 1, ServicesOwed = services,
			});
			character.Spirits.Add(new Spirit(character)
			{
				Name = "Data", EntityType = SpiritType.Sprite, Force = 1, ServicesOwed = tasks,
			});
		}
	}
}
