using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Totals of the creation form that no fixture reaches: every fixture has a budget and no house rule.
	[Collection(AppHost.Collection)]
	public class BuildPointTotalTests
	{
		private const string Fixture = @"examples\Combat Mage.chum";

		// - the limit is 35 BP or 70 Karma
		// - in Karma a quality counts double, the default of KarmaQuality
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 35, 0)]
		[InlineData(CharacterBuildMethod.BP, 36, 1)]
		[InlineData(CharacterBuildMethod.BP, 50, 15)]
		[InlineData(CharacterBuildMethod.Karma, 35, 0)]
		[InlineData(CharacterBuildMethod.Karma, 36, 2)]
		[InlineData(CharacterBuildMethod.Karma, 50, 30)]
		public void NegativeQualitiesAboveTheLimitAreNotRefunded(CharacterBuildMethod method, int worth, int lost)
		{
			Action<Character> probe = character =>
			{
				character.BuildMethod = method;
				character.Contacts.Clear();
				character.Qualities.Clear();
				character.Qualities.Add(new Quality(character) { Name = "Probe", Type = QualityType.Negative, BP = -worth });
			};

			int without = Remaining(probe);
			int with = Remaining(probe + (character => character.Options.ExceedNegativeQualitiesLimit = true));

			Assert.Equal(lost, without - with);
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, 20)]
		[InlineData(CharacterBuildMethod.Karma, false, 0)]
		[InlineData(CharacterBuildMethod.Karma, true, 60)]
		public void TheMetatypeLowersTheRest(CharacterBuildMethod method, bool houseRule, int cost)
		{
			Action<Character> probe = character =>
			{
				character.BuildMethod = method;
				character.Options.MetatypeCostsKarma = houseRule;
				character.Options.MetatypeCostsKarmaMultiplier = 3;
				character.MetatypeBP = 0;
			};

			Assert.Equal(cost, Remaining(probe) - Remaining(probe + (character => character.MetatypeBP = 20)));
		}

		// - without a budget the status bar shows what is spent, at least twice the attributes
		// - orange marks a total below that minimum
		[Theory]
		[InlineData(0, 370, false)]
		[InlineData(-10, 360, false)]
		[InlineData(-300, 360, true)]
		public void WithoutABudgetTheSpentPointsShow(int quality, int expected, bool belowMinimum)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				ToolStripStatusLabel total = FormHost.ControlField<ToolStripStatusLabel>(form, "tssBP");
				Assert.Equal(expected.ToString(), total.Text);
				Assert.Equal("180 BP", FormHost.ControlField<Label>(form, "lblAttributesBP").Text);
				Assert.Equal(belowMinimum ? Color.OrangeRed : SystemColors.ControlText, total.ForeColor);
			}, loaded: character =>
			{
				character.BuildPoints = 0;
				character.Qualities.Add(new Quality(character) { Name = "Probe", Type = QualityType.Negative, BP = quality });
			});
		}

		// Distinct values: a label that shows its neighbour's item must fail.
		[Fact]
		public void EveryLabelShowsItsOwnItem()
		{
			BuildPointBreakdown points = new BuildPointBreakdown();
			PropertyInfo[] items = BuildPointBreakdownTests.Items();
			for (int i = 0; i < items.Length; i++)
				items[i].SetValue(points, i + 1);

			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				typeof(frmCreate).GetMethod("ShowBuildPoints", BindingFlags.Instance | BindingFlags.NonPublic)
					.Invoke(form, new object[] { points, "BP" });

				Assert.All(items, item => Assert.Equal(item.GetValue(points) + " BP",
					FormHost.ControlField<Label>(form, "lbl" + item.Name + "BP").Text));
			});
		}

		// - pets are in the same list, but cost nothing
		// - a free entry costs nothing either
		[Theory]
		[InlineData(CharacterBuildMethod.BP, "18 BP", "-14 BP")]
		[InlineData(CharacterBuildMethod.Karma, "27 Karma", "-21 Karma")]
		public void ContactsAndEnemiesCountConnectionGroupAndLoyalty(CharacterBuildMethod method, string contacts, string enemies)
		{
			AssertContactLabels(contacts, enemies, character => character.BuildMethod = method);
		}

		// - the free points come off the contacts only, never below 0
		// - the fixture has Charisma 4
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, 5, "13 BP")]
		[InlineData(CharacterBuildMethod.BP, false, 17, "1 BP")]
		[InlineData(CharacterBuildMethod.BP, false, 19, "0 BP")]
		[InlineData(CharacterBuildMethod.Karma, false, 5, "12 Karma")]
		[InlineData(CharacterBuildMethod.BP, true, 1, "14 BP")]
		[InlineData(CharacterBuildMethod.BP, true, 9, "0 BP")]
		[InlineData(CharacterBuildMethod.Karma, true, 1, "15 Karma")]
		public void FreeContactPointsLowerTheContacts(CharacterBuildMethod method, bool charisma, int points, string contacts)
		{
			AssertContactLabels(contacts, method == CharacterBuildMethod.BP ? "-14 BP" : "-21 Karma", character =>
			{
				character.BuildMethod = method;
				character.Options.FreeContacts = charisma;
				character.Options.FreeContactsMultiplier = points;
				character.Options.FreeContactsFlat = !charisma;
				character.Options.FreeContactsFlatNumber = points;
			});
		}

		// Enemies of 6 BP each against the limit of 35 BP.
		[Theory]
		[InlineData(2, 0)]
		[InlineData(5, 0)]
		[InlineData(6, 1)]
		public void EveryEnemyCountsOnceTowardsTheRefundLimit(int enemies, int lost)
		{
			Action<Character> probe = character =>
			{
				character.IgnoreRules = true;
				character.Contacts.Clear();
				character.Qualities.Clear();
				for (int i = 0; i < enemies; i++)
					AddContact(character, ContactType.Enemy, 3, 3, 0, false);
			};

			int without = Remaining(probe);
			int with = Remaining(probe + (character => character.Options.ExceedNegativeQualitiesLimit = true));

			Assert.Equal(lost, without - with);
		}

		// The fixture owns equipment for 19,800¥.
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 20, 0, "= 100,000¥", "80,200¥")]
		[InlineData(CharacterBuildMethod.BP, 20, 700, "= 100,700¥", "80,900¥")]
		[InlineData(CharacterBuildMethod.Karma, 20, 700, "= 50,700¥", "30,900¥")]
		public void TheNuyenFollowThePointsSpentOnThem(CharacterBuildMethod method, int points, int bonus, string total, string rest)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				FormHost.ControlField<NumericUpDown>(form, "nudNuyen").Value = points;

				Assert.Equal(total + " | " + rest + " | " + rest, FormHost.ControlField<Label>(form, "lblNuyenTotal").Text
					+ " | " + FormHost.ControlField<Label>(form, "lblRemainingNuyen").Text
					+ " | " + FormHost.ControlField<ToolStripStatusLabel>(form, "tssNuyenRemaining").Text);
			}, loaded: character => NuyenBudgetTests.SetNuyen(character, method, bonus));
		}

		[Theory]
		[InlineData(0, 0, "19,800¥")]
		[InlineData(4, -200, null)]
		public void FinishingNamesTheNuyenOverspent(int points, int bonus, string overspent)
		{
			string message = LanguageManager.Instance.GetString("Message_InvalidNuyenExcess");
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				FormHost.ControlField<NumericUpDown>(form, "nudNuyen").Value = points;
				((frmCreate)form).ValidateCharacter();
			}, dialog => false, character => NuyenBudgetTests.SetNuyen(character, CharacterBuildMethod.BP, bonus));

			string complaint = message.Replace("{0}", "");
			string[] named = result.DialogTexts.Where(text => text.Contains(complaint)).ToArray();
			Assert.Equal(overspent == null ? 0 : 1, named.Length);
			// FormHost records a line break as a space.
			Assert.All(named, text => Assert.Contains(" \t" + message.Replace("{0}", overspent), text));
		}

		// - 4 points leave 200¥ after the fixture's equipment
		// - three times the dice of the lifestyle is the most
		[Theory]
		[InlineData(0, 2)]
		[InlineData(99, 2)]
		[InlineData(100, 3)]
		[InlineData(50000, 9)]
		public void EachHundredNuyenLeftRaiseTheStartingRoll(int bonus, int extra)
		{
			int raised = -1;
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				FormHost.ControlField<NumericUpDown>(form, "nudNuyen").Value = 4;
				Assert.True(((frmCreate)form).ValidateCharacter());
			}, dialog =>
			{
				if (dialog is frmLifestyleNuyen)
					raised = ((frmLifestyleNuyen)dialog).Extra;
				return false;
			}, character =>
			{
				character.IgnoreRules = true;
				NuyenBudgetTests.SetNuyen(character, CharacterBuildMethod.BP, bonus);
			});

			Assert.Equal(extra, raised);
		}

		private static void AssertContactLabels(string contacts, string enemies, Action<Character> loaded)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Assert.Equal(contacts + " | " + enemies, FormHost.ControlField<Label>(form, "lblContactsBP").Text
					+ " | " + FormHost.ControlField<Label>(form, "lblEnemiesBP").Text);
			}, loaded: loaded + (character =>
			{
				character.IgnoreRules = true;
				character.Options.BPContact = 2;
				character.Options.KarmaContact = 3;
				character.Contacts.Clear();
				AddContact(character, ContactType.Contact, 4, 2, 1, false);
				AddContact(character, ContactType.Contact, 1, 1, 0, false);
				AddContact(character, ContactType.Contact, 6, 6, 0, true);
				AddContact(character, ContactType.Enemy, 2, 1, 1, false);
				AddContact(character, ContactType.Enemy, 1, 2, 0, false);
				AddContact(character, ContactType.Enemy, 5, 5, 0, true);
				AddContact(character, ContactType.Pet, 3, 3, 0, false);
			}));
		}

		private static void AddContact(Character character, ContactType type, int connection, int loyalty, int membership, bool free)
		{
			character.Contacts.Add(new Contact(character)
			{
				EntityType = type, Connection = connection, Loyalty = loyalty, Membership = membership, Free = free,
			});
		}

		// - a grouped skill is paid with its group
		// - an exotic skill has no specialization to pay for
		[Theory]
		[InlineData(CharacterBuildMethod.BP, "54 BP", "20 BP")]
		[InlineData(CharacterBuildMethod.Karma, "96 Karma", "20 Karma")]
		public void SkillsCostTheirRatingAndSpecialization(CharacterBuildMethod method, string activeSkills, string skillGroups)
		{
			AssertSkillLabels(activeSkills, skillGroups, character =>
			{
				character.BuildMethod = method;
				SetSkill(character, "Archery", 3, "Bows");
				SetSkill(character, "Heavy Weapons", 7, "");
				SetSkill(character, "Running", 2, "").IsGrouped = true;
				SetGroup(character, "Athletics", 2);
				character.Skills.Add(new Skill(character)
				{
					Name = "Exotic Ranged Weapon", Attribute = "AGI", SkillCategory = "Combat Active", ExoticSkill = true, Rating = 2, Specialization = "Blowgun",
				});
			});
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, "", "96 BP")]
		[InlineData(CharacterBuildMethod.BP, "Uneducated", "128 BP")]
		[InlineData(CharacterBuildMethod.BP, "Uncouth", "128 BP")]
		[InlineData(CharacterBuildMethod.BP, "Infirm", "128 BP")]
		[InlineData(CharacterBuildMethod.Karma, "", "216 Karma")]
		[InlineData(CharacterBuildMethod.Karma, "Uneducated", "288 Karma")]
		[InlineData(CharacterBuildMethod.Karma, "Uncouth", "288 Karma")]
		[InlineData(CharacterBuildMethod.Karma, "Infirm", "288 Karma")]
		public void AQualityDoublesTheCostOfItsCategory(CharacterBuildMethod method, string quality, string activeSkills)
		{
			AssertSkillLabels(activeSkills, method == CharacterBuildMethod.BP ? "0 BP" : "0 Karma", character =>
			{
				character.BuildMethod = method;
				character.Uneducated = quality == "Uneducated";
				character.Uncouth = quality == "Uncouth";
				character.Infirm = quality == "Infirm";
				SetSkill(character, "Demolitions", 7, "");
				SetSkill(character, "Intimidation", 7, "");
				SetSkill(character, "Escape Artist", 7, "");
			});
		}

		// - the lowest rating in a broken group is paid at the group price
		// - a skill outside the group keeps its full cost
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, "56 BP", "0 BP")]
		[InlineData(CharacterBuildMethod.BP, true, "16 BP", "20 BP")]
		[InlineData(CharacterBuildMethod.Karma, false, "60 Karma", "0 Karma")]
		[InlineData(CharacterBuildMethod.Karma, true, "20 Karma", "20 Karma")]
		public void ABrokenGroupRefundsItsLowestRating(CharacterBuildMethod method, bool breakGroups, string activeSkills, string skillGroups)
		{
			AssertSkillLabels(activeSkills, skillGroups, character =>
			{
				character.BuildMethod = method;
				character.Options.BreakSkillGroupsInCreateMode = breakGroups;
				character.SkillGroups.First(group => group.Name == "Athletics").Broken = true;
				foreach (string name in new[] { "Climbing", "Flight", "Gymnastics", "Running", "Swimming" })
					SetSkill(character, name, name == "Running" ? 3 : 2, "");
				SetSkill(character, "Archery", 3, "");
			});
		}

		// - one spell per category of the tree
		// - the BP tooltip always names 3 per spell
		[Theory]
		[InlineData(CharacterBuildMethod.BP, true, "24 BP", "6 x 3 BP = 24 BP")]
		[InlineData(CharacterBuildMethod.Karma, true, "36 Karma", "6 x 6 Karma = 36 Karma")]
		[InlineData(CharacterBuildMethod.BP, false, "0 BP", "")]
		public void EverySpellCostsTheSame(CharacterBuildMethod method, bool magician, string spells, string tooltip)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Assert.Equal(spells, FormHost.ControlField<Label>(form, "lblSpellsBP").Text);
				Assert.Equal(tooltip, FormHost.ControlField<ToolTip>(form, "tipTooltip").GetToolTip(FormHost.ControlField<Label>(form, "lblSpellsBP")));
			}, loaded: character =>
			{
				character.BuildMethod = method;
				character.Options.BPSpell = 4;
				character.Options.KarmaSpell = 6;
				character.Spells.Clear();
				foreach (string[] spell in new[]
				{
					new[] { "Manabolt", "Combat" }, new[] { "Detect Life", "Detection" }, new[] { "Heal", "Health" },
					new[] { "Invisibility", "Illusion" }, new[] { "Levitate", "Manipulation" }, new[] { "Ley Sight", "Geomancy Ritual" },
				})
					character.Spells.Add(new Spell(character) { Name = spell[0], Category = spell[1] });
				character.MagicianEnabled = magician;
			});
		}

		[Fact]
		public void TheNuyenCostFollowsTheInput()
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				FormHost.ControlField<NumericUpDown>(form, "nudNuyen").Value = 7;
				Assert.Equal("7 BP", FormHost.ControlField<Label>(form, "lblNuyenBP").Text);
			}, loaded: character => character.NuyenBP = 30);
		}

		// Removing Born Rich lowers the limit below the chosen amount.
		[Fact]
		public void ALowerNuyenLimitLowersTheCost()
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				character.NuyenMaximumBP = 10;
				((frmCreate)form).UpdateCharacterInfo();
				Assert.Equal("10 BP", FormHost.ControlField<Label>(form, "lblNuyenBP").Text);
			}, loaded: character => character.NuyenBP = 30);
		}

		// The create baseline covers every metatype, but none with a metavariant.
		[Theory]
		[InlineData("Dwarf", "None", 25)]
		[InlineData("Dwarf", "Haruman", 50)]
		[InlineData("Elf", "Night One", 35)]
		[InlineData("Human", "Nartaki", 25)]
		public void AMetavariantSetsTheMetatypeCost(string metatype, string metavariant, int cost)
		{
			Character character = new Character();
			FormHost.Result result = MetatypeForm.Choose(character, "metatypes.xml", "Metahuman", metatype, metavariant);

			Assert.Null(result.Error);
			Assert.Equal(cost, character.MetatypeBP);
		}

		// - 30 ratings and 2 specializations against 21 free points
		// - Karma without FreeKarmaKnowledge has no free points
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, "", "22 BP | 0 of 21")]
		[InlineData(CharacterBuildMethod.BP, false, "Uneducated", "44 BP | 0 of 21")]
		[InlineData(CharacterBuildMethod.BP, false, "Linguistics", "18 BP | 0 of 21")]
		[InlineData(CharacterBuildMethod.Karma, false, "", "104 Karma | 0 of 0")]
		[InlineData(CharacterBuildMethod.Karma, false, "Linguistics", "100 Karma | 0 of 0")]
		[InlineData(CharacterBuildMethod.Karma, true, "", "50 Karma | 0 of 21")]
		public void KnowledgeSkillsAboveTheFreePointsCost(
			CharacterBuildMethod method, bool freeKarma, string bonus, string labels)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Assert.Equal(labels, FormHost.ControlField<Label>(form, "lblKnowledgeSkillsBP").Text
					+ " | " + FormHost.ControlField<Label>(form, "lblKnowledgeSkillPoints").Text);
			}, loaded: character =>
			{
				character.BuildMethod = method;
				character.IgnoreRules = true;
				character.Options.FreeKarmaKnowledge = freeKarma;
				character.Uneducated = bonus == "Uneducated";
				if (bonus == "Linguistics")
					character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.AdeptLinguistics,
						"", "", 1, Improvement.ImprovementSource.Power, "", false));
				character.Skills.RemoveAll(skill => skill.KnowledgeSkill);
				AddKnowledgeSkill(character, "History", "Academic", 6, "Rome");
				AddKnowledgeSkill(character, "Law", "Professional", 5, "");
				AddKnowledgeSkill(character, "Sperethiel", "Language", 4, "");
				AddKnowledgeSkill(character, "Gangs", "Street", 6, "Seattle");
				AddKnowledgeSkill(character, "Bars", "Interest", 6, "");
				AddKnowledgeSkill(character, "Or'zet", "Language", 3, "");
			});
		}

		// Below the free points the label shows what is left.
		[Fact]
		public void FreeKnowledgePointsShowWhatIsLeft()
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Assert.Equal("0 BP | 18 of 21", FormHost.ControlField<Label>(form, "lblKnowledgeSkillsBP").Text
					+ " | " + FormHost.ControlField<Label>(form, "lblKnowledgeSkillPoints").Text);
			}, loaded: character =>
			{
				character.Skills.RemoveAll(skill => skill.KnowledgeSkill);
				AddKnowledgeSkill(character, "History", "Academic", 3, "");
			});
		}

		private static void AddKnowledgeSkill(
			Character character, string name, string category, int rating, string specialization)
		{
			character.Skills.Add(new Skill(character)
			{
				Name = name, SkillCategory = category, KnowledgeSkill = true, Attribute = "LOG",
				RatingMaximum = 6, Rating = rating, Specialization = specialization,
			});
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, "10 BP | 8 BP")]
		[InlineData(CharacterBuildMethod.Karma, "15 Karma | 12 Karma")]
		public void SpiritsAndSpritesCostTheirServices(CharacterBuildMethod method, string labels)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Assert.Equal(labels, FormHost.ControlField<Label>(form, "lblSpiritsBP").Text
					+ " | " + FormHost.ControlField<Label>(form, "lblSpritesBP").Text);
			}, loaded: character =>
			{
				character.BuildMethod = method;
				character.IgnoreRules = true;
				character.Options.BPSpirit = 2;
				character.Options.KarmaSpirit = 3;
				character.Spirits.Clear();
				character.Spirits.Add(new Spirit(character)
				{
					Name = "Air", EntityType = SpiritType.Spirit, Force = 1, ServicesOwed = 2,
				});
				character.Spirits.Add(new Spirit(character)
				{
					Name = "Fire", EntityType = SpiritType.Spirit, Force = 1, ServicesOwed = 3,
				});
				character.Spirits.Add(new Spirit(character)
				{
					Name = "Data", EntityType = SpiritType.Sprite, Force = 1, ServicesOwed = 4,
				});
			});
		}

		// - a discount lowers the points per level
		// - the label drops trailing zeros down to four characters
		[Fact]
		public void AdeptPowersSpendPowerPoints()
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Assert.Equal("5 (2.125 remaining)", FormHost.ControlField<Label>(form, "lblPowerPoints").Text);
			}, loaded: character =>
			{
				character.AdeptEnabled = true;
				character.Powers.Clear();
				character.Powers.Add(new Power(character)
				{
					Name = "Improved Reflexes", PointsPerLevel = 1.5m, Rating = 1,
				});
				character.Powers.Add(new Power(character)
				{
					Name = "Killing Hands", PointsPerLevel = 0.5m, Rating = 1, DiscountedAdeptWay = true,
				});
				character.Powers.Add(new Power(character)
				{
					Name = "Combat Sense", PointsPerLevel = 0.5m, Rating = 2, LevelsEnabled = true, MaxLevels = 6,
				});
			});
		}

		// Martial arts are paid with the positive qualities.
		[Theory]
		[InlineData(CharacterBuildMethod.BP, "12 BP")]
		[InlineData(CharacterBuildMethod.Karma, "45 Karma")]
		public void MartialArtsCostPerRating(CharacterBuildMethod method, string positiveQualities)
		{
			AssertLabel("lblPositiveQualitiesBP", positiveQualities, character =>
			{
				character.BuildMethod = method;
				character.Options.BPMartialArt = 4;
				character.Options.KarmaQuality = 3;
				character.Qualities.Clear();
				character.MartialArts.Clear();
				character.MartialArts.Add(new MartialArt(character) { Rating = 1 });
				character.MartialArts.Add(new MartialArt(character) { Rating = 2 });
			});
		}

		// - in Karma each kind of focus has its own rate
		// - an unknown focus costs 1 per force
		[Theory]
		[InlineData("Symbolic Link Focus", "KarmaSymbolicLinkFocus")]
		[InlineData("Sustaining Focus", "KarmaSustainingFocus")]
		[InlineData("Counterspelling Focus", "KarmaCounterspellingFocus")]
		[InlineData("Banishing Focus", "KarmaBanishingFocus")]
		[InlineData("Binding Focus", "KarmaBindingFocus")]
		[InlineData("Weapon Focus", "KarmaWeaponFocus")]
		[InlineData("Spellcasting Focus", "KarmaSpellcastingFocus")]
		[InlineData("Summoning Focus", "KarmaSummoningFocus")]
		[InlineData("Anchoring Focus", "KarmaAnchoringFocus")]
		[InlineData("Centering Focus", "KarmaCenteringFocus")]
		[InlineData("Masking Focus", "KarmaMaskingFocus")]
		[InlineData("Shielding Focus", "KarmaShieldingFocus")]
		[InlineData("Power Focus", "KarmaPowerFocus")]
		[InlineData("Divining Focus", "KarmaDiviningFocus")]
		[InlineData("Dowsing Focus", "KarmaDowsingFocus")]
		[InlineData("Infusion Focus", "KarmaInfusionFocus")]
		[InlineData("Probe", "")]
		public void AFocusCostsItsForceTimesItsRate(string focus, string rate)
		{
			AssertLabel("lblFociBP", rate == "" ? "3 Karma" : "21 Karma", character =>
			{
				character.BuildMethod = CharacterBuildMethod.Karma;
				if (rate != "")
					typeof(CharacterOptions).GetProperty(rate).SetValue(character.Options, 7);
				character.Foci.Clear();
				character.StackedFoci.Clear();
				character.Foci.Add(new Focus { Name = rate == "" ? focus : focus + " (Probe)", Rating = 3 });
			});
		}

		// - in Karma a stacked focus costs its binding
		// - an unbonded stacked focus costs nothing
		[Theory]
		[InlineData(CharacterBuildMethod.BP, "12 BP")]
		[InlineData(CharacterBuildMethod.Karma, "48 Karma")]
		public void BondedStackedFociCountLikeFoci(CharacterBuildMethod method, string foci)
		{
			AssertLabel("lblFociBP", foci, character =>
			{
				character.BuildMethod = method;
				character.Options.BPFocus = 2;
				character.Options.KarmaPowerFocus = 8;
				character.Foci.Clear();
				character.StackedFoci.Clear();
				character.Foci.Add(new Focus { Name = "Power Focus", Rating = 3 });
				character.StackedFoci.Add(NewStackedFocus(character, true, 2, 1));
				character.StackedFoci.Add(NewStackedFocus(character, false, 5));
			});
		}

		private static StackedFocus NewStackedFocus(Character character, bool bonded, params int[] ratings)
		{
			StackedFocus stacked = new StackedFocus(character) { Bonded = bonded };
			foreach (int rating in ratings)
				stacked.Gear.Add(new Gear(character) { Name = "Power Focus", MaxRating = 6, Rating = rating });
			return stacked;
		}

		// - with AlternateComplexFormCost a form costs as much as a spell
		// - in Karma a skillsoft and its options have their own rate
		[Theory]
		[InlineData(CharacterBuildMethod.BP, false, "30 BP")]
		[InlineData(CharacterBuildMethod.BP, true, "26 BP")]
		[InlineData(CharacterBuildMethod.Karma, false, "52 Karma")]
		[InlineData(CharacterBuildMethod.Karma, true, "38 Karma")]
		public void ComplexFormsCostTheirRatingAndOptions(CharacterBuildMethod method, bool alternate, string complexForms)
		{
			AssertLabel("lblComplexFormsBP", complexForms, character =>
			{
				character.BuildMethod = method;
				character.Options.AlternateComplexFormCost = alternate;
				character.Options.BPComplexForm = 2;
				character.Options.BPComplexFormOption = 3;
				character.Options.BPSpell = 4;
				character.Options.KarmaNewComplexForm = 5;
				character.Options.KarmaImproveComplexForm = 1;
				character.Options.KarmaComplexFormSkillsoft = 6;
				character.Options.KarmaComplexFormOption = 2;
				character.Options.KarmaSpell = 7;
				character.TechPrograms.Clear();
				character.TechPrograms.Add(NewComplexForm(character, "Attack"));
				character.TechPrograms.Add(NewComplexForm(character, "Skillsofts"));
			});
		}

		private static TechProgram NewComplexForm(Character character, string category)
		{
			TechProgram program = new TechProgram(character) { Category = category, Capacity = "0", Rating = 3 };
			program.Options.Add(new TechProgramOption(character) { Rating = 0 });
			program.Options.Add(new TechProgramOption(character) { Rating = 2 });
			return program;
		}

		// - group and ordeal lower the cost of a grade
		// - joining a group costs only with MAG enabled
		[Theory]
		[InlineData(true, "44 BP")]
		[InlineData(false, "39 BP")]
		public void InitiationCountsGradesMetamagicsAndTheGroup(bool magic, string initiation)
		{
			AssertLabel("lblInitiationBP", initiation, character =>
			{
				character.BuildMethod = CharacterBuildMethod.BP;
				character.Options.KarmaInitiation = 3;
				character.Options.KarmaMetamagic = 15;
				character.Options.KarmaJoinGroup = 5;
				character.InitiationGrades.Clear();
				character.InitiationGrades.Add(new InitiationGrade(character) { Grade = 1, Group = true });
				character.InitiationGrades.Add(new InitiationGrade(character) { Grade = 2, Ordeal = true });
				character.Metamagics.Clear();
				character.Metamagics.Add(new Metamagic(character) { PaidWithKarma = true });
				character.Metamagics.Add(new Metamagic(character) { PaidWithKarma = false });
				character.GroupMember = true;
				character.MAGEnabled = magic;
			});
		}

		private static void AssertLabel(string label, string expected, Action<Character> loaded)
		{
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Assert.Equal(expected, FormHost.ControlField<Label>(form, label).Text);
			}, loaded: loaded);
		}

		private static void AssertSkillLabels(string activeSkills, string skillGroups, Action<Character> loaded)
		{
			Action<Character> reset = character =>
			{
				foreach (Skill skill in character.Skills.Where(skill => !skill.KnowledgeSkill))
				{
					skill.Rating = 0;
					skill.Specialization = "";
					skill.IsGrouped = false;
				}
				foreach (SkillGroup group in character.SkillGroups)
				{
					group.Rating = 0;
					group.Broken = false;
				}
			};
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				Assert.Equal(activeSkills + " | " + skillGroups, FormHost.ControlField<Label>(form, "lblActiveSkillsBP").Text
					+ " | " + FormHost.ControlField<Label>(form, "lblSkillGroupsBP").Text);
			}, loaded: reset + loaded);
		}

		private static Skill SetSkill(Character character, string name, int rating, string specialization)
		{
			Skill skill = character.Skills.First(item => item.Name == name);
			skill.RatingMaximum = Math.Max(skill.RatingMaximum, rating);
			skill.Rating = rating;
			skill.Specialization = specialization;
			return skill;
		}

		private static void SetGroup(Character character, string name, int rating)
		{
			character.SkillGroups.First(group => group.Name == name).Rating = rating;
		}

		private static int Remaining(Action<Character> loaded)
		{
			int remaining = 0;
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
				remaining = Convert.ToInt32(FormHost.ControlField<ToolStripStatusLabel>(form, "tssBPRemain").Text),
				loaded: loaded);
			return remaining;
		}
	}
}
