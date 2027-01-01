using System;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Karma purchases refused by the domain itself, without a form's check before them.
	[Collection(AppHost.Collection)]
	public class KarmaBookingTests
	{
		private const string Career = @"Another Rainy Night\Thomas McAllister.chum";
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

		[Fact]
		public void AMetamagicRefusedAfterItsChoiceLeavesNoBonus()
		{
			AssertNothingKept("cmdAddMetamagic_Click", character =>
			{
				character.Metamagics.Clear();
				for (int i = 0; i < character.InitiateGrade; i++)
					character.Metamagics.Add(new Metamagic(character));
				character.Options.KarmaMetamagic = Price;
			}, (dialog, spend) => FormHost.Confirm<frmSelectMetamagic>(dialog, () =>
			{
				FormHost.ControlField<ListBox>(dialog, "lstMetamagic").SelectedValue = "Quickening";
				spend();
			}));
		}

		// The option asks for a text after the price was checked.
		[Fact]
		public void AnOptionRefusedAfterItsTextLeavesNoBonus()
		{
			AssertNothingKept("tsAddComplexFormOption_Click", character =>
			{
				character.TechPrograms.Clear();
				character.TechPrograms.Add(new TechProgram(character) { Name = "Attack", Category = "Hacking", Capacity = "4", Rating = 4 });
				character.Options.KarmaComplexFormOption = Price;
			}, (dialog, spend) => FormHost.Confirm<frmSelectProgramOption>(dialog,
				() => FormHost.ControlField<ListBox>(dialog, "lstOptions").SelectedValue = "Limitation")
				|| FormHost.Confirm<frmSelectText>(dialog, () =>
				{
					FormHost.ControlField<TextBox>(dialog, "txtValue").Text = "Test";
					spend();
				}));
		}

		// Spending the karma while a dialog is open gets past the form's own check.
		private static void AssertNothingKept(string handler, Action<Character> prepare, Func<Form, Action, bool> answer)
		{
			Character buyer = null;
			bool spent = false;
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				TreeView programs = FormHost.ControlField<TreeView>(form, "treComplexForms");
				programs.SelectedNode = FormHost.Nodes(programs.Nodes).SingleOrDefault(node => node.Level == 1);
				int entries = character.ExpenseEntries.Count, metamagics = character.Metamagics.Count;
				string[] improvements = character.Improvements.Select(improvement => improvement.SourceName).ToArray();

				FormHost.Click(form, handler);

				Assert.True(spent);
				Assert.Equal(0, character.Karma);
				Assert.Equal(entries, character.ExpenseEntries.Count);
				Assert.Equal(metamagics, character.Metamagics.Count);
				Assert.Empty(character.TechPrograms.SelectMany(program => program.Options));
				Assert.Equal(improvements, character.Improvements.Select(improvement => improvement.SourceName));
			}, dialog => answer(dialog, () =>
			{
				buyer.Karma = 0;
				spent = true;
			}), character =>
			{
				buyer = character;
				character.Karma = Price;
				prepare(character);
			}, new[] { FormHost.IDYES });
		}
	}
}
