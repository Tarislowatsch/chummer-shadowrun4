using System;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the improve buttons in career mode name the next value and the price the raise books
	// - the cases are those of KarmaRaiseTests: a second price table could drift from the first
	[Collection(AppHost.Collection)]
	public class KarmaTooltipTests
	{
		[Theory]
		[MemberData(nameof(KarmaRaiseTests.AttributeRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AnAttributeTooltip(string fixture, string name, KarmaRaiseTests.Setup setup, int next, int price)
		{
			Check(fixture, price, character => KarmaRaiseTests.Prepare(character, setup), character => next,
				form => form, "cmdImprove" + name, form => FormHost.Click(form, "cmdImprove" + name + "_Click"));
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.ActiveSkillRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AnActiveSkillTooltip(string fixture, string name, KarmaRaiseTests.Trait trait, int rating, int price)
		{
			Check(fixture, price, character => KarmaRaiseTests.Prepare(character, trait, name), character => rating + 1,
				form => KarmaRaiseTests.Active(form, name), "cmdImproveSkill", RaiseSkill(form => KarmaRaiseTests.Active(form, name)));
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.KnowledgeSkillRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AKnowledgeSkillTooltip(string name, KarmaRaiseTests.Trait trait, int rating, int price)
		{
			Check(KarmaRaiseTests.Magician, price, character => KarmaRaiseTests.Prepare(character, trait, name),
				character => rating + 1, form => KarmaRaiseTests.Knowledge(form, name), "cmdImproveSkill",
				RaiseSkill(form => KarmaRaiseTests.Knowledge(form, name)));
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.LinguisticsRaises), MemberType = typeof(KarmaRaiseTests))]
		public void ALinguisticsTooltip(string name, int rating, int price)
		{
			Check(KarmaRaiseTests.Magician, price, character => KarmaRaiseTests.PrepareLinguistics(character, name),
				character => rating + 1, form => KarmaRaiseTests.Knowledge(form, name), "cmdImproveSkill",
				RaiseSkill(form => KarmaRaiseTests.Knowledge(form, name)));
		}

		public enum Change { Uneducated, Uncouth, Infirm, Linguistics }

		// A trait or power gained in play changes the price before the next raise.
		[Theory]
		[InlineData("Chemistry", Change.Uneducated, false, 4, 5 * KarmaRaiseTests.SkillRate, 5 * KarmaRaiseTests.SkillRate * 2)]
		[InlineData("Instruction", Change.Uncouth, false, 4, 5 * KarmaRaiseTests.SkillRate, 5 * KarmaRaiseTests.SkillRate * 2)]
		[InlineData("Perception", Change.Infirm, false, 4, 5 * KarmaRaiseTests.SkillRate, 5 * KarmaRaiseTests.SkillRate * 2)]
		[InlineData("English", Change.Linguistics, true, 0, KarmaRaiseTests.NewKnowledgeRate, 0)]
		public void AChangedTraitUpdatesTheTooltip(string name, Change change, bool knowledge, int rating, int before, int after)
		{
			string[] shown = new string[2];
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) =>
			{
				Func<Control> skill = () => knowledge ? KarmaRaiseTests.Knowledge(form, name) : KarmaRaiseTests.Active(form, name);
				shown[0] = Tooltip(skill(), "cmdImproveSkill");
				Apply(character, change);
				((frmCareer)form).UpdateCharacterInfo();
				shown[1] = Tooltip(skill(), "cmdImproveSkill");
			}, loaded: character => KarmaRaiseTests.SetRates(character.Options));
			Assert.Equal(new[] { Improve(rating + 1, before), Improve(rating + 1, after) }, shown);
		}

		private static void Apply(Character character, Change change)
		{
			if (change == Change.Uneducated)
				character.Uneducated = true;
			if (change == Change.Uncouth)
				character.Uncouth = true;
			if (change == Change.Infirm)
				character.Infirm = true;
			if (change == Change.Linguistics)
				character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.AdeptLinguistics,
					"", "", 1, Improvement.ImprovementSource.Power, "linguistics", false));
		}

		private static string Improve(int next, int price)
		{
			return KarmaRaiseTests.Title("Tip_ImproveItem").Replace("{0}", next.ToString()).Replace("{1}", price.ToString());
		}

		// A skill at its maximum offers no raise: its button names no price.
		[Fact]
		public void ASkillAtItsMaximumHasNoTooltip()
		{
			string tooltip = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician,
				(form, character) => tooltip = Tooltip(KarmaRaiseTests.Active(form, "Perception"), "cmdImproveSkill"),
				loaded: character => KarmaRaiseTests.Skill(character, "Perception").Rating = 6);
			Assert.Equal("", tooltip);
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.Specializations), MemberType = typeof(KarmaRaiseTests))]
		public void ASpecializationTooltip(string name, string old, bool knowledge)
		{
			string tooltip = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) => tooltip = Tooltip(
				knowledge ? KarmaRaiseTests.Knowledge(form, name) : KarmaRaiseTests.Active(form, name), "cmdChangeSpec"),
				loaded: character => KarmaRaiseTests.SetRates(character.Options));
			Assert.Equal(KarmaRaiseTests.Title("Tip_Skill_ChangeSpecialization")
				.Replace("{0}", KarmaRaiseTests.SpecializationRate.ToString()), tooltip);
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.SkillGroupRaises), MemberType = typeof(KarmaRaiseTests))]
		public void ASkillGroupTooltip(string fixture, string name, int rating, int price)
		{
			Check(fixture, price, character => KarmaRaiseTests.Prepare(character, KarmaRaiseTests.Setup.None),
				character => rating + 1, form => KarmaRaiseTests.GroupControl(form, name), "cmdImproveSkill",
				RaiseSkill(form => KarmaRaiseTests.GroupControl(form, name)));
		}

		private static Action<Form> RaiseSkill(Func<Form, Control> control)
		{
			return form => FormHost.Click(control(form), "cmdImproveSkill_Click");
		}

		// - read once the tab is open, then after a raise and its undo
		// - the undo sets the rating anew: a second path to the tooltip
		private static void Check(string fixture, int price, Action<Character> prepare, Func<Character, int> next,
			Func<Form, Control> owner, string button, Action<Form> raise)
		{
			string expected = null;
			string[] shown = new string[2];
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				expected = KarmaRaiseTests.Title("Tip_ImproveItem").Replace("{0}", next(character).ToString())
					.Replace("{1}", price.ToString());
				shown[0] = Tooltip(owner(form), button);
				raise(form);
				KarmaUndoTests.UndoLastExpense(form, character);
				shown[1] = Tooltip(owner(form), button);
			}, dialog => false, character =>
			{
				character.Options.ConfirmKarmaExpense = true;
				KarmaRaiseTests.SetRates(character.Options);
				character.Karma = price;
				prepare(character);
			}, new[] { FormHost.IDYES });
			Assert.Equal(new[] { expected, expected }, shown);
		}

		// A skill control's Load runs only once the user opens its tab.
		internal static string Tooltip(Control owner, string button)
		{
			OpenTab(owner);
			return FormHost.ControlField<ToolTip>(owner, "tipTooltip")
				.GetToolTip(FormHost.ControlField<Button>(owner, button));
		}

		internal static void OpenTab(Control control)
		{
			for (Control parent = control; parent != null; parent = parent.Parent)
			{
				TabPage page = parent as TabPage;
				if (page != null)
					((TabControl)page.Parent).SelectedTab = page;
			}
		}
	}
}
