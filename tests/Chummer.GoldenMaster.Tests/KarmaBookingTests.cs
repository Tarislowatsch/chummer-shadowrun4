using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.Fixtures;
using static Chummer.GoldenMaster.Tests.FormHost;
using static Chummer.GoldenMaster.Tests.KarmaPurchaseTests;
using static Chummer.GoldenMaster.Tests.LearnedItems;
using static Chummer.GoldenMaster.Tests.LearningForm;
using static Chummer.GoldenMaster.Tests.SkillForms;

namespace Chummer.GoldenMaster.Tests
{
	// Karma purchases refused by the domain itself, without a form's check before them.
	[Collection(AppHost.Collection)]
	public class KarmaBookingTests
	{
		private const string ItemId = "item";
		private const int Price = 10;

		[Theory]
		[InlineData(10, 10, true)]
		[InlineData(9, 10, false)]
		[InlineData(0, 1, false)]
		[InlineData(-5, 0, true)]
		[InlineData(-5, 1, false)]
		public void WhatIsFreeNeedsNoKarma(int karma, int price, bool affordable)
		{
			Character character = new Character { Karma = karma };

			Assert.Equal(affordable, KarmaPurchase.CanAfford(character, price));
			Assert.Equal(affordable, KarmaPurchase.TryBook(character, price, "reason"));

			Assert.Equal(affordable ? karma - price : karma, character.Karma);
			if (affordable)
				Assert.Equal("reason", Expenses.Booked(character, 0, ExpenseType.Karma, -price, null).Reason);
			else
				Assert.Empty(character.ExpenseEntries);
		}

		[Fact]
		public void TheCallerCompletesTheUndo()
		{
			Character character = new Character { Karma = Price };

			Assert.True(KarmaPurchase.TryBook(character, Price, "reason", KarmaExpenseType.SkillSpec, ItemId, out ExpenseUndo undo));

			ExpenseLogEntry entry = Expenses.Booked(character, 0, ExpenseType.Karma, -Price, ItemId);
			Assert.Same(undo, entry.Undo);
			Assert.Equal(KarmaExpenseType.SkillSpec, undo.KarmaType);
		}

		[Theory]
		[InlineData(0, true)]
		[InlineData(-1, false)]
		public void AGradeNeedsItsPrice(int missing, bool raised)
		{
			Character character = new Character { MAGEnabled = true };
			int price = KarmaCost.Grade(character.Options, 1, true, false);
			character.Karma = price + missing;

			Assert.Equal(raised, KarmaPurchase.TryRaiseGrade(character, true, false));

			Assert.Equal(raised ? 1 : 0, character.InitiateGrade);
			Assert.Equal(raised ? 0 : price - 1, character.Karma);
			if (raised)
				Expenses.Booked(character, 0, ExpenseType.Karma, -price, character.InitiationGrades.Single().InternalId);
			else
			{
				Assert.Empty(character.InitiationGrades);
				Assert.Empty(character.ExpenseEntries);
			}
		}

		// A purchase whose karma is gone before the booking.
		private sealed class Refusal
		{
			internal string Fixture = Magician;
			internal Action<Character> Prepare = character => { };
			internal Action<Form> Buy;
			// Null: no dialog but the question.
			internal Func<Form, bool> Choose;
			// - the dialog that is open when the karma goes
			// - null: the question that follows every choice
			internal Type SpentIn;
		}

