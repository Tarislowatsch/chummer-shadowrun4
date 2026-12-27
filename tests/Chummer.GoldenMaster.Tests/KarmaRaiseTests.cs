using System;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Raising attributes, skills and skill groups for karma in career mode.
	[Collection(AppHost.Collection)]
	public class KarmaRaiseTests
	{
		internal const string Magician = @"Another Rainy Night\Thomas McAllister.chum";
		internal const string Technomancer =
			@"Horizon Adventures\Columbian Subterfuge\Nahimana Three-Fires.chum";
		// - every rate differs from the others and from its default
		// - a price read from the wrong option shows
		private const int AttributeRate = 3;
		private const int NewSkillRate = 5;
		internal const int SkillRate = 7;
		internal const int NewKnowledgeRate = 11;
		private const int KnowledgeRate = 13;
		internal const int SpecializationRate = 17;
		private const int NewGroupRate = 19;
		private const int GroupRate = 23;

		// - NotEnoughKarma holds one karma less than the price
		// - Accepted holds the exact price, then undoes the purchase
		public enum Outcome { NotEnoughKarma, Declined, Accepted }

		public enum Setup { None, BaseBonus, MetatypeMinimum, ShownValue, ShownValueWithoutLoss, EssenceLoss }

		// The columns after the setup: the value the raise shows next, then its price.
		public static readonly TheoryData<string, string, Setup, int, int> AttributeRaises = new TheoryData<string, string, Setup, int, int>
		{
			{ Magician, "BOD", Setup.None, 4, 12 },
			{ Magician, "AGI", Setup.None, 5, 15 },
			{ Magician, "REA", Setup.None, 5, 15 },
			{ Magician, "STR", Setup.None, 4, 12 },
			{ Magician, "CHA", Setup.None, 5, 15 },
			{ Magician, "INT", Setup.None, 6, 18 },
			{ Magician, "LOG", Setup.None, 6, 18 },
			{ Magician, "WIL", Setup.None, 6, 18 },
			{ Magician, "EDG", Setup.None, 5, 15 },
			{ Magician, "MAG", Setup.None, 9, 27 },
			{ Technomancer, "RES", Setup.None, 8, 24 },
			// A base bonus counts as part of the value.
			{ Magician, "BOD", Setup.BaseBonus, 5, 15 },
			// The human EDG minimum is 2, the BOD minimum 1.
			{ Magician, "EDG", Setup.MetatypeMinimum, 5, 12 },
			{ Magician, "BOD", Setup.MetatypeMinimum, 4, 12 },
			// The metatype option leaves MAG alone.
			{ Magician, "MAG", Setup.MetatypeMinimum, 9, 27 },
			// An essence loss of 2 lowers the shown value only with the option.
			{ Magician, "MAG", Setup.EssenceLoss, 9, 27 },
			{ Magician, "MAG", Setup.ShownValue, 7, 21 },
			{ Technomancer, "RES", Setup.ShownValue, 6, 18 },
			{ Magician, "MAG", Setup.ShownValueWithoutLoss, 9, 27 },
		};

		[Theory]
		[MemberData(nameof(AttributeRaises))]
		public void AnAttributeRaise(string fixture, string name, Setup setup, int next, int price)
		{
			AssertRaise(fixture, "Attribute", Title("String_Attribute" + name + "Short"), next, price,
				character => Prepare(character, setup), form => FormHost.Click(form, "cmdImprove" + name + "_Click"),
				character => character.GetAttribute(name).Value, KarmaExpenseType.ImproveAttribute, name);
		}

		// The magician's share of a mystic adept's MAG may grow with it.
		[Fact]
		public void AMagRaiseLiftsTheMysticAdeptShare()
		{
			NumericUpDown share = null;
			Spend(Magician, Outcome.Accepted, 27, character =>
			{
				Prepare(character, Setup.None);
				character.AdeptEnabled = true;
			}, form =>
			{
				FormHost.Click(form, "cmdImproveMAG_Click");
				share = FormHost.ControlField<NumericUpDown>(form, "nudMysticAdeptMAGMagician");
			}, character => Assert.Equal(character.MAG.TotalValue, share.Maximum),
			character => Assert.Equal(character.MAG.TotalValue, share.Maximum), KarmaExpenseType.ImproveAttribute, "MAG");
		}

		// A lost source of a higher maximum leaves the value above it: the raise would book past it.
		[Theory]
		[InlineData(0)]
		[InlineData(1)]
		public void AnAttributeAtOrAboveItsMaximumOffersNoRaise(int above)
		{
			string[] names = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL", "EDG" };
			bool[] enabled = null;
			FormHost.Shared.OpenChecked(Magician, (form, character) => enabled = names
				.Select(name => FormHost.ControlField<Button>(form, "cmdImprove" + name).Enabled).ToArray(),
				loaded: character =>
				{
					foreach (string name in names)
						character.GetAttribute(name).Value = character.GetAttribute(name).TotalMaximum + above;
				});
			Assert.Equal(new bool[names.Length], enabled);
		}

		// - a free spirit's MAG is the maximum of every other attribute, after the undo too
		// - a human keeps its own maxima: 6, EDG 7
		// - the free spirit starts with maxima at MAG 8: the undo shows the state before
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AFreeSpiritsMaximaFollowItsMag(bool freeSpirit)
		{
			string[] others = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL", "EDG", "ESS" };
			Func<string, int, int> maximum = (name, mag) => freeSpirit ? mag : name == "EDG" ? 7 : 6;
			Spend(Magician, Outcome.Accepted, 27, character =>
			{
				Prepare(character, Setup.None);
				if (!freeSpirit)
					return;
				character.Metatype = "Free Spirit";
				character.FollowFreeSpiritMaxima();
				Assert.Equal(8, character.BOD.MetatypeMaximum);
			}, form => FormHost.Click(form, "cmdImproveMAG_Click"),
			character => Assert.All(others, name
				=> Assert.Equal(maximum(name, 9), character.GetAttribute(name).MetatypeMaximum)),
			character => Assert.All(others, name
				=> Assert.Equal(maximum(name, 8), character.GetAttribute(name).MetatypeMaximum)),
			KarmaExpenseType.ImproveAttribute, "MAG");
		}

		public enum Trait { None, Uneducated, Uncouth, Infirm, Aptitude }

		public static readonly TheoryData<string, string, Trait, int, int> ActiveSkillRaises = new TheoryData<string, string, Trait, int, int>
		{
			// Rating 0 costs the flat rate.
			{ Magician, "Dodge", Trait.None, 0, NewSkillRate },
			{ Magician, "Perception", Trait.None, 4, 5 * SkillRate },
			{ Magician, "Assensing", Trait.None, 5, 6 * SkillRate },
			// A raise past 6 costs double.
			{ Magician, "Medicine", Trait.Aptitude, 6, 7 * SkillRate * 2 },
			{ Magician, "Chemistry", Trait.Uneducated, 4, 5 * SkillRate * 2 },
			{ Magician, "Instruction", Trait.Uncouth, 4, 5 * SkillRate * 2 },
			{ Magician, "Perception", Trait.Infirm, 4, 5 * SkillRate * 2 },
			// Each trait doubles only its own category.
			{ Magician, "Perception", Trait.Uneducated, 4, 5 * SkillRate },
			{ Magician, "Chemistry", Trait.Uncouth, 4, 5 * SkillRate },
			{ Magician, "Instruction", Trait.Infirm, 4, 5 * SkillRate },
		};

		[Theory]
		[MemberData(nameof(ActiveSkillRaises))]
		public void AnActiveSkillRaise(string fixture, string name, Trait trait, int rating, int price)
		{
			AssertRaise(fixture, "ActiveSkill", name, rating + 1, price, character => Prepare(character, trait, name),
				form => FormHost.Click(Active(form, name), "cmdImproveSkill_Click"),
				character => Skill(character, name).Rating, KarmaExpenseType.ImproveSkill, name);
		}

		// - a grouped skill asks to break its group first
		// - its group mates keep the group rating
		// - the undo restores the group only with the regrouping option
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AGroupedSkillRaiseBreaksTheGroup(bool regroup)
		{
			string[] mates = { "Data Search", "Hardware", "Software" };
			Spend(Technomancer, Outcome.Accepted, 6 * SkillRate, character =>
			{
				Prepare(character, Setup.None);
				character.Options.AllowSkillRegrouping = regroup;
			}, form => FormHost.Click(Active(form, "Computer"), "cmdImproveSkill_Click"),
			character =>
			{
				Assert.Equal(6, Skill(character, "Computer").Rating);
				Assert.All(mates, mate => Assert.Equal(5, Skill(character, mate).Rating));
				Assert.All(mates, mate => Assert.False(Skill(character, mate).IsGrouped));
				Assert.True(Group(character, "Electronics").Broken);
			},
			character =>
			{
				Assert.Equal(5, Skill(character, "Computer").Rating);
				Assert.Equal(!regroup, Group(character, "Electronics").Broken);
				Assert.Equal(regroup ? 5 : 0, Group(character, "Electronics").Rating);
			},
			KarmaExpenseType.ImproveSkill, "Computer", "MessageTitle_BreakSkillGroup");
		}

		// - the confirmation comes first: declining the break leaves the karma
		// - a declined specialization falls back to none
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void ADeclinedBreakKeepsTheGroup(bool specialize)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Technomancer, (form, character) =>
			{
				if (specialize)
					Specialize(Active(form, "Computer"), "Astral");
				else
					FormHost.Click(Active(form, "Computer"), "cmdImproveSkill_Click");

				Assert.Equal(6 * SkillRate, character.Karma);
				Assert.Equal(5, Skill(character, "Computer").Rating);
				Assert.Equal("", Skill(character, "Computer").Specialization);
				Assert.False(Group(character, "Electronics").Broken);
				Assert.Equal(5, Group(character, "Electronics").Rating);
			}, dialog => false, character =>
			{
				Prepare(character, Setup.None);
				character.Options.ConfirmKarmaExpense = false;
				character.Options.KarmaSpecialization = SpecializationRate;
				character.Karma = 6 * SkillRate;
			});

			Assert.Equal(new[] { Title("MessageTitle_BreakSkillGroup") }, result.DialogTitles);
		}

		// - an ungrouped skill of an intact group breaks it without asking
		// - the undo restores it: every skill of the group is back at 0
		[Fact]
		public void AnUngroupedSkillRaiseBreaksItsGroup()
		{
			Spend(Magician, Outcome.Accepted, NewSkillRate, character => Prepare(character, Setup.None),
				form => FormHost.Click(Active(form, "Con"), "cmdImproveSkill_Click"),
				character => Assert.True(Group(character, "Influence").Broken),
				character => Assert.False(Group(character, "Influence").Broken),
				KarmaExpenseType.ImproveSkill, "Con");
		}

		// - with the option, equal ratings restore a broken group
		// - the undo leaves the rating unequal again
		// - a group regroups up to its maximum of 6
		// - 7 or a specialization keeps it broken: 7 needs Aptitude on every skill
		public enum Blocker { None, Six, Seven, Specialization }

		[Theory]
		[InlineData(true, Blocker.None)]
		[InlineData(false, Blocker.None)]
		[InlineData(true, Blocker.Six)]
		[InlineData(true, Blocker.Seven)]
		[InlineData(true, Blocker.Specialization)]
		public void ARaiseToEqualRatingsRegroups(bool regroup, Blocker blocker)
		{
			int rating = blocker == Blocker.Six ? 6 : blocker == Blocker.Seven ? 7 : 3;
			bool regroups = regroup && (blocker == Blocker.None || blocker == Blocker.Six);
			Spend(Magician, Outcome.Accepted, rating * SkillRate * (rating > 6 ? 2 : 1), character =>
			{
				Prepare(character, Setup.None);
				character.Options.AllowSkillRegrouping = regroup;
				if (blocker == Blocker.Seven)
					foreach (string skill in new[] { "Banishing", "Binding", "Summoning" })
						Aptitude(character, skill);
				Skill(character, "Banishing").Rating = rating;
				Skill(character, "Summoning").Rating = rating;
				Skill(character, "Binding").Rating = rating - 1;
				if (blocker == Blocker.Specialization)
					Skill(character, "Summoning").Specialization = "Air";
			}, form => FormHost.Click(Active(form, "Binding"), "cmdImproveSkill_Click"),
			character =>
			{
				Assert.Equal(!regroups, Group(character, "Conjuring").Broken);
				Assert.Equal(regroups ? rating : 0, Group(character, "Conjuring").Rating);
			},
			character =>
			{
				Assert.Equal(rating - 1, Skill(character, "Binding").Rating);
				// A group the raise restored breaks again.
				Assert.True(Group(character, "Conjuring").Broken);
				Assert.All(new[] { "Banishing", "Binding", "Summoning" },
					skill => Assert.False(Skill(character, skill).IsGrouped));
			},
			KarmaExpenseType.ImproveSkill, "Binding");
		}

		// - the undo restores a group only where the raise would regroup it
		// - Summoning keeps Air: Conjuring stays broken
		// - back at 6, the group maximum: Conjuring returns
		public enum Undone { Specialization, RaiseBesideASpecialization, RaiseToSix }

		[Theory]
		[InlineData(Undone.Specialization)]
		[InlineData(Undone.RaiseBesideASpecialization)]
		[InlineData(Undone.RaiseToSix)]
		public void AnUndoRestoresOnlyAFittingGroup(Undone undone)
		{
			int rating = undone == Undone.RaiseToSix ? 6 : 3;
			int price = undone == Undone.Specialization ? SpecializationRate
				: undone == Undone.RaiseToSix ? 7 * SkillRate * 2 : 4 * SkillRate;
			Spend(Magician, Outcome.Accepted, price, character =>
			{
				Prepare(character, undone == Undone.RaiseToSix ? Trait.Aptitude : Trait.None, "Binding");
				character.Options.AllowSkillRegrouping = true;
				foreach (string skill in new[] { "Banishing", "Binding", "Summoning" })
					Skill(character, skill).Rating = rating;
				if (undone != Undone.RaiseToSix)
					Skill(character, "Summoning").Specialization = "Air";
			}, form =>
			{
				if (undone == Undone.Specialization)
					Specialize(Active(form, "Binding"), "Astral");
				else
					FormHost.Click(Active(form, "Binding"), "cmdImproveSkill_Click");
			},
			character => Assert.True(Group(character, "Conjuring").Broken),
			character =>
			{
				Assert.Equal(rating, Skill(character, "Binding").Rating);
				Assert.Equal(undone != Undone.RaiseToSix, Group(character, "Conjuring").Broken);
			},
			undone == Undone.Specialization ? KarmaExpenseType.SkillSpec : KarmaExpenseType.ImproveSkill,
			"Binding");
		}

		// - a grouped skill asks to break its group first
		// - the undo restores the group only with the regrouping option, as for a raise
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AGroupedSpecializationBreaksTheGroup(bool regroup)
		{
			string[] mates = { "Data Search", "Hardware", "Software" };
			Spend(Technomancer, Outcome.Accepted, SpecializationRate, character =>
			{
				Prepare(character, Setup.None);
				character.Options.AllowSkillRegrouping = regroup;
			}, form => Specialize(Active(form, "Computer"), "Astral"),
			character =>
			{
				Assert.Equal("Astral", Skill(character, "Computer").Specialization);
				Assert.All(mates.Concat(new[] { "Computer" }),
					skill => Assert.Equal(5, Skill(character, skill).Rating));
				Assert.All(mates, mate => Assert.False(Skill(character, mate).IsGrouped));
				Assert.True(Group(character, "Electronics").Broken);
			},
			character =>
			{
				Assert.Equal("", Skill(character, "Computer").Specialization);
				Assert.Equal(!regroup, Group(character, "Electronics").Broken);
				Assert.Equal(regroup ? 5 : 0, Group(character, "Electronics").Rating);
			},
			KarmaExpenseType.SkillSpec, "Computer", "MessageTitle_BreakSkillGroup");
		}

		// - the break question names the group, for a raise and a specialization alike
		// - a group without a control is named as saved
		// - the group mates keep their ratings, also without a group control
		[Theory]
		[InlineData(false, false)]
		[InlineData(true, false)]
		[InlineData(false, true)]
		[InlineData(true, true)]
		public void BreakingAGroupNamesItAndKeepsTheRatings(bool specialize, bool groupMissing)
		{
			string expected = "", ratings = "";
			FormHost.Result result = FormHost.Shared.OpenChecked(Technomancer, (form, character) =>
			{
				SkillControl computer = Active(form, "Computer");
				expected = Ratings(character, "Electronics", specialize ? "" : "Computer");
				if (specialize)
					Specialize(computer, "Astral");
				else
					FormHost.Click(computer, "cmdImproveSkill_Click");
				ratings = Ratings(character, "Electronics", "");
			}, dialog => false, character =>
			{
				character.Options.ConfirmKarmaExpense = true;
				SetRates(character.Options);
				character.Karma = 1000;
				Prepare(character, Setup.None);
				if (groupMissing)
					character.SkillGroups.RemoveAll(group => group.Name == "Electronics");
			}, new[] { FormHost.IDYES });

			string question = Title("Message_BreakSkillGroup").Replace("{0}", "Electronics").Split('\n')[0];
			AssertAsked(result, question);
			Assert.Equal(expected, ratings);
		}

		private static string Ratings(Character character, string group, string raised)
		{
			return string.Join(" ", character.Skills.Where(skill => !skill.KnowledgeSkill && skill.SkillGroup == group)
				.Select(skill => skill.Name + "=" + (skill.Rating + (skill.Name == raised ? 1 : 0))));
		}

		// - an ungrouped skill of an intact group breaks it without asking
		// - the undo restores it: every skill of the group is back at 0
		[Fact]
		public void AnUngroupedSpecializationBreaksItsGroup()
		{
			Spend(Magician, Outcome.Accepted, SpecializationRate,
				character => Prepare(character, Setup.None),
				form => Specialize(Active(form, "Con"), "Astral"),
				character => Assert.True(Group(character, "Influence").Broken),
				character => Assert.False(Group(character, "Influence").Broken),
				KarmaExpenseType.SkillSpec, "Con");
		}

		// - Medicine keeps an old specialization after the undo: Biotech stays broken
		// - equal ratings and the regrouping option would restore it otherwise
		[Fact]
		public void AnUndoneSpecializationChangeKeepsTheGroupBroken()
		{
			Spend(Magician, Outcome.Accepted, SpecializationRate, character =>
			{
				Prepare(character, Setup.None);
				character.Options.AllowSkillRegrouping = true;
				foreach (string skill in new[] { "Cybertechnology", "First Aid", "Medicine" })
					Skill(character, skill).Rating = 4;
			}, form => Specialize(Active(form, "Medicine"), "Astral"),
			character => Assert.True(Group(character, "Biotech").Broken),
			character =>
			{
				Assert.Equal("Magical Health", Skill(character, "Medicine").Specialization);
				Assert.True(Group(character, "Biotech").Broken);
			},
			KarmaExpenseType.SkillSpec, "Medicine");
		}

		// - a specialization runs the regrouping loop over every broken group
		// - Arcana has no group: Conjuring regroups at equal ratings
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void ASpecializationRegroupsOtherGroups(bool regroup)
		{
			Spend(Magician, Outcome.Accepted, SpecializationRate, character =>
			{
				Prepare(character, Setup.None);
				character.Options.AllowSkillRegrouping = regroup;
				Skill(character, "Banishing").Rating = 3;
				Skill(character, "Binding").Rating = 3;
				Skill(character, "Summoning").Rating = 3;
			}, form => Specialize(Active(form, "Arcana"), "Astral"),
			character =>
			{
				Assert.Equal(!regroup, Group(character, "Conjuring").Broken);
				Assert.Equal(regroup ? 3 : 0, Group(character, "Conjuring").Rating);
			},
			character => Assert.Equal(!regroup, Group(character, "Conjuring").Broken),
			KarmaExpenseType.SkillSpec, "Arcana");
		}

		public static readonly TheoryData<string, Trait, int, int> KnowledgeSkillRaises = new TheoryData<string, Trait, int, int>
		{
			{ "English", Trait.None, 0, NewKnowledgeRate },
			{ "Gaming", Trait.None, 2, 3 * KnowledgeRate },
			// Uneducated doubles academic and professional skills only.
			{ "Anatomy", Trait.Uneducated, 5, 6 * KnowledgeRate * 2 },
			{ "Vampire Lore", Trait.Uneducated, 4, 5 * KnowledgeRate * 2 },
			{ "Gaming", Trait.Uneducated, 2, 3 * KnowledgeRate },
		};

		[Theory]
		[MemberData(nameof(KnowledgeSkillRaises))]
		public void AKnowledgeSkillRaise(string name, Trait trait, int rating, int price)
		{
			AssertRaise(Magician, "KnowledgeSkill", name, rating + 1, price, character => Prepare(character, trait, name),
				form => FormHost.Click(Knowledge(form, name), "cmdImproveSkill_Click"),
				character => Skill(character, name).Rating, KarmaExpenseType.ImproveSkill, name);
		}

		// - Adept Linguistics makes a new language free, without a confirmation
		// - a language the character already speaks still costs
		public static readonly TheoryData<string, int, int> LinguisticsRaises = new TheoryData<string, int, int>
		{
			{ "English", 0, 0 },
			{ "Japanese", 3, 4 * KnowledgeRate },
		};

		[Theory]
		[MemberData(nameof(LinguisticsRaises))]
		public void AdeptLinguistics(string name, int rating, int price)
		{
			Spend(Magician, Outcome.Accepted, price, character => PrepareLinguistics(character, name),
			form => FormHost.Click(Knowledge(form, name), "cmdImproveSkill_Click"),
			character => Assert.Equal(rating + 1, Skill(character, name).Rating),
			character => Assert.Equal(rating, Skill(character, name).Rating),
			KarmaExpenseType.ImproveSkill, name);
		}

		// - Arcana and Gaming have no specialization, Perception has Visual, Sports Football
		// - the undo restores the old specialization
		public static readonly TheoryData<string, string, bool> Specializations = new TheoryData<string, string, bool>
		{
			{ "Arcana", "", false },
			{ "Perception", "Visual", false },
			{ "Gaming", "", true },
			{ "Sports", "Football", true },
		};

		[Theory]
		[MemberData(nameof(Specializations))]
		public void ASpecialization(string name, string old, bool knowledge)
		{
			string question = Title("Message_ConfirmKarmaExpenseSpecialization").Replace("{0}", "Astral")
				.Replace("{1}", SpecializationRate.ToString());
			foreach (Outcome outcome in Enum.GetValues(typeof(Outcome)))
			{
				FormHost.Result result = Spend(Magician, outcome, SpecializationRate, character => Prepare(character, Setup.None),
					form => Specialize(knowledge ? Knowledge(form, name) : Active(form, name), "Astral"),
					character =>
					{
						Assert.Equal("Astral", Skill(character, name).Specialization);
						Assert.Equal(name + " " + Title("String_ExpenseSpecialization") + " -> Astral",
							character.ExpenseEntries.Last().Reason);
					},
					character => Assert.Equal(old, Skill(character, name).Specialization),
					KarmaExpenseType.SkillSpec, name);
				if (outcome != Outcome.NotEnoughKarma)
					AssertAsked(result, question);
			}
		}

		public static readonly TheoryData<string, string, int, int> SkillGroupRaises = new TheoryData<string, string, int, int>
		{
			{ Magician, "Animal Husbandry", 0, NewGroupRate },
			{ Technomancer, "Electronics", 5, 6 * GroupRate },
		};

		[Theory]
		[MemberData(nameof(SkillGroupRaises))]
		public void ASkillGroupRaise(string fixture, string name, int rating, int price)
		{
			AssertRaise(fixture, "SkillGroup", name, rating + 1, price, character => Prepare(character, Setup.None),
				form => FormHost.Click(GroupControl(form, name), "cmdImproveSkill_Click"),
				character => Group(character, name).Rating, KarmaExpenseType.ImproveSkillGroup, name);
		}

		// The question and the log entry name what is raised, the entry both values.
		private static void AssertRaise(string fixture, string kind, string shown, int next, int price,
			Action<Character> prepare, Action<Form> raise, Func<Character, int> value, KarmaExpenseType type, string objectId)
		{
			string reason = Title("String_Expense" + kind) + " " + shown + " " + (next - 1) + " -> " + next;
			string question = Title("Message_ConfirmKarmaExpense").Replace("{0}", shown)
				.Replace("{1}", next.ToString()).Replace("{2}", price.ToString());
			foreach (Outcome outcome in Enum.GetValues(typeof(Outcome)))
			{
				int before = 0;
				FormHost.Result result = Spend(fixture, outcome, price, character =>
				{
					prepare(character);
					before = value(character);
				}, raise, character =>
				{
					Assert.Equal(before + 1, value(character));
					Assert.Equal(reason, character.ExpenseEntries.Last().Reason);
				}, character => Assert.Equal(before, value(character)), type, objectId);
				if (outcome != Outcome.NotEnoughKarma)
					AssertAsked(result, question);
			}
		}

		// - Accepted: the purchase is booked, then undone from the karma list
		// - refused: nothing changes, not even the expense list
		private static FormHost.Result Spend(string fixture, Outcome outcome, int price, Action<Character> prepare,
			Action<Form> raise, Action<Character> raised, Action<Character> unchanged,
			KarmaExpenseType type, string objectId, params string[] alsoAsked)
		{
			return Spend(fixture, outcome, price, prepare, raise, raised, unchanged, type, character => objectId, alsoAsked);
		}

		internal static FormHost.Result Spend(string fixture, Outcome outcome, int price, Action<Character> prepare,
			Action<Form> raise, Action<Character> raised, Action<Character> unchanged,
			KarmaExpenseType type, Func<Character, string> objectId, params string[] alsoAsked)
		{
			FormHost.Result result = Purchase(fixture, outcome, price, prepare, raise, raised, unchanged, type, objectId, dialog => false);
			Assert.Equal(Asked(outcome, price, alsoAsked), result.DialogTitles);
			return result;
		}

		// - the caller checks the dialogs: a purchase may open one of its own
		// - a null object id means the purchase cannot be undone
		// - a negative price is paid out
		internal static FormHost.Result Purchase(string fixture, Outcome outcome, int price, Action<Character> prepare,
			Action<Form> raise, Action<Character> raised, Action<Character> unchanged,
			KarmaExpenseType type, Func<Character, string> objectId, Func<Form, bool> answer)
		{
			int karma = outcome == Outcome.NotEnoughKarma ? price - 1 : Math.Max(price, 0);
			return FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				int entries = character.ExpenseEntries.Count;
				string[] improvements = KarmaUndoTests.Improvements(character);
				raise(form);

				if (outcome != Outcome.Accepted)
				{
					Assert.Equal(karma, character.Karma);
					Assert.Equal(entries, character.ExpenseEntries.Count);
					Assert.Equal(improvements, KarmaUndoTests.Improvements(character));
					unchanged(character);
					return;
				}
				Assert.Equal(karma - price, character.Karma);
				string id = objectId(character);
				ExpenseLogEntry entry = Expenses.Booked(character, entries, ExpenseType.Karma, -price, id);
				raised(character);
				if (id == null)
					return;
				Assert.Equal(type, entry.Undo.KarmaType);

				KarmaUndoTests.UndoLastExpense(form, character);

				Assert.Equal(karma, character.Karma);
				Assert.Equal(entries, character.ExpenseEntries.Count);
				Assert.Equal(improvements, KarmaUndoTests.Improvements(character));
				unchanged(character);
			}, answer, character =>
			{
				character.Options.ConfirmKarmaExpense = true;
				character.Options.AllowSkillRegrouping = false;
				SetRates(character.Options);
				character.Karma = karma;
				prepare(character);
			}, outcome == Outcome.Accepted ? new[] { FormHost.IDYES } : null);
		}

		internal static void AssertAsked(FormHost.Result result, string question)
		{
			Assert.Contains(question, string.Join(" || ", result.DialogTexts));
		}

		internal static void SetRates(CharacterOptions options)
		{
			options.KarmaAttribute = AttributeRate;
			options.KarmaNewActiveSkill = NewSkillRate;
			options.KarmaImproveActiveSkill = SkillRate;
			options.KarmaNewKnowledgeSkill = NewKnowledgeRate;
			options.KarmaImproveKnowledgeSkill = KnowledgeRate;
			options.KarmaSpecialization = SpecializationRate;
			options.KarmaNewSkillGroup = NewGroupRate;
			options.KarmaImproveSkillGroup = GroupRate;
		}

		private static string[] Asked(Outcome outcome, int price, string[] alsoAsked)
		{
			if (outcome == Outcome.NotEnoughKarma)
				return new[] { Title("MessageTitle_NotEnoughKarma") };
			// A free purchase asks for no confirmation.
			string[] confirm = price == 0 ? new string[0]
				: new[] { Title("MessageTitle_ConfirmKarmaExpense") };
			if (outcome == Outcome.Declined)
				return confirm;
			return confirm.Concat(alsoAsked.Select(Title))
				.Concat(new[] { Title("MessageTitle_UndoExpense") }).ToArray();
		}

		// - MAG and RES sit at their maximum in both fixtures: one below leaves room
		// - Essence -2 gives an essence loss of 2
		internal static void Prepare(Character character, Setup setup)
		{
			character.MAG.Value = Math.Min(character.MAG.Value, 8);
			character.RES.Value = Math.Min(character.RES.Value, 7);
			character.Options.AlternateMetatypeAttributeKarma = setup == Setup.MetatypeMinimum;
			character.Options.SpecialKarmaCostBasedOnShownValue =
				setup == Setup.ShownValue || setup == Setup.ShownValueWithoutLoss;
			if (setup == Setup.BaseBonus)
				character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.Attribute,
					"BODBase", "", 1, Improvement.ImprovementSource.Quality, "base", false));
			if (setup == Setup.ShownValue || setup == Setup.EssenceLoss)
				character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.Essence,
					"", "", -2, Improvement.ImprovementSource.Quality, "essence", false));
		}

		internal static void Prepare(Character character, Trait trait, string skill)
		{
			Prepare(character, Setup.None);
			character.Uneducated = trait == Trait.Uneducated;
			character.Uncouth = trait == Trait.Uncouth;
			character.Infirm = trait == Trait.Infirm;
			if (trait == Trait.Aptitude)
				Aptitude(character, skill);
		}

		internal static void PrepareLinguistics(Character character, string skill)
		{
			Prepare(character, Trait.None, skill);
			character.Improvements.Add(ProbeObjects.NewImprovement(
				Improvement.ImprovementType.AdeptLinguistics, "", "", 1,
				Improvement.ImprovementSource.Power, "linguistics", false));
		}

		// Aptitude lifts the skill maximum to 7.
		private static void Aptitude(Character character, string skill)
		{
			Improvement aptitude = ProbeObjects.NewImprovement(Improvement.ImprovementType.Skill,
				skill, "", 0, Improvement.ImprovementSource.Quality, "aptitude", false);
			aptitude.Maximum = 1;
			character.Improvements.Add(aptitude);
		}

		// The control asks for karma only when its combo box loses focus.
		internal static void Specialize(SkillControl skill, string specialization)
		{
			FormHost.Click(skill, "cmdChangeSpec_Click");
			FormHost.ControlField<ComboBox>(skill, "cboSpec").Text = specialization;
			FormHost.Click(skill, "cboSpec_Leave");
		}

		internal static string Text(string key, params object[] values)
		{
			return string.Format(Title(key), values);
		}

		internal static string Title(string key)
		{
			return LanguageManager.Instance.GetString(key);
		}

		internal static Skill Skill(Character character, string name)
		{
			return character.Skills.Single(skill => skill.Name == name);
		}

		internal static SkillGroup Group(Character character, string name)
		{
			return character.SkillGroups.Single(group => group.Name == name);
		}

		internal static SkillControl Active(Form form, string name)
		{
			return Controls<SkillControl>(form, "panActiveSkills").Single(skill => skill.SkillName == name);
		}

		internal static SkillControl Knowledge(Form form, string name)
		{
			return Controls<SkillControl>(form, "panKnowledgeSkills")
				.Single(skill => skill.SkillName == name);
		}

		internal static SkillGroupControl GroupControl(Form form, string name)
		{
			return Controls<SkillGroupControl>(form, "panSkillGroups")
				.Single(group => group.GroupName == name);
		}

		private static T[] Controls<T>(Form form, string panel)
		{
			return FormHost.ControlField<Panel>(form, panel).Controls.OfType<T>().ToArray();
		}
	}
}
