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
			}, answer: dialogForm => false, loaded: character =>
			{
				character.IgnoreRules = ignoreRules;
				character.MagicianEnabled = true;
				character.TechnomancerEnabled = true;
				character.Skills.First(skill => skill.Name == "Summoning").Rating = 3;
				character.Skills.First(skill => skill.Name == "Compiling").Rating = 2;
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
					Name = "Air", EntityType = SpiritType.Spirit, Force = 1, ServicesOwed = 1,
				});
				character.Spirits.Add(new Spirit(character)
				{
					Name = "Data", EntityType = SpiritType.Sprite, Force = 1, ServicesOwed = 1,
				});
			});

			Assert.Equal(owed, changed.ServicesOwed);
			Assert.Equal(dialog, string.Join(" | ", result.DialogTitles));
		}
	}
}
