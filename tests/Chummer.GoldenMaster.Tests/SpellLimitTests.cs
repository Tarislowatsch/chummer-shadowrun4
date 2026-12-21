using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// A magician may start with twice the higher of Spellcasting and Ritual Spellcasting in spells.
	[Collection(AppHost.Collection)]
	public class SpellLimitTests
	{
		[Theory]
		[InlineData("cmdAddSpell_Click", 3, false, "Select a Spell")]
		[InlineData("cmdAddSpell_Click", 4, false, "Spell Limit")]
		[InlineData("cmdAddSpell_Click", 4, true, "Select a Spell")]
		[InlineData("tsCreateSpell_Click", 3, false, "Create Spell")]
		[InlineData("tsCreateSpell_Click", 4, false, "Spell Limit")]
		[InlineData("tsCreateSpell_Click", 4, true, "Create Spell")]
		public void AddingASpell(string handler, int spells, bool ignoreRules, string shown)
		{
			FormHost.Result result = FormHost.Shared.Open(@"examples\Combat Mage.chum", (form, character) =>
			{
				typeof(frmCreate).GetMethod(handler, BindingFlags.Instance | BindingFlags.NonPublic)
					.Invoke(form, new object[] { form, EventArgs.Empty });
				return null;
			}, loaded: character =>
			{
				character.IgnoreRules = ignoreRules;
				foreach (Skill skill in character.Skills.Where(skill => skill.Name == "Spellcasting" || skill.Name == "Ritual Spellcasting"))
					skill.Rating = skill.Name == "Spellcasting" ? 2 : 1;
				character.Spells.Clear();
				for (int i = 0; i < spells; i++)
					character.Spells.Add(new Spell(character) { Name = "Manabolt", Category = "Combat" });
			});

			Assert.Null(result.Error);
			Assert.Equal(shown, string.Join(" | ", result.DialogTitles));
		}
	}
}
