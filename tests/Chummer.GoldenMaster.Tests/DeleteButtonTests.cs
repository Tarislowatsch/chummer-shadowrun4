using System;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.Fixtures;

namespace Chummer.GoldenMaster.Tests
{
	// Deleting what a character has learned, in both character forms.
	[Collection(AppHost.Collection)]
	public class DeleteButtonTests
	{
		// - no spell in the data has a bonus: every item gets a marker instead
		// - a complex form takes its option along
		[Theory]
		[InlineData(MagicianInCreation, "Spell")]
		[InlineData(Fixtures.Magician, "Spell")]
		[InlineData(MagicianInCreation, "MartialArt")]
		[InlineData(Fixtures.Magician, "MartialArt")]
		[InlineData(MagicianInCreation, "Metamagic")]
		[InlineData(Fixtures.Magician, "Metamagic")]
		[InlineData(TechnomancerInCreation, "ComplexForm")]
		[InlineData(Fixtures.Technomancer, "ComplexForm")]
		[InlineData(TechnomancerInCreation, "ComplexFormOption")]
		[InlineData(Fixtures.Technomancer, "ComplexFormOption")]
		public void ADeletedItemTakesItsBonusAlong(string fixture, string kind)
		{
			string id = null;
			string option = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string tree = kind == "ComplexFormOption" ? "treComplexForms" : "tre" + kind + (kind == "Metamagic" ? "" : "s");
				FormHost.Pick(form, tree, id);
				string[] others = Except(character, id, option);
				Assert.Contains(character.Improvements, entry => IsOf(entry, id, option));

				FormHost.Click(form, "cmdDelete" + kind.Replace("Option", "") + "_Click");

				Assert.DoesNotContain(FormHost.Nodes(FormHost.ControlField<TreeView>(form, tree).Nodes),
					node => Convert.ToString(node.Tag) == id);
				Assert.Equal(others, ProbeObjects.ImprovementLines(character));
				Assert.Equal(kind == "ComplexFormOption" ? 1 : 0, Count(character, kind));
			}, dialog => false, character =>
			{
				string[] ids = Add(character, kind);
				id = ids[0];
				option = ids.Last();
			}, new[] { FormHost.IDYES });
		}

		// - two maneuvers per rating point of all arts
		// - the art to delete takes all of its points along
		[Theory]
		[InlineData(MagicianInCreation, 1, 1, false, true)]
		[InlineData(MagicianInCreation, 1, 1, true, false)]
		[InlineData(MagicianInCreation, 3, 0, false, false)]
		[InlineData(MagicianInCreation, 3, 1, false, true)]
		[InlineData(MagicianInCreation, 3, 4, false, true)]
		[InlineData(MagicianInCreation, 3, 4, true, false)]
		[InlineData(Fixtures.Magician, 1, 1, false, true)]
		[InlineData(Fixtures.Magician, 1, 1, true, true)]
		[InlineData(Fixtures.Magician, 3, 0, false, false)]
		[InlineData(Fixtures.Magician, 3, 1, false, true)]
		[InlineData(Fixtures.Magician, 3, 4, false, true)]
		public void AMartialArtStaysWhileItsManeuversNeedIt(string fixture, int rating, int maneuvers, bool ignoreRules, bool stays)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				FormHost.Pick(form, "treMartialArts", character.MartialArts.Single().Name);
				FormHost.SetClean(form);

				FormHost.Click(form, "cmdDeleteMartialArt_Click");

				Assert.Equal(stays ? 1 : 0, character.MartialArts.Count);
				Assert.Equal(stays ? 1 : 0, FormHost.ControlField<TreeView>(form, "treMartialArts").Nodes[0].Nodes.Count);
				Assert.Equal(!stays, FormHost.IsDirty(form));
			}, dialog => false, character =>
			{
				character.IgnoreRules = ignoreRules;
				LearnedItems.AddMartialArtWithManeuvers(character, rating, maneuvers);
			}, new[] { FormHost.IDYES, FormHost.IDOK });
		}

		[Theory]
		[InlineData(MagicianInCreation, false)]
		[InlineData(MagicianInCreation, true)]
		[InlineData(Fixtures.Magician, false)]
		[InlineData(Fixtures.Magician, true)]
		public void AMartialArtKeepsWhatIsNotDeleted(string fixture, bool deleteManeuver)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				MartialArt art = character.MartialArts.Single();
				string deleted = deleteManeuver ? character.MartialArtManeuvers[0].InternalId : art.Advantages[0].InternalId;
				string[] kept = character.MartialArtManeuvers.Select(maneuver => maneuver.InternalId)
					.Concat(art.Advantages.Select(advantage => advantage.InternalId)).Where(id => id != deleted).ToArray();
				FormHost.Pick(form, "treMartialArts", deleted);
				FormHost.SetClean(form);

				FormHost.Click(form, "cmdDeleteMartialArt_Click");

				Assert.Same(art, character.MartialArts.Single());
				Assert.Equal(kept, character.MartialArtManeuvers.Select(maneuver => maneuver.InternalId)
					.Concat(art.Advantages.Select(advantage => advantage.InternalId)));
				Assert.Equal(kept.OrderBy(id => id), FormHost.Nodes(FormHost.ControlField<TreeView>(form, "treMartialArts").Nodes)
					.Select(node => Convert.ToString(node.Tag)).Where(id => id == deleted || kept.Contains(id)).OrderBy(id => id));
				Assert.Equal(deleteManeuver, character.Improvements.Any(entry => entry.ImproveSource == Improvement.ImprovementSource.MartialArtAdvantage));
				Assert.True(FormHost.IsDirty(form));
			}, dialog => false, character =>
			{
				Add(character, "MartialArt");
				MartialArt art = character.MartialArts.Single();
				art.Rating = 2;
				art.Advantages.Add(new MartialArtAdvantage(character));
				LearnedItems.SetManeuvers(character, 2);
			}, new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData(TechnomancerInCreation)]
		[InlineData(Fixtures.Technomancer)]
		public void LosingResonanceTakesTheOptionBonusesAlong(string fixture)
		{
			string[] ids = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Assert.Contains(character.Improvements, entry => entry.SourceName == ids.Last());

				character.TechnomancerEnabled = false;

				Assert.Empty(character.TechPrograms);
				Assert.DoesNotContain(character.Improvements, entry => IsOf(entry, ids));
				// The setter swallows what its event throws: half a cleanup would go unnoticed.
				Assert.All(FormHost.ControlField<TreeView>(form, "treComplexForms").Nodes.Cast<TreeNode>(),
					node => Assert.Empty(node.Nodes));
				Assert.DoesNotContain(FormHost.ControlField<TabPage>(form, "tabTechnomancer"),
					FormHost.ControlField<TabControl>(form, "tabCharacterTabs").TabPages.Cast<TabPage>());
			}, dialog => false, character => ids = Add(character, "ComplexForm"), new[] { FormHost.IDYES });
		}

		// The first id is the one to delete.
		private static string[] Add(Character character, string kind)
		{
			switch (kind)
			{
				case "Spell":
					return Mark(character, Improvement.ImprovementSource.Spell, LearnedItems.AddSpell(character).InternalId);
				case "MartialArt":
					LearnedItems.AddMartialArtWithManeuvers(character, 1, 0);
					MartialArtAdvantage advantage = new MartialArtAdvantage(character);
					character.MartialArts.Single().Advantages.Add(advantage);
					Mark(character, Improvement.ImprovementSource.MartialArtAdvantage, advantage.InternalId);
					return new[] { character.MartialArts.Single().Name, advantage.InternalId };
				case "Metamagic":
					Metamagic metamagic = new Metamagic(character);
					metamagic.Create(LearnedItems.Data("metamagic.xml", "/chummer/metamagics/metamagic", "Quickening"),
						character, Improvement.ImprovementSource.Metamagic);
					character.InitiationEnabled = true;
					character.InitiateGrade = Math.Max(1, character.InitiateGrade);
					character.Metamagics.Clear();
					character.Metamagics.Add(metamagic);
					return Mark(character, Improvement.ImprovementSource.Metamagic, metamagic.InternalId);
				default:
					LearnedItems.AddComplexForm(character, true);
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
			return ProbeObjects.ImprovementLines(character)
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