		private static readonly Dictionary<string, Refusal> Refusals = new Dictionary<string, Refusal>
		{
			{ "attribute", new Refusal { Buy = form => FormHost.Click(form, "cmdImproveBOD_Click") } },
			// Only the technomancer has a group that is still whole.
			{ "grouped skill", new Refusal { Fixture = Technomancer, Buy = form => FormHost.Click(Active(form, "Computer"), "cmdImproveSkill_Click") } },
			{ "knowledge skill", new Refusal { Buy = form => FormHost.Click(Knowledge(form, "Gaming"), "cmdImproveSkill_Click") } },
			{ "grouped specialization", new Refusal { Fixture = Technomancer, Buy = form => Specialize(Active(form, "Computer"), "Astral") } },
			{ "skill group", new Refusal { Buy = form => FormHost.Click(GroupControl(form, "Animal Husbandry"), "cmdImproveSkill_Click") } },
			{ "spell", new Refusal
				{
					Buy = form => FormHost.Click(form, "cmdAddSpell_Click"),
					Choose = dialog => PickSpell(dialog, "Manabolt"),
				} },
			{ "quickening", new Refusal
				{
					Prepare = character => AddSpell(character),
					Buy = form =>
					{
						Pick(form, "treSpells", CharacterOf(form).Spells.Last().InternalId);
						FormHost.Click(form, "cmdQuickenSpell_Click");
					},
					Choose = dialog => EquipmentForm.EnterNumber(dialog, 7),
				} },
			{ "complex form", new Refusal
				{
					Buy = form => FormHost.Click(form, "cmdAddComplexForm_Click"),
					Choose = dialog => PickProgram(dialog, "Empathy Software"),
				} },
			{ "complex form raise", new Refusal
				{
					Prepare = character => AddComplexForm(character, true),
					Buy = form => RaiseComplexForm(form, program => program.InternalId),
				} },
			{ "option raise", new Refusal
				{
					Prepare = character => AddComplexForm(character, true),
					Buy = form => RaiseComplexForm(form, program => program.Options.Single().InternalId),
				} },
			// The option asks for its text after the question.
			{ "option", new Refusal
				{
					Prepare = character => AddComplexForm(character, false),
					Buy = ClickAddOption,
					Choose = dialog => Pick<frmSelectProgramOption>(dialog, "lstOptions", "Limitation") || EnterText(dialog),
					SpentIn = typeof(frmSelectText),
				} },
			{ "martial art", new Refusal
				{
					Prepare = character => character.MartialArts.Clear(),
					Buy = form => FormHost.Click(form, "cmdAddMartialArt_Click"),
					Choose = dialog => Pick<frmSelectMartialArt>(dialog, "lstMartialArts", "Arnis De Mano"),
					SpentIn = typeof(frmSelectMartialArt),
				} },
			{ "martial art raise", new Refusal
				{
					Prepare = character => AddMartialArt(character, 1),
					Buy = form =>
					{
						OpenAndPick(form, "treMartialArts", "Arnis De Mano");
						FormHost.Click(form, "cmdImproveMartialArtsRating_Click");
					},
				} },
			{ "maneuver", new Refusal
				{
					Prepare = character => AddMartialArtWithManeuvers(character, 1, 0),
					Buy = form => FormHost.Click(form, "cmdAddManeuver_Click"),
					Choose = dialog => Pick<frmSelectMartialArtManeuver>(dialog, "lstManeuvers", "Clinch"),
					SpentIn = typeof(frmSelectMartialArtManeuver),
				} },
			{ "metamagic", new Refusal
				{
					Prepare = character => MagicKarmaTests.AddMetamagics(character, character.InitiateGrade),
					Buy = form => FormHost.Click(form, "cmdAddMetamagic_Click"),
					Choose = dialog => Pick<frmSelectMetamagic>(dialog, "lstMetamagic", "Quickening"),
					SpentIn = typeof(frmSelectMetamagic),
				} },
			{ "quality", new Refusal
				{
					Buy = form => FormHost.Click(form, "cmdAddQuality_Click"),
					Choose = dialog => PickQuality(dialog, "Toughness", "Positive"),
				} },
			{ "quality bought off", new Refusal
				{
					Prepare = character => OnlyQuality(character, "Weak Immune System"),
					Buy = form => BuyOff(form, CharacterOf(form).Qualities.Single().InternalId),
				} },
			{ "quality swap", new Refusal
				{
					Prepare = character => OnlyQuality(character, "Ambidextrous"),
					Buy = form => Swap(form, CharacterOf(form).Qualities.Single().InternalId),
					Choose = dialog => PickQuality(dialog, "Toughness", "Positive"),
				} },
			{ "focus", new Refusal
				{
					Prepare = character => AddFocus(character),
					Buy = form => Node(form, "treFoci", CharacterOf(form).Gear.Last().InternalId).Checked = true,
				} },
			{ "grade", new Refusal { Buy = form => FormHost.Click(form, "cmdImproveInitiation_Click") } },
			{ "group", new Refusal
				{
					Prepare = character => character.GroupMember = false,
					Buy = form => FormHost.ControlField<CheckBox>(form, "chkJoinGroup").Checked = true,
				} },
		};

		public static IEnumerable<object[]> RefusedPurchases()
		{
			return Refusals.Keys.Select(name => new object[] { name });
		}

		// - the form's own check has passed by then: only the booking can refuse
		// - the whole save is compared, without what the purchase should touch being named
		[Theory]
		[MemberData(nameof(RefusedPurchases))]
		public void ARefusedBookingChangesNothing(string name)
		{
			Refusal refusal = Refusals[name];
			Form form = null;
			bool spent = false;
			Action spend = () =>
			{
				CharacterOf(form).Karma = 0;
				spent = true;
			};
			FormHost.Result result = FormHost.Shared.OpenChecked(refusal.Fixture, (opened, character) =>
			{
				form = opened;
				character.Karma = 0;
				string before = EquipmentOutfit.Saved(character);
				character.Karma = 1000;
				// Posted: the next window to open runs it.
				if (refusal.Choose == null)
					form.BeginInvoke(spend);
				refusal.Buy(form);

				Assert.True(spent);
				Assert.Equal(before, EquipmentOutfit.Saved(character));
			}, dialog =>
			{
				if (dialog.GetType() == refusal.SpentIn)
					spend();
				bool answered = refusal.Choose != null && refusal.Choose(dialog);
				if (answered && refusal.SpentIn == null)
					form.BeginInvoke(spend);
				return answered;
			}, character =>
			{
				character.Options.ConfirmKarmaExpense = true;
				character.Options.ConfirmDelete = false;
				refusal.Prepare(character);
			}, new[] { FormHost.IDYES });

			Assert.DoesNotContain(Title("MessageTitle_NotEnoughKarma"), result.DialogTitles);
		}

		// Quickening changes nothing but the karma: only the form shows that the handler went on.
		[Fact]
		public void AQuickeningIsShownAndLeavesTheCharacterUnsaved()
		{
			Refusal quickening = Refusals["quickening"];
			FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				FormHost.SetClean(form);

				quickening.Buy(form);

				Assert.Equal(Price - 7, character.Karma);
				Assert.Equal((Price - 7).ToString(), FormHost.ControlField<ToolStripStatusLabel>(form, "tssKarma").Text);
				Assert.True(FormHost.IsDirty(form));
			}, quickening.Choose, character =>
			{
				character.Options.ConfirmKarmaExpense = true;
				character.Karma = Price;
				quickening.Prepare(character);
			}, new[] { FormHost.IDYES });
		}

		private static void RaiseComplexForm(Form form, Func<TechProgram, string> id)
		{
			Pick(form, "treComplexForms", id(CharacterOf(form).TechPrograms.Single()));
			FormHost.Click(form, "cmdImproveComplexForm_Click");
		}
	}
}
