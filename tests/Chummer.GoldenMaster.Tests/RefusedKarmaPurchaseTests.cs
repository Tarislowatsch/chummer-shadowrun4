using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using System.Xml;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// A karma purchase in career mode, refused by the karma check or by the user, or accepted.
	[Collection(AppHost.Collection)]
	public class RefusedKarmaPurchaseTests
	{
		private const string Career = @"Another Rainy Night\Thomas McAllister.chum";
		private const int Karma = 100;
		// - KarmaQuality and KarmaNewComplexForm both default to 2
		// - distinct rates show a price read from the wrong option
		private const int QualityRate = 3;
		private const int ComplexFormRate = 4;
		private const int SkillsoftRate = 6;
		private const int SpellRate = 7;
		// Its bonus guards the improvement removal the handler had before.
		private const string Program = "Empathy Software";
		// 5 BP, the new quality 10 BP.
		private const string OldQuality = "Ambidextrous";
		// Damage resistance +1: the form shows what the character keeps.
		private const string NewQuality = "Toughness";
		// Its bonus asks for a skill.
		private const string QualityWithChoice = "Aptitude";

		public enum Outcome { NotEnoughKarma, Declined, ChoiceCancelled, Accepted }

		[Theory]
		[InlineData(Outcome.NotEnoughKarma)]
		[InlineData(Outcome.Declined)]
		public void ARefusedComplexFormStaysOut(Outcome outcome)
		{
			FormHost.Result result = AddComplexForm(outcome, (form, character) =>
			{
				Assert.Empty(ProgramNames(character));
				Assert.Empty(ComplexFormNodes(form));
				Assert.Equal(0, ProgramImprovements(character));
			});

			AssertRefused(result, outcome);
		}

		[Fact]
		public void AnAcceptedComplexFormIsBought()
		{
			FormHost.Result result = AddComplexForm(Outcome.Accepted, (form, character) =>
			{
				Assert.Equal(new[] { Program }, ProgramNames(character));
				Assert.Equal(character.TechPrograms.Select(program => program.InternalId),
					ComplexFormNodes(form).Select(node => node.Tag.ToString()));
				Assert.NotEqual(0, ProgramImprovements(character));
				Assert.Equal(Karma - ComplexFormRate, character.Karma);
			});

			Assert.Single(result.DialogTitles, Title("MessageTitle_ConfirmKarmaExpense"));
		}

		[Theory]
		[InlineData(Outcome.NotEnoughKarma)]
		[InlineData(Outcome.Declined)]
		[InlineData(Outcome.ChoiceCancelled)]
		public void ARefusedSwapKeepsTheOldQuality(Outcome outcome)
		{
			FormHost.Result result = SwapQuality(outcome, (form, character, before) =>
			{
				Assert.Contains(OldQuality, QualityNames(character));
				Assert.DoesNotContain(NewQuality, QualityNames(character));
				Assert.DoesNotContain(QualityWithChoice, QualityNames(character));
				Assert.Equal(before.Improvements, QualityImprovements(character));
				Assert.Equal(before.DamageResistance, DamageResistance(form));
				Assert.Equal(before.Nodes, QualityNodes(form));
			});

			AssertRefused(result, outcome);
		}

		[Fact]
		public void AnAcceptedSwapReplacesTheQuality()
		{
			FormHost.Result result = SwapQuality(Outcome.Accepted, (form, character, before) =>
			{
				Assert.DoesNotContain(OldQuality, QualityNames(character));
				Assert.Contains(NewQuality, QualityNames(character));
				Assert.Equal(before.DamageResistance + 1, DamageResistance(form));
				Assert.Equal(Karma - (10 - 5) * QualityRate, character.Karma);
			});

			Assert.Single(result.DialogTitles, Title("MessageTitle_ConfirmKarmaExpense"));
		}

		private sealed class Before
		{
			public int Improvements;
			public int DamageResistance;
			public string[] Nodes;
		}

		private static FormHost.Result AddComplexForm(
			Outcome outcome, Action<Form, Character> check)
		{
			Action<Character> prepare = character => character.TechPrograms.Clear();
			return Purchase(outcome, prepare, (form, character) =>
			{
				FormHost.Click(form, "cmdAddComplexForm_Click");
				AssertUnpaidUnlessAccepted(character, outcome);
				check(form, character);
			}, dialog => FormHost.Confirm<frmSelectProgram>(dialog, () =>
			{
				TreeView programs = FormHost.ControlField<TreeView>(dialog, "trePrograms");
				programs.SelectedNode = programs.Nodes.Cast<TreeNode>()
					.SelectMany(category => category.Nodes.Cast<TreeNode>())
					.Single(node => node.Tag.ToString() == Program);
			}));
		}

		private static FormHost.Result SwapQuality(
			Outcome outcome, Action<Form, Character, Before> check)
		{
			Quality old = null;
			return Purchase(outcome, character =>
			{
				XmlNode data = XmlManager.Instance.Load("qualities.xml")
					.SelectSingleNode("/chummer/qualities/quality[name = \"" + OldQuality + "\"]");
				old = new Quality(character);
				old.Create(data, character, QualitySource.Selected,
					new TreeNode(), new List<Weapon>(), new List<TreeNode>());
				character.Qualities.Add(old);
			}, (form, character) =>
			{
				TreeView qualities = FormHost.ControlField<TreeView>(form, "treQualities");
				qualities.SelectedNode = qualities.Nodes.Cast<TreeNode>()
					.SelectMany(type => type.Nodes.Cast<TreeNode>())
					.Single(node => node.Tag.ToString() == old.InternalId);
				Before before = new Before
				{
					Improvements = QualityImprovements(character),
					DamageResistance = DamageResistance(form),
					Nodes = QualityNodes(form),
				};

				FormHost.Click(form, "cmdSwapQuality_Click");

				AssertUnpaidUnlessAccepted(character, outcome);
				check(form, character, before);
			}, dialog => FormHost.Confirm<frmSelectQuality>(dialog,
				() => FormHost.ControlField<ListBox>(dialog, "lstQualities").SelectedValue
					= outcome == Outcome.ChoiceCancelled ? QualityWithChoice : NewQuality));
		}

		// - the default buttons answer No: only Declined gets as far as the confirmation
		// - a cancelled choice answers Yes: nothing else may stop that swap
		private static FormHost.Result Purchase(Outcome outcome, Action<Character> prepare,
			Action<Form, Character> act, Func<Form, bool> choose)
		{
			return FormHost.Shared.OpenChecked(Career, act, choose, character =>
			{
				character.Options.ConfirmKarmaExpense = true;
				character.Options.KarmaQuality = QualityRate;
				character.Options.KarmaNewComplexForm = ComplexFormRate;
				character.Options.KarmaComplexFormSkillsoft = SkillsoftRate;
				character.Options.KarmaSpell = SpellRate;
				character.Options.AlternateComplexFormCost = false;
				character.Karma = outcome == Outcome.NotEnoughKarma ? 0 : Karma;
				prepare(character);
			}, AnswersYes(outcome) ? new[] { FormHost.IDYES } : null);
		}

		private static bool AnswersYes(Outcome outcome)
		{
			return outcome == Outcome.ChoiceCancelled || outcome == Outcome.Accepted;
		}

		private static void AssertUnpaidUnlessAccepted(Character character, Outcome outcome)
		{
			if (outcome != Outcome.Accepted)
				Assert.Equal(outcome == Outcome.NotEnoughKarma ? 0 : Karma, character.Karma);
		}

		private static void AssertRefused(FormHost.Result result, Outcome outcome)
		{
			string key = outcome == Outcome.NotEnoughKarma ? "MessageTitle_NotEnoughKarma"
				: outcome == Outcome.ChoiceCancelled ? "Title_SelectSkill"
				: "MessageTitle_ConfirmKarmaExpense";
			Assert.Single(result.DialogTitles, Title(key));
		}

		private static string Title(string key)
		{
			return LanguageManager.Instance.GetString(key);
		}

		private static IEnumerable<TreeNode> ComplexFormNodes(Form form)
		{
			return FormHost.ControlField<TreeView>(form, "treComplexForms").Nodes.Cast<TreeNode>()
				.SelectMany(category => category.Nodes.Cast<TreeNode>());
		}

		private static string[] ProgramNames(Character character)
		{
			return character.TechPrograms.Select(program => program.Name).ToArray();
		}

		// The tag is the quality's id.
		private static string[] QualityNodes(Form form)
		{
			return FormHost.ControlField<TreeView>(form, "treQualities").Nodes.Cast<TreeNode>()
				.SelectMany(type => type.Nodes.Cast<TreeNode>())
				.Select(node => Convert.ToString(node.Tag)).ToArray();
		}

		private static int ProgramImprovements(Character character)
		{
			return character.Improvements.Count(improvement
				=> improvement.ImproveSource == Improvement.ImprovementSource.ComplexForm);
		}

		private static int QualityImprovements(Character character)
		{
			return character.Improvements.Count(improvement
				=> improvement.ImproveSource == Improvement.ImprovementSource.Quality);
		}

		private static string[] QualityNames(Character character)
		{
			return character.Qualities.Select(quality => quality.Name).ToArray();
		}

		private static int DamageResistance(Form form)
		{
			return int.Parse(FormHost.ControlField<Label>(form, "lblCMDamageResistancePool").Text);
		}
	}
}
