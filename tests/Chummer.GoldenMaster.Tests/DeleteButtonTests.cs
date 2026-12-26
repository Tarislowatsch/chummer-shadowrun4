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
		internal const string MagicianInCreation = @"examples\Combat Mage.chum";
		internal const string TechnomancerInCreation = @"examples\Technomancer.chum";

		// - no spell in the data has a bonus: every item gets a marker instead
		// - a complex form takes its option along
		[Theory]
		[InlineData(MagicianInCreation, "Spell")]
		[InlineData(KarmaRaiseTests.Magician, "Spell")]
		[InlineData(MagicianInCreation, "MartialArt")]
		[InlineData(KarmaRaiseTests.Magician, "MartialArt")]
		[InlineData(MagicianInCreation, "Metamagic")]
		[InlineData(KarmaRaiseTests.Magician, "Metamagic")]
		[InlineData(TechnomancerInCreation, "ComplexForm")]
		[InlineData(KarmaRaiseTests.Technomancer, "ComplexForm")]
		[InlineData(TechnomancerInCreation, "ComplexFormOption")]
		[InlineData(KarmaRaiseTests.Technomancer, "ComplexFormOption")]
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

		// - two maneuvers per rating point of all arts
		// - the art to delete counts as one point, whatever its rating
		[Theory]
		[InlineData(MagicianInCreation, 1, 1, false, true)]
		[InlineData(MagicianInCreation, 1, 1, true, false)]
		[InlineData(MagicianInCreation, 3, 4, false, false)]
		[InlineData(MagicianInCreation, 3, 5, false, true)]
		[InlineData(KarmaRaiseTests.Magician, 1, 1, false, true)]
		[InlineData(KarmaRaiseTests.Magician, 1, 1, true, true)]
		[InlineData(KarmaRaiseTests.Magician, 3, 4, false, false)]
		[InlineData(KarmaRaiseTests.Magician, 3, 5, false, true)]
		public void AMartialArtStaysWhileItsManeuversNeedIt(string fixture, int rating, int maneuvers, bool ignoreRules, bool stays)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				KarmaUndoTests.Pick(form, "treMartialArts", character.MartialArts.Single().Name);
				FormHost.SetClean(form);

				FormHost.Click(form, "cmdDeleteMartialArt_Click");

				Assert.Equal(stays ? 1 : 0, character.MartialArts.Count);
				Assert.Equal(stays ? 1 : 0, FormHost.ControlField<TreeView>(form, "treMartialArts").Nodes[0].Nodes.Count);
				Assert.Equal(!stays, FormHost.IsDirty(form));
			}, dialog => false, character =>
			{
				character.IgnoreRules = ignoreRules;
				KarmaUndoTests.AddMartialArt(character, rating);
				character.MartialArtManeuvers.Clear();
				character.MartialArtManeuvers.AddRange(Enumerable.Range(0, maneuvers).Select(i => new MartialArtManeuver(character)));
			}, new[] { FormHost.IDYES, FormHost.IDOK });
		}

		[Theory]
		[InlineData(MagicianInCreation, false)]
		[InlineData(MagicianInCreation, true)]
		[InlineData(KarmaRaiseTests.Magician, false)]
		[InlineData(KarmaRaiseTests.Magician, true)]
		public void AMartialArtKeepsWhatIsNotDeleted(string fixture, bool deleteManeuver)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				MartialArt art = character.MartialArts.Single();
				string deleted = deleteManeuver ? character.MartialArtManeuvers[0].InternalId : art.Advantages[0].InternalId;
				string[] kept = character.MartialArtManeuvers.Select(maneuver => maneuver.InternalId)
					.Concat(art.Advantages.Select(advantage => advantage.InternalId)).Where(id => id != deleted).ToArray();
				KarmaUndoTests.Pick(form, "treMartialArts", deleted);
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
				character.MartialArtManeuvers.Add(new MartialArtManeuver(character));
				character.MartialArtManeuvers.Add(new MartialArtManeuver(character));
			}, new[] { FormHost.IDYES });
		}

		[Theory]
		[InlineData(TechnomancerInCreation)]
		[InlineData(KarmaRaiseTests.Technomancer)]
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
