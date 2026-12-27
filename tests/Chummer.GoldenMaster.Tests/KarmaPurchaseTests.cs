using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using Xunit;
using static Chummer.GoldenMaster.Tests.KarmaRaiseTests;
using static Chummer.GoldenMaster.Tests.KarmaUndoTests;

namespace Chummer.GoldenMaster.Tests
{
	// Spells, complex forms, martial arts, qualities and enemies for karma in career mode.
	[Collection(AppHost.Collection)]
	public class KarmaPurchaseTests
	{
		// None of these is a default or a rate of the other karma tests.
		private const int SpellRate = 53;
		private const int NewFormRate = 59;
		private const int FormRate = 61;
		private const int OptionRate = 67;
		private const int SkillsoftRate = 71;
		private const int ManeuverRate = 73;
		internal const int QualityRate = 79;
		private const string Skillsofts = "Skillsofts";

		// One purchase, run once per outcome.
		private sealed class Purchase
		{
			public string Fixture = Magician;
			public int Price;
			public Action<Character> Prepare;
			public Action<Form> Buy;
			// The dialog for the choice and its titles.
			public Func<Form, bool> Choose = dialog => false;
			public string[] Choice = { };
			// Whether too little karma is refused before the choice.
			public bool KarmaFirst;
			// Null: the purchase is never confirmed.
			public string Question;
			public string QuestionTitle = "MessageTitle_ConfirmKarmaExpense";
			public string Reason;
			public KarmaExpenseType Type;
			// Null: the purchase cannot be undone.
			public Func<Character, string> Id = character => null;
			// What the purchase changes and its value afterwards.
			public Func<Character, string> State;
			public string After;
			public Action<Character> Bought = character => { };

			public void Check()
			{
				foreach (Outcome outcome in Enum.GetValues(typeof(Outcome)))
				{
					if (outcome == Outcome.Declined && Question == null || outcome == Outcome.NotEnoughKarma && Price == 0)
						continue;
					string before = null;
					bool undone = false;
					FormHost.Result result = KarmaRaiseTests.Purchase(Fixture, outcome, Price, character =>
					{
						SetRates(character.Options);
						Prepare(character);
						before = State(character);
					}, Buy, character =>
					{
						Assert.Equal(After, State(character));
						Assert.Equal(Reason, character.ExpenseEntries.Last().Reason);
						undone = Id(character) != null;
						Bought(character);
					}, character => Assert.Equal(before, State(character)), Type, Id, Choose);

					Assert.Equal(Titles(outcome, undone), result.DialogTitles);
					if (Question != null && outcome != Outcome.NotEnoughKarma)
						AssertAsked(result, Question);
				}
			}

			private IEnumerable<string> Titles(Outcome outcome, bool undone)
			{
				IEnumerable<string> choice = Choice.Select(Title);
				if (outcome == Outcome.NotEnoughKarma)
					return (KarmaFirst ? new string[0] : choice).Concat(new[] { Title("MessageTitle_NotEnoughKarma") });
				if (Question != null)
					choice = choice.Concat(new[] { Title(QuestionTitle) });
				return undone ? choice.Concat(new[] { Title("MessageTitle_UndoExpense") }) : choice;
			}
		}

		// A ritual hangs on the last node of the tree.
		[Theory]
		[InlineData("Manabolt")]
		[InlineData("Ley Sight")]
		public void ASpell(string name)
		{
			LearnSpell("cmdAddSpell_Click", name, "Title_SelectSpell",
				dialog => PickSpell(dialog, name)).Check();
		}

		[Fact]
		public void ADesignedSpell()
		{
			LearnSpell("tsCreateSpell_Click", "Homemade", "Title_CreateSpell", dialog => FormHost.Confirm<frmCreateSpell>(dialog, () =>
			{
				FormHost.ControlField<TextBox>(dialog, "txtName").Text = "Homemade";
				FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = "Health";
			})).Check();
		}

		private static Purchase LearnSpell(string handler, string name, string choice, Func<Form, bool> choose)
		{
			return new Purchase
			{
				Price = SpellRate,
				Prepare = character => character.Spells.Clear(),
				Buy = form => FormHost.Click(form, handler),
				Choose = choose,
				Choice = new[] { choice },
				KarmaFirst = true,
				Question = Text("Message_ConfirmKarmaExpenseSpend", name, SpellRate),
				Reason = Title("String_ExpenseLearnSpell") + " " + name,
				Type = KarmaExpenseType.AddSpell,
				Id = character => character.Spells.Single().InternalId,
				State = character => Names(character.Spells.Select(spell => spell.Name)),
				After = name,
			};
		}

