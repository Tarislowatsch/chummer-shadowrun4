using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the improve buttons in career mode name the price the raise books
	// - the cases are those of KarmaRaiseTests: a second price table could drift from the first
	[Collection(AppHost.Collection)]
	public class KarmaTooltipTests
	{
		// - today's tooltip where it names another price than the raise books: on opening, after an undo
		// - each entry is a measured defect
		private static readonly Dictionary<string, int[]> Defects = new Dictionary<string, int[]>
		{
			{ "MAG ShownValue", new[] { 27, 27 } },
			{ "RES ShownValue", new[] { 24, 24 } },
			{ "MAG ShownValueWithoutLoss", new[] { 21, 21 } },
			{ "Instruction Uncouth", new[] { 35, 35 } },
			{ "Perception Infirm", new[] { 35, 35 } },
			{ "English Linguistics", new[] { 0, 11 } },
		};

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.AttributeRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AnAttributeTooltip(string fixture, string name, KarmaRaiseTests.Setup setup, int price)
		{
			int[] shown = Prices(fixture, price, character => KarmaRaiseTests.Prepare(character, setup),
				form => form, "cmdImprove" + name, form => FormHost.Click(form, "cmdImprove" + name + "_Click"));
			Assert.Equal(Expected(name + " " + setup, price), shown);
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.ActiveSkillRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AnActiveSkillTooltip(string fixture, string name, KarmaRaiseTests.Trait trait, int rating, int price)
		{
			int[] shown = Prices(fixture, price, character => KarmaRaiseTests.Prepare(character, trait, name),
				form => KarmaRaiseTests.Active(form, name), "cmdImproveSkill", RaiseSkill(form => KarmaRaiseTests.Active(form, name)));
			Assert.Equal(Expected(name + " " + trait, price), shown);
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.KnowledgeSkillRaises), MemberType = typeof(KarmaRaiseTests))]
		public void AKnowledgeSkillTooltip(string name, KarmaRaiseTests.Trait trait, int rating, int price)
		{
			int[] shown = Prices(KarmaRaiseTests.Magician, price, character => KarmaRaiseTests.Prepare(character, trait, name),
				form => KarmaRaiseTests.Knowledge(form, name), "cmdImproveSkill",
				RaiseSkill(form => KarmaRaiseTests.Knowledge(form, name)));
			Assert.Equal(Expected(name + " " + trait, price), shown);
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.LinguisticsRaises), MemberType = typeof(KarmaRaiseTests))]
		public void ALinguisticsTooltip(string name, int rating, int price)
		{
			int[] shown = Prices(KarmaRaiseTests.Magician, price, character => KarmaRaiseTests.PrepareLinguistics(character, name),
				form => KarmaRaiseTests.Knowledge(form, name), "cmdImproveSkill",
				RaiseSkill(form => KarmaRaiseTests.Knowledge(form, name)));
			Assert.Equal(Expected(name + " Linguistics", price), shown);
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.Specializations), MemberType = typeof(KarmaRaiseTests))]
		public void ASpecializationTooltip(string name, string old, bool knowledge)
		{
			string tooltip = null;
			FormHost.Shared.OpenChecked(KarmaRaiseTests.Magician, (form, character) => tooltip = Tooltip(
				knowledge ? KarmaRaiseTests.Knowledge(form, name) : KarmaRaiseTests.Active(form, name), "cmdChangeSpec"),
				loaded: character => KarmaRaiseTests.SetRates(character.Options));
			Assert.Equal(KarmaRaiseTests.SpecializationRate,
				Karma(tooltip, KarmaRaiseTests.Title("Tip_Skill_ChangeSpecialization")));
		}

		[Theory]
		[MemberData(nameof(KarmaRaiseTests.SkillGroupRaises), MemberType = typeof(KarmaRaiseTests))]
		public void ASkillGroupTooltip(string fixture, string name, int rating, int price)
		{
			int[] shown = Prices(fixture, price, character => KarmaRaiseTests.Prepare(character, KarmaRaiseTests.Setup.None),
				form => KarmaRaiseTests.GroupControl(form, name), "cmdImproveSkill",
				RaiseSkill(form => KarmaRaiseTests.GroupControl(form, name)));
			Assert.Equal(new[] { price, price }, shown);
		}

		private static int[] Expected(string key, int price)
		{
			int[] shown;
			return Defects.TryGetValue(key, out shown) ? shown : new[] { price, price };
		}

		private static Action<Form> RaiseSkill(Func<Form, Control> control)
		{
			return form => FormHost.Click(control(form), "cmdImproveSkill_Click");
		}

		// - read once the tab is open, then after a raise and its undo
		// - the undo sets the rating anew: a second path to the tooltip
		private static int[] Prices(string fixture, int price, Action<Character> prepare, Func<Form, Control> owner,
			string button, Action<Form> raise)
		{
			string template = KarmaRaiseTests.Title("Tip_ImproveItem");
			int[] shown = new int[2];
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				shown[0] = Karma(Tooltip(owner(form), button), template);
				raise(form);
				KarmaUndoTests.UndoLastKarmaExpense(form, character);
				shown[1] = Karma(Tooltip(owner(form), button), template);
			}, dialog => false, character =>
			{
				character.Options.ConfirmKarmaExpense = true;
				KarmaRaiseTests.SetRates(character.Options);
				character.Karma = price;
				prepare(character);
			}, new[] { FormHost.IDYES });
			return shown;
		}

		// The karma is the last placeholder of each template.
		private static int Karma(string tooltip, string template)
		{
			string karma = template.Contains("{1}") ? "{1}" : "{0}";
			string pattern = "^" + Regex.Escape(template).Replace(Regex.Escape(karma), "(\\d+)")
				.Replace(Regex.Escape("{0}"), ".*") + "$";
			Match match = Regex.Match(tooltip, pattern);
			Assert.True(match.Success, tooltip);
			return int.Parse(match.Groups[1].Value);
		}

		// A skill control's Load runs only once the user opens its tab.
		private static string Tooltip(Control owner, string button)
		{
			for (Control parent = owner; parent != null; parent = parent.Parent)
			{
				TabPage page = parent as TabPage;
				if (page != null)
					((TabControl)page.Parent).SelectedTab = page;
			}
			return FormHost.ControlField<ToolTip>(owner, "tipTooltip")
				.GetToolTip(FormHost.ControlField<Button>(owner, button));
		}
	}
}
