using System;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Deleting what a character has learned, in both character forms.
	[Collection(AppHost.Collection)]
	public class DeleteButtonTests
	{
		private const string MagicianInCreation = @"examples\Combat Mage.chum";
		private const string TechnomancerInCreation = @"examples\Technomancer.chum";
		private const string MagicianInCareer = @"Another Rainy Night\Thomas McAllister.chum";
		private const string TechnomancerInCareer =
			@"Horizon Adventures\Columbian Subterfuge\Nahimana Three-Fires.chum";

		// - no spell in the data has a bonus: every item gets a marker instead
		// - a complex form takes its option along
		[Theory]
		[InlineData(MagicianInCreation, "Spell")]
		[InlineData(MagicianInCareer, "Spell")]
		[InlineData(MagicianInCreation, "MartialArt")]
		[InlineData(MagicianInCareer, "MartialArt")]
		[InlineData(MagicianInCreation, "Metamagic")]
		[InlineData(MagicianInCareer, "Metamagic")]
		[InlineData(TechnomancerInCreation, "ComplexForm")]
		[InlineData(TechnomancerInCareer, "ComplexForm")]
		[InlineData(TechnomancerInCreation, "ComplexFormOption")]
		[InlineData(TechnomancerInCareer, "ComplexFormOption")]
		public void ADeletedItemTakesItsBonusAlong(string fixture, string kind)
		{
			string id = null;
			string option = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string tree = kind == "ComplexFormOption" ? "treComplexForms" : "tre" + kind + (kind == "Metamagic" ? "" : "s");
				KarmaUndoTests.Pick(form, tree, id);
				string[] others = Except(character, id, option);
				Assert.Contains(character.Improvements, entry => IsOf(entry, id, option));

				FormHost.Click(form, "cmdDelete" + kind.Replace("Option", "") + "_Click");

				Assert.DoesNotContain(FormHost.Nodes(FormHost.ControlField<TreeView>(form, tree).Nodes),
					node => Convert.ToString(node.Tag) == id);
				Assert.Equal(others, KarmaUndoTests.Improvements(character));
				Assert.Equal(kind == "ComplexFormOption" ? 1 : 0, Count(character, kind));
			}, dialog => false, character =>
			{
				string[] ids = Add(character, kind);
				id = ids[0];
				option = ids.Last();
			}, new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData(TechnomancerInCreation)]
		[InlineData(TechnomancerInCareer)]
		public void LosingResonanceTakesTheOptionBonusesAlong(string fixture)
		{
			string[] ids = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Assert.Contains(character.Improvements, entry => entry.SourceName == ids.Last());

				character.TechnomancerEnabled = false;

				Assert.Empty(character.TechPrograms);
				Assert.DoesNotContain(character.Improvements, entry => IsOf(entry, ids));
			}, dialog => false, character => ids = Add(character, "ComplexForm"), new[] { FormHost.IDYES });
		}

		// The first id is the one to delete.
		private static string[] Add(Character character, string kind)
		{
			switch (kind)
			{
				case "Spell":
					Spell spell = new Spell(character);
					spell.Create(KarmaUndoTests.Data("spells.xml", "/chummer/spells/spell", "Manabolt"),
						character, new TreeNode(), "", false, false);
					character.Spells.Clear();
					character.Spells.Add(spell);
					return Mark(character, Improvement.ImprovementSource.Spell, spell.InternalId);
				case "MartialArt":
					KarmaUndoTests.AddMartialArt(character, 1);
					character.MartialArtManeuvers.Clear();
					MartialArtAdvantage advantage = new MartialArtAdvantage(character);
					character.MartialArts.Single().Advantages.Add(advantage);
					Mark(character, Improvement.ImprovementSource.MartialArtAdvantage, advantage.InternalId);
					return new[] { character.MartialArts.Single().Name, advantage.InternalId };
				case "Metamagic":
					Metamagic metamagic = new Metamagic(character);
					metamagic.Create(KarmaUndoTests.Data("metamagic.xml", "/chummer/metamagics/metamagic", "Quickening"),
						character, new TreeNode(), Improvement.ImprovementSource.Metamagic);
					character.InitiationEnabled = true;
					character.InitiateGrade = Math.Max(1, character.InitiateGrade);
					character.Metamagics.Clear();
					character.Metamagics.Add(metamagic);
					return Mark(character, Improvement.ImprovementSource.Metamagic, metamagic.InternalId);
				default:
					KarmaUndoTests.AddComplexForm(character, true);
					TechProgram program = character.TechPrograms.Single();
					string option = program.Options.Single().InternalId;
					Mark(character, Improvement.ImprovementSource.ComplexForm, option);
					if (kind == "ComplexFormOption")
						return new[] { option };
					Mark(character, Improvement.ImprovementSource.ComplexForm, program.InternalId);
					return new[] { program.InternalId, option };
			}
		}

		private static string[] Mark(Character character, Improvement.ImprovementSource source, string id)
		{
			ImprovementManager manager = new ImprovementManager(character);
			manager.CreateImprovement("marker", source, id, Improvement.ImprovementType.Text, "");
			manager.Commit();
			return new[] { id };
		}

		private static bool IsOf(Improvement improvement, params string[] ids)
		{
			return ids.Contains(improvement.SourceName);
		}

		private static string[] Except(Character character, params string[] ids)
		{
			return KarmaUndoTests.Improvements(character)
				.Where(line => !ids.Any(id => line.Contains("|" + id + "|"))).ToArray();
		}

		private static int Count(Character character, string kind)
		{
			return kind == "Spell" ? character.Spells.Count
				: kind == "MartialArt" ? character.MartialArts.Count
				: kind == "Metamagic" ? character.Metamagics.Count : character.TechPrograms.Count;
		}
	}
}
