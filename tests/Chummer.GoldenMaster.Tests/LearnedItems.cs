using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Spells, martial arts, complex forms, qualities and foci, added without a form.
	internal static class LearnedItems
	{
		internal static Quality AddQuality(Character character, string name,
			QualitySource source = QualitySource.Selected, string text = "")
		{
			Quality quality = new Quality(character);
			quality.Create(ProbeObjects.Data("qualities.xml", "/chummer/qualities/quality", name), character, source,
				new TreeNode(), new List<Weapon>(), text);
			character.Qualities.Add(quality);
			return quality;
		}

		internal static string[] QualityNames(Character character)
		{
			return character.Qualities.Select(quality => quality.Name).ToArray();
		}

		internal static Spell AddSpell(Character character)
		{
			Spell spell = new Spell(character);
			spell.Create(ProbeObjects.Data("spells.xml", "/chummer/spells/spell", "Manabolt"), character);
			character.Spells.Clear();
			character.Spells.Add(spell);
			return spell;
		}

		internal static void AddMartialArt(Character character, int rating, string name = "Arnis De Mano")
		{
			MartialArt art = new MartialArt(character);
			art.Create(ProbeObjects.Data("martialarts.xml", "/chummer/martialarts/martialart", name), character);
			art.Rating = rating;
			character.MartialArts.Clear();
			character.MartialArts.Add(art);
		}

		internal static void AddMartialArtWithManeuvers(Character character, int rating, int maneuvers)
		{
			AddMartialArt(character, rating);
			SetManeuvers(character, maneuvers);
		}

		internal static void SetManeuvers(Character character, int count)
		{
			character.MartialArtManeuvers.Clear();
			character.MartialArtManeuvers.AddRange(Enumerable.Range(0, count).Select(i => new MartialArtManeuver(character)));
		}

		internal static void SetAdvantages(Character character, MartialArt art, int count)
		{
			art.Advantages.Clear();
			art.Advantages.AddRange(Enumerable.Range(0, count).Select(i => new MartialArtAdvantage(character)));
		}

		internal static void AddComplexForm(Character character, bool withOption)
		{
			TechProgram program = new TechProgram(character);
			program.Create(ProbeObjects.Data("programs.xml", "/chummer/programs/program", "Attack"), character);
			program.Rating = 4;
			character.TechPrograms.Clear();
			character.TechPrograms.Add(program);
			if (!withOption)
				return;
			TechProgramOption option = new TechProgramOption(character);
			option.Create(ProbeObjects.Data("programs.xml", "/chummer/options/option", "Armor Piercing"), character);
			option.Rating = 1;
			program.Options.Add(option);
		}

		internal static Gear AddFocus(Character character, int force = 1)
		{
			Gear focus = new Gear(character);
			focus.Create(ProbeObjects.Data("gear.xml", "/chummer/gears/gear", "Power Focus"), character,
				force, new List<Weapon>(), "", false, false, false);
			character.Gear.Add(focus);
			return focus;
		}

		internal static Metamagic WithoutBonus(Character character)
		{
			Metamagic echo = new Metamagic(character);
			echo.Create(ProbeObjects.Data("echoes.xml", "/chummer/echoes/echo", "Blur"), character,
				Improvement.ImprovementSource.Echo);
			Assert.Null(echo.Bonus);
			return echo;
		}

		internal static string OnlyQuality(Character character, string name,
			QualitySource source = QualitySource.Selected, string text = "")
		{
			character.Qualities.Clear();
			return AddQuality(character, name, source, text).InternalId;
		}
	}
}