		// The question names the text, the expense does not.
		[Fact]
		public void ASpellWithAText()
		{
			const string name = "Corrode [Object]";
			Purchase purchase = LearnSpell("cmdAddSpell_Click", name, "Title_SelectSpell",
				dialog => PickSpell(dialog, name) || EnterText(dialog));
			purchase.Choice = new[] { "Title_SelectSpell", "Title_SelectText" };
			purchase.Question = Text("Message_ConfirmKarmaExpenseSpend", name + " (Test)", SpellRate);
			purchase.Check();
		}

		// Only a spell that was bought brings the choice back.
		[Theory]
		[InlineData(FormHost.IDYES, "Manabolt", 2)]
		[InlineData(FormHost.IDNO, "", 1)]
		public void ASpellAndAnother(int button, string learned, int choices)
		{
			bool chosen = false;
			FormHost.Result result = FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				FormHost.Click(form, "cmdAddSpell_Click");
				Assert.Equal(learned, Names(character.Spells.Select(spell => spell.Name)));
			}, dialog => !chosen && (chosen = FormHost.Confirm<frmSelectSpell>(dialog,
				() => Pick(dialog, "treSpells", "Manabolt"), "cmdOKAdd_Click")), character =>
			{
				SetRates(character.Options);
				character.Options.ConfirmKarmaExpense = true;
				character.Karma = 2 * SpellRate;
				character.Spells.Clear();
			}, new[] { button });
			Assert.Equal(choices, result.DialogTitles.Count(title => title == Title("Title_SelectSpell")));
		}

		// The user names the price.
		[Fact]
		public void AQuickenedSpell()
		{
			string name = null, id = null;
			new Purchase
			{
				Price = 7,
				Prepare = character =>
				{
					Spell spell = AddSpell(character);
					name = spell.DisplayName;
					id = spell.InternalId;
				},
				Buy = form =>
				{
					Pick(form, "treSpells", id);
					FormHost.Click(form, "cmdQuickenSpell_Click");
				},
				Choose = dialog => FormHost.Confirm<frmSelectNumber>(dialog, () => ((frmSelectNumber)dialog).SelectedValue = 7),
				Choice = new[] { "Title_SelectNumber" },
				Question = Text("Message_ConfirmKarmaExpenseQuickeningMetamagic", 7, "Manabolt"),
				Reason = Title("String_ExpenseQuickenMetamagic") + " Manabolt",
				Type = KarmaExpenseType.QuickeningMetamagic,
				Id = character => "",
				State = character => Names(character.Spells.Select(spell => spell.Name)),
				After = "Manabolt",
			}.Check();
			Assert.Equal("Manabolt", name);
		}

		// The option prices every complex form like a spell, a skillsoft too.
		public static readonly TheoryData<string, bool, int> NewComplexForms = new TheoryData<string, bool, int>
		{
			{ "Analyze", false, NewFormRate },
			{ "Knowsoft", false, SkillsoftRate },
			{ "Analyze", true, SpellRate },
			{ "Knowsoft", true, SpellRate },
		};

		[Theory]
		[MemberData(nameof(NewComplexForms))]
		public void AComplexForm(string name, bool likeSpells, int price)
		{
			bool asksForText = name == "Knowsoft";
			new Purchase
			{
				Fixture = Technomancer,
				Price = price,
				Prepare = character =>
				{
					character.Options.AlternateComplexFormCost = likeSpells;
					character.TechPrograms.Clear();
				},
				Buy = form => FormHost.Click(form, "cmdAddComplexForm_Click"),
				Choose = dialog => FormHost.Confirm<frmSelectProgram>(dialog, () => Pick(dialog, "trePrograms", name)) || EnterText(dialog),
				Choice = asksForText ? new[] { "Title_SelectProgram", "Title_SelectText" } : new[] { "Title_SelectProgram" },
				Question = Text("Message_ConfirmKarmaExpenseSpend", name, price),
				Reason = Title("String_ExpenseLearnComplexForm") + " " + name,
				Type = KarmaExpenseType.AddComplexForm,
				Id = character => character.TechPrograms.Single().InternalId,
				State = character => Names(character.TechPrograms.Select(program => program.Name)),
				After = name,
			}.Check();
		}

		// A form is raised from 4, an option from 1.
		public static readonly TheoryData<string, bool, int, int> ComplexFormRaises = new TheoryData<string, bool, int, int>
		{
			{ "Common Use", false, 5 * FormRate, 6 * FormRate },
			{ Skillsofts, false, SkillsoftRate, SkillsoftRate },
			{ "Common Use", true, OptionRate, OptionRate },
			{ Skillsofts, true, SkillsoftRate, SkillsoftRate },
		};

		[Theory]
		[MemberData(nameof(ComplexFormRaises))]
		public void AComplexFormRaise(string category, bool option, int price, int nextPrice)
		{
			int rating = option ? 1 : 4;
			string name = option ? "Armor Piercing" : "Attack";
			Form form = null;
			new Purchase
			{
				Fixture = Technomancer,
				Price = price,
				Prepare = character =>
				{
					AddComplexForm(character, true);
					character.TechPrograms.Single().Category = category;
				},
				Buy = opened =>
				{
					form = opened;
					TechProgram program = Of(form).TechPrograms.Single();
					OpenAndPick(form, "treComplexForms", option ? program.Options.Single().InternalId : program.InternalId);
					AssertTooltip(form, "cmdImproveComplexForm", rating + 1, price);
					FormHost.Click(form, "cmdImproveComplexForm_Click");
				},
				Question = Text("Message_ConfirmKarmaExpense", name, rating + 1, price),
				Reason = Title("String_ExpenseComplexForm" + (option ? "Option" : "")) + " " + name + " " + rating + " -> " + (rating + 1),
				Type = option ? KarmaExpenseType.ImproveComplexFormOption : KarmaExpenseType.ImproveComplexForm,
				Id = character => option ? character.TechPrograms.Single().Options.Single().InternalId
					: character.TechPrograms.Single().InternalId,
				Bought = character => AssertTooltip(form, "cmdImproveComplexForm", rating + 2, nextPrice),
				State = character => character.TechPrograms.Single().Rating + "/" + character.TechPrograms.Single().Options.Single().Rating,
				After = option ? "4/2" : "5/1",
			}.Check();
		}

		[Theory]
		[InlineData("Common Use", OptionRate)]
		[InlineData(Skillsofts, SkillsoftRate)]
		public void AComplexFormOption(string category, int price)
		{
			new Purchase
			{
				Fixture = Technomancer,
				Price = price,
				Prepare = character =>
				{
					AddComplexForm(character, false);
					character.TechPrograms.Single().Category = category;
				},
				Buy = form =>
				{
					Pick(form, "treComplexForms", Of(form).TechPrograms.Single().InternalId);
					FormHost.Click(form, "tsAddComplexFormOption_Click");
				},
				Choose = dialog => FormHost.Confirm<frmSelectProgramOption>(dialog, () => Choose(dialog, "lstOptions", "Optimization")),
				Choice = new[] { "Title_SelectProgramOption" },
				Question = Text("Message_ConfirmKarmaExpenseComplexFormOption", price),
				Reason = Title("String_ExpenseAddComplexFormOption") + " Optimization",
				Type = KarmaExpenseType.AddComplexFormOption,
				Id = character => character.TechPrograms.Single().Options.Single().InternalId,
				State = character => Names(character.TechPrograms.Single().Options.Select(option => option.Name)),
				After = "Optimization",
			}.Check();
		}

		[Fact]
		public void AMartialArt()
		{
			new Purchase
			{
				Price = 5 * QualityRate,
				Prepare = character => character.MartialArts.Clear(),
				Buy = form => FormHost.Click(form, "cmdAddMartialArt_Click"),
				Choose = dialog => FormHost.Confirm<frmSelectMartialArt>(dialog, () => Choose(dialog, "lstMartialArts", "Arnis De Mano")),
				Choice = new[] { "Title_SelectMartialArt" },
				KarmaFirst = true,
				Reason = Title("String_ExpenseLearnMartialArt") + " Arnis De Mano",
				Type = KarmaExpenseType.AddMartialArt,
				Id = character => "Arnis De Mano",
				State = character => Names(character.MartialArts.Select(art => art.Name)),
				After = "Arnis De Mano",
			}.Check();
		}

		// Every rating costs the same.
		[Theory]
		[InlineData(1)]
		[InlineData(2)]
		public void AMartialArtRaise(int rating)
		{
			Form form = null;
			new Purchase
			{
				Price = 5 * QualityRate,
				Prepare = character => AddMartialArt(character, rating),
				Buy = opened =>
				{
					form = opened;
					OpenAndPick(form, "treMartialArts", "Arnis De Mano");
					AssertTooltip(form, "cmdImproveMartialArtsRating", rating + 1, 5 * QualityRate);
					FormHost.Click(form, "cmdImproveMartialArtsRating_Click");
				},
				Question = Text("Message_ConfirmKarmaExpense", "Arnis De Mano", rating + 1, 5 * QualityRate),
				Reason = Title("String_ExpenseMartialArt") + " Arnis De Mano " + rating + " -> " + (rating + 1),
				Type = KarmaExpenseType.ImproveMartialArt,
				Id = character => "Arnis De Mano",
				Bought = character => AssertTooltip(form, "cmdImproveMartialArtsRating", rating + 2, 5 * QualityRate),
				State = character => character.MartialArts.Single().Rating.ToString(),
				After = (rating + 1).ToString(),
			}.Check();
		}

		[Fact]
		public void AManeuver()
		{
			new Purchase
			{
				Price = ManeuverRate,
				Prepare = character =>
				{
					AddMartialArt(character, 1);
					character.MartialArtManeuvers.Clear();
				},
				Buy = form => FormHost.Click(form, "cmdAddManeuver_Click"),
				Choose = dialog => FormHost.Confirm<frmSelectMartialArtManeuver>(dialog, () => Choose(dialog, "lstManeuvers", "Clinch")),
				Choice = new[] { "Title_SelectMartialArtManeuver" },
				KarmaFirst = true,
				Reason = Title("String_ExpenseLearnManeuver") + " Clinch",
				Type = KarmaExpenseType.AddMartialArtManeuver,
				Id = character => character.MartialArtManeuvers.Single().InternalId,
				State = character => Names(character.MartialArtManeuvers.Select(maneuver => maneuver.Name)),
				After = "Clinch",
			}.Check();
		}

		// A negative one brings no karma, a free one asks nothing.
		[Theory]
		[InlineData("Toughness", false, 10 * QualityRate)]
		[InlineData("Toughness", true, 0)]
		[InlineData("Weak Immune System", false, 0)]
		public void AQuality(string name, bool free, int price)
		{
			bool negative = name == "Weak Immune System";
			string kind = negative ? "Negative" : "Positive";
			new Purchase
			{
				Price = price,
				Prepare = character => character.Qualities.Clear(),
				Buy = form => FormHost.Click(form, "cmdAddQuality_Click"),
				Choose = dialog => PickQuality(dialog, name, kind, free),
				Choice = new[] { "Title_SelectQuality" },
				Question = negative ? Title("Message_AddNegativeQuality")
					: free ? null : Text("Message_ConfirmKarmaExpenseSpend", name, price),
				QuestionTitle = negative ? "MessageTitle_AddNegativeQuality" : "MessageTitle_ConfirmKarmaExpense",
				Reason = Title("String_ExpenseAdd" + kind + "Quality") + " " + name,
				Type = KarmaExpenseType.AddQuality,
				Id = character => character.Qualities.Last().InternalId,
				State = character => Names(QualityNames(character)),
				After = name,
			}.Check();
		}

		// A metatype's own quality asks only the general delete question, switched off here.
		[Theory]
		[InlineData(QualitySource.Selected)]
		[InlineData(QualitySource.MetatypeRemovable)]
		public void ANegativeQualityBoughtOff(QualitySource source)
		{
			const string name = "Weak Immune System";
			string id = null;
			new Purchase
			{
				Price = 5 * QualityRate,
				Prepare = character =>
				{
					character.Options.ConfirmDelete = false;
					id = OnlyQuality(character, name, source);
				},
				Buy = form => BuyOff(form, id),
				Question = source == QualitySource.Selected ? Text("Message_ConfirmKarmaExpenseRemove", name, 5 * QualityRate) : null,
				Reason = Title("String_ExpenseRemoveNegativeQuality") + " " + name,
				Type = KarmaExpenseType.RemoveQuality,
				Id = character => name,
				State = character => Names(QualityNames(character)),
				After = "",
			}.Check();
		}

		// The text comes back without asking for it again.
		[Fact]
		public void AnUndoneBuyOffKeepsTheText()
		{
			const string name = "Allergy (Common, Mild)";
			string id = null;
			FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				BuyOff(form, id);
				Assert.Empty(character.Qualities);
				Assert.DoesNotContain(character.Improvements, entry => entry.SourceName == id);

				UndoLastExpense(form, character);

				Quality quality = character.Qualities.Single();
				Assert.Equal(name + "/Dust", quality.Name + "/" + quality.Extra);
				Assert.Single(character.Improvements, entry => entry.SourceName == quality.InternalId);
			}, dialog => false, character =>
			{
				SetRates(character.Options);
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 10 * QualityRate;
				id = OnlyQuality(character, name, QualitySource.Selected, "Dust");
				Assert.Single(character.Improvements, entry => entry.SourceName == id);
			}, new[] { FormHost.IDYES });
		}

		// - a swap has no undo
		// - the price is the difference in BP, a cheaper positive quality is free
		// - the last row: the dialog wrongly offers the other kind too
		[Theory]
		[InlineData("Ambidextrous", "Toughness", "Positive", 5)]
		[InlineData("Toughness", "Ambidextrous", "Positive", 0)]
		[InlineData("Bad Luck", "Weak Immune System", "Negative", 15)]
		[InlineData("Bad Luck", "Ambidextrous", "Positive", 25)]
		public void AQualitySwap(string old, string name, string kind, int points)
		{
			string id = null;
			new Purchase
			{
				Price = points * QualityRate,
				Prepare = character => id = OnlyQuality(character, old),
				Buy = form => Swap(form, id),
				Choose = dialog => PickQuality(dialog, name, kind),
				Choice = new[] { "Title_SelectQuality" },
				Question = Text("Message_QualitySwap", old, name),
				Reason = Text("String_ExpenseSwap" + kind + "Quality", old, name),
				State = character => Names(QualityNames(character)),
				After = name,
			}.Check();
		}

		// Undoing an earned entry can leave the character with less than none.
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AFreeQualityNeedsNoKarma(bool swapped)
		{
			string id = null;
			FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				if (swapped)
					Swap(form, id);
				else
					FormHost.Click(form, "cmdAddQuality_Click");
				Assert.Equal("Ambidextrous", QualityNames(character).Last());
				Assert.Equal(-3, character.Karma);
			}, dialog => PickQuality(dialog, "Ambidextrous", "Positive", !swapped), character =>
			{
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = -3;
				id = OnlyQuality(character, "Toughness");
			});
		}

		[Theory]
		[InlineData("Ambidextrous", "Toughness", "Positive", "Beidhändigkeit", "Zähigkeit")]
		[InlineData("Bad Luck", "Weak Immune System", "Negative", "Unglück", "Schwaches Immunsystem")]
		public void ASwapAsksWithTheTranslatedNames(string old, string name, string kind, string shownOld, string shownNew)
		{
			string question = TranslatedLoad.InLanguage<GermanForm>("de", worker => worker.AskedForSwap(old, name, kind)).Single();
			Assert.Contains(shownOld, question);
			Assert.Contains(shownNew, question);
		}

		public sealed class GermanForm : LanguageWorker
		{
			public string[] AskedForSwap(string old, string name, string kind)
			{
				string id = null;
				return FormHost.Shared.OpenChecked(Magician, (form, character) => Swap(form, id),
					dialog => PickQuality(dialog, name, kind), character =>
					{
						character.Options.ConfirmKarmaExpense = true;
						character.Karma = 1000;
						id = OnlyQuality(character, old);
					}).DialogTexts.Skip(1).ToArray();
			}
		}

		// Trading down is neither asked nor booked.
		[Fact]
		public void ASwapForAWorseNegativeQuality()
		{
			string id = null;
			FormHost.Result result = FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				int entries = character.ExpenseEntries.Count;
				Swap(form, id);
				Assert.Equal(new[] { "Bad Luck" }, QualityNames(character));
				Assert.Equal(0, character.Karma);
				Assert.Equal(entries, character.ExpenseEntries.Count);
			}, dialog => PickQuality(dialog, "Bad Luck", "Negative"), character =>
			{
				SetRates(character.Options);
				character.Options.ConfirmKarmaExpense = true;
				character.Karma = 0;
				id = OnlyQuality(character, "Weak Immune System");
			});
			Assert.Equal(new[] { Title("Title_SelectQuality") }, result.DialogTitles);
		}

		[Fact]
		public void AManualExpense()
		{
			new Purchase
			{
				Price = 7,
				Prepare = character => { },
				Buy = form => FormHost.Click(form, "cmdKarmaSpent_Click"),
				Choose = dialog => FormHost.Confirm<frmExpense>(dialog, () =>
				{
					FormHost.ControlField<NumericUpDown>(dialog, "nudAmount").Value = 7;
					FormHost.ControlField<TextBox>(dialog, "txtDescription").Text = "Bribe";
				}),
				Choice = new[] { "Title_Expense_Karma" },
				Reason = "Bribe",
				Type = KarmaExpenseType.ManualSubtract,
				Id = character => "",
				State = character => "",
				After = "",
			}.Check();
		}

		// - No removes the enemy without paying, only Yes needs the karma
		// - the enemy has 7 points
		// - the removal has no undo
		[Theory]
		[InlineData(FormHost.IDNO, 0, true, false)]
		[InlineData(FormHost.IDYES, 7 * QualityRate, true, true)]
		[InlineData(FormHost.IDYES, 7 * QualityRate - 1, false, false)]
		public void AnEnemy(int button, int karma, bool removed, bool paid)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Magician, (form, character) =>
			{
				int entries = character.ExpenseEntries.Count;
				FormHost.Click(FormHost.ControlField<Panel>(form, "panEnemies").Controls[0], "cmdDelete_Click");

				Assert.Equal(removed ? 0 : 1, character.Contacts.Count);
				Assert.Equal(paid ? 0 : karma, character.Karma);
				if (paid)
					Assert.Equal(Title("String_ExpenseRemoveEnemy") + " A",
						Expenses.Booked(character, entries, ExpenseType.Karma, -karma, null).Reason);
				else
					Assert.Equal(entries, character.ExpenseEntries.Count);
			}, dialog => false, character =>
			{
				SetRates(character.Options);
				character.Options.ConfirmDelete = false;
				character.Options.ConfirmKarmaExpense = true;
				character.Karma = karma;
				character.Contacts.Clear();
				character.Contacts.Add(RowDeleteTests.Enemy(character));
			}, new[] { button });

			string[] titles = { Title("MessageTitle_ConfirmKarmaExpense"), Title("MessageTitle_NotEnoughKarma") };
			Assert.Equal(removed ? titles.Take(1) : titles, result.DialogTitles);
			AssertAsked(result, Text("Message_ConfirmKarmaExpenseEnemy", 7 * QualityRate));
		}

		internal static void SetRates(CharacterOptions options)
		{
			options.KarmaSpell = SpellRate;
			options.KarmaNewComplexForm = NewFormRate;
			options.KarmaImproveComplexForm = FormRate;
			options.KarmaComplexFormOption = OptionRate;
			options.KarmaComplexFormSkillsoft = SkillsoftRate;
			options.KarmaManeuver = ManeuverRate;
			options.KarmaQuality = QualityRate;
			options.AlternateComplexFormCost = false;
		}

		private static string OnlyQuality(Character character, string name,
			QualitySource source = QualitySource.Selected, string text = "")
		{
			character.Qualities.Clear();
			return AddQuality(character, name, source, text).InternalId;
		}

		private static void BuyOff(Form form, string id)
		{
			Pick(form, "treQualities", id);
			FormHost.Click(form, "cmdDeleteQuality_Click");
		}

		private static void Swap(Form form, string id)
		{
			Pick(form, "treQualities", id);
			FormHost.Click(form, "cmdSwapQuality_Click");
		}

		// The dialog opens with the category used last.
		internal static bool PickQuality(Form dialog, string name, string kind, bool free = false)
		{
			return FormHost.Confirm<frmSelectQuality>(dialog, () =>
			{
				FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = kind;
				Choose(dialog, "lstQualities", name);
				FormHost.ControlField<CheckBox>(dialog, "chkFree").Checked = free;
			});
		}

		// A tree on a tab nobody opened raises no AfterSelect.
		internal static void OpenAndPick(Form form, string tree, string tag)
		{
			KarmaTooltipTests.OpenTab(FormHost.ControlField<TreeView>(form, tree));
			Pick(form, tree, tag);
		}

		private static void AssertTooltip(Form form, string button, int next, int price)
		{
			Assert.Equal(KarmaTooltipTests.Improve(next, price), KarmaTooltipTests.Tooltip(form, button));
		}

		private static string Names(IEnumerable<string> names)
		{
			return string.Join(", ", names);
		}
	}
}
