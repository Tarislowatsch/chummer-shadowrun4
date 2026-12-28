using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the limits the creation form enforces while the user changes a value
	// - a line is a step and its result, the messages of the form stand above it
	[Collection(AppHost.Collection)]
	public class CreationLimitTests
	{
		private const CharacterBuildMethod BP = CharacterBuildMethod.BP;
		private const CharacterBuildMethod Karma = CharacterBuildMethod.Karma;

		private static readonly string[] Primary = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL" };

		public static IEnumerable<object[]> PrimaryAttributes => Primary.Select(name => new object[] { name });

		[Theory]
		[MemberData(nameof(PrimaryAttributes))]
		public void PrimaryAttribute(string name)
		{
			string other = name == "BOD" ? "AGI" : "BOD";
			AssertSteps(@"
-- 80 BP
other 4 = 4
it 2 = 2
	You cannot spend more than 40 BP on Attributes.
it 3 = 2
-- 100 Karma
other 4 = 4
	You cannot spend more than 50 Karma on Attributes.
it 2 = 1
-- 1000 BP
other 6 = 6
it 5 = 5
	You cannot have more than one Attribute at its maximum value during character creation.
it 6 = 5", steps =>
			{
				steps.Budget(BP, 80);
				steps.Set(other, 4);
				steps.Set(name, 2);
				steps.Set(name, 3);
				steps.Budget(Karma, 100);
				steps.Set(other, 4);
				steps.Set(name, 2);
				steps.Budget(BP, 1000);
				steps.Set(other, 6);
				steps.Set(name, 5);
				steps.Set(name, 6);
			}, line => line.Replace(name, "it").Replace(other, "other"));
		}

		// One message, however many steps it takes to get below the limit.
		[Fact]
		public void AttributeFarAboveTheLimit()
		{
			AssertSteps(@"
-- 80 BP
	You cannot spend more than 40 BP on Attributes.
BOD 6 = 5
-- 1000 BP
BOD 6 = 6
	You cannot spend more than 30 BP on Attributes.
AGI 6 = 1", steps =>
			{
				steps.Budget(BP, 80);
				steps.Set("BOD", 6);
				steps.Budget(BP, 1000);
				steps.Set("BOD", 6);
				steps.Character.BuildPoints = 60;
				steps.Set("AGI", 6);
			});
		}

		[Fact]
		public void SpecialAttributesCountInKarma()
		{
			AssertSteps(@"
-- 80 BP
BOD 5 = 5
EDG 6 = 6
MAG 6 = 6
-- 100 Karma
BOD 4 = 4
	You cannot spend more than 50 Karma on Attributes.
EDG 2 = 1
	You cannot spend more than 50 Karma on Attributes.
MAG 2 = 1
EDG 3 = 3
MAG 3 = 3
	You cannot spend more than 50 Karma on Attributes.
AGI 2 = 1", steps =>
			{
				steps.Budget(BP, 80);
				steps.Set("BOD", 5);
				steps.Set("EDG", 6);
				steps.Set("MAG", 6);
				steps.Budget(Karma, 100);
				steps.Set("BOD", 4);
				steps.Set("EDG", 2);
				steps.Set("MAG", 2);
				steps.Character.Options.SpecialAttributeKarmaLimit = true;
				steps.Set("EDG", 3);
				steps.Set("MAG", 3);
				steps.Set("AGI", 2);
			});
		}

		[Fact]
		public void Resonance()
		{
			AssertSteps(@"
-- 80 BP
BOD 5 = 5
RES 6 = 6
-- 100 Karma
BOD 4 = 4
	You cannot spend more than 50 Karma on Attributes.
RES 2 = 1
RES 3 = 3", steps =>
			{
				steps.Budget(BP, 80);
				steps.Set("BOD", 5);
				steps.Set("RES", 6);
				steps.Budget(Karma, 100);
				steps.Set("BOD", 4);
				steps.Set("RES", 2);
				steps.Character.Options.SpecialAttributeKarmaLimit = true;
				steps.Set("RES", 3);
			}, fixture: DeleteButtonTests.TechnomancerInCreation);
		}

		[Fact]
		public void TheMetatypeRaisesTheKarmaLimit()
		{
			AssertSteps(@"
-- 100 Karma
BOD 4 = 4
AGI 2 = 2
	You cannot spend more than 60 Karma on Attributes.
EDG 2 = 1", steps =>
			{
				steps.Budget(Karma, 100);
				steps.Character.MetatypeBP = 5;
				steps.Set("BOD", 4);
				steps.Set("AGI", 2);
				steps.Set("EDG", 2);
			});
		}

		[Fact]
		public void WhatLiftsTheAttributeLimits()
		{
			AssertSteps(@"
-- 20 BP
BOD 6 = 6
AGI 6 = 6
EDG 6 = 6
-- 20 BP
BOD 6 = 6
	You cannot have more than one Attribute at its maximum value during character creation.
AGI 6 = 5
EDG 6 = 6
-- 0 BP
BOD 6 = 6
	You cannot have more than one Attribute at its maximum value during character creation.
AGI 6 = 5
EDG 6 = 6
-- 20 Karma
BOD 6 = 6
AGI 6 = 6
EDG 6 = 6
-- 20 Karma
BOD 6 = 6
	You cannot have more than one Attribute at its maximum value during character creation.
AGI 6 = 5
EDG 6 = 6
-- 0 Karma
BOD 6 = 6
	You cannot have more than one Attribute at its maximum value during character creation.
AGI 6 = 5
EDG 6 = 6", steps =>
			{
				foreach (CharacterBuildMethod method in new[] { BP, Karma })
				{
					steps.Budget(method, 20);
					steps.Character.IgnoreRules = true;
					steps.Set("BOD", 6);
					steps.Set("AGI", 6);
					steps.Set("EDG", 6);
					steps.Budget(method, 20);
					steps.Character.Options.AllowExceedAttributeBP = true;
					steps.Set("BOD", 6);
					steps.Set("AGI", 6);
					steps.Set("EDG", 6);
					steps.Budget(method, 0);
					steps.Set("BOD", 6);
					steps.Set("AGI", 6);
					steps.Set("EDG", 6);
				}
			});
		}

		// 5 BP or 10 Karma per rating, together with the positive qualities.
		[Fact]
		public void MartialArtsRating()
		{
			AssertSteps(@"
-- 400 BP
-- Aikido 1/0, Boxing 1/0
Aikido 2 = 2
	You cannot spend more than 35 BP on Positive Qualities.
Aikido 3 = 2
	You cannot spend more than 35 BP on Positive Qualities.
Aikido 4 = 2
-- FreePositiveQualities 5
Aikido 3 = 3
	You cannot spend more than 35 BP on Positive Qualities.
Aikido 4 = 3
-- 400 Karma
-- Aikido 1/0, Boxing 1/0
Aikido 2 = 2
	You cannot spend more than 70 Karma on Positive Qualities.
Aikido 3 = 2
	You cannot spend more than 70 Karma on Positive Qualities.
Aikido 4 = 2
-- FreePositiveQualities 5
Aikido 3 = 3
	You cannot spend more than 70 Karma on Positive Qualities.
Aikido 4 = 3
Aikido 4 = 4
Aikido 3 = 3
Aikido 4 = 4", steps =>
			{
				foreach (CharacterBuildMethod method in new[] { BP, Karma })
				{
					steps.Budget(method, 400);
					steps.Arts("Aikido 1/0", "Boxing 1/0");
					steps.Qualities(20);
					steps.Rate("Aikido", 2);
					steps.Rate("Aikido", 3);
					steps.Rate("Aikido", 4);
					steps.Improve(Improvement.ImprovementType.FreePositiveQualities, 5);
					steps.Rate("Aikido", 3);
					steps.Rate("Aikido", 4);
				}
				steps.Character.Options.ExceedPositiveQualities = true;
				steps.Rate("Aikido", 4);
				steps.Character.Options.ExceedPositiveQualities = false;
				steps.Rate("Aikido", 3);
				steps.Character.IgnoreRules = true;
				steps.Rate("Aikido", 4);
			});
		}

		[Fact]
		public void MartialArtsRatingBelowItsAdvantagesAndManeuvers()
		{
			AssertSteps(@"
-- 400 BP
-- Aikido 4/2
Aikido 2 = 2
	You may only have 1 Advantage per Rating of Aikido.
Aikido 1 = 2
-- Aikido 4/0
Aikido 3 = 3
	You may only have 2 Maneuvers per Martial Art Rating.
Aikido 2 = 3
-- Aikido 2/0, Boxing 2/0
	You may only have 2 Maneuvers per Martial Art Rating.
Aikido 1 = 2
-- Aikido 4/2
Aikido 1 = 1", steps =>
			{
				steps.Budget(BP, 400);
				steps.Arts("Aikido 4/2");
				steps.Rate("Aikido", 2);
				steps.Rate("Aikido", 1);
				steps.Arts("Aikido 4/0");
				steps.Maneuvers(5);
				steps.Rate("Aikido", 3);
				steps.Rate("Aikido", 2);
				steps.Arts("Aikido 2/0", "Boxing 2/0");
				steps.Maneuvers(7);
				steps.Rate("Aikido", 1);
				steps.Arts("Aikido 4/2");
				steps.Maneuvers(5);
				steps.Character.IgnoreRules = true;
				steps.Rate("Aikido", 1);
			});
		}

		// Its only value is no step back: there is nothing to tell the user.
		[Fact]
		public void AnAttributeWithoutRangeMeetsNoLimit()
		{
			Character character = new Character { BuildMethod = BP, BuildPoints = 1000 };
			WithEqualAttributes(character);
			character.BOD.Value = 6;
			character.AGI.MetatypeMaximum = 1;

			Assert.Equal(CreationLimit.None, new CreationLimits(character).AssignAttribute("AGI", 1));
			Assert.Equal(1, character.AGI.Value);
		}

		[Fact]
		public void OpeningChangesNothingAboveTheLimits()
		{
			FormHost.Shared.OpenChecked(DeleteButtonTests.MagicianInCreation, (form, character) =>
				Assert.Equal(new[] { 6, 6 }, new[] { character.BOD.Value, character.AGI.Value }), loaded: character =>
				{
					WithEqualAttributes(character);
					character.BuildPoints = 80;
					character.BOD.Value = 6;
					character.AGI.Value = 6;
				});
		}

		// - the other art keeps its rating of 1, qualities count in steps of 5 BP
		// - a rating that was too low before may stay, it must not go up when the user lowers it
		[Theory]
		[InlineData(4, 0, 0, 0, 1, "1 None")]
		[InlineData(4, 0, 0, 6, 1, "1 None")]
		[InlineData(4, 0, 0, 5, 2, "1 PositiveQualities")]
		[InlineData(4, 2, 0, 6, 3, "2 PositiveQualities")]
		[InlineData(1, 0, 0, 0, 4, "4 None")]
		[InlineData(4, 0, 2, 0, 1, "1 None")]
		[InlineData(4, 0, 4, 0, 1, "1 None")]
		[InlineData(4, 0, 5, 0, 1, "2 MartialArtManeuvers")]
		[InlineData(4, 0, 6, 0, 1, "2 MartialArtManeuvers")]
		[InlineData(4, 3, 6, 0, 2, "3 MartialArtAdvantages")]
		[InlineData(4, 2, 8, 0, 2, "3 MartialArtManeuvers")]
		[InlineData(4, 2, 8, 0, 1, "3 MartialArtManeuvers")]
		[InlineData(2, 0, 12, 0, 1, "2 MartialArtManeuvers")]
		[InlineData(2, 3, 0, 0, 1, "2 MartialArtAdvantages")]
		[InlineData(1, 3, 0, 0, 2, "2 None")]
		[InlineData(1, 3, 0, 5, 2, "1 PositiveQualities")]
		public void RatingOfOneOfTwoMartialArts(int before, int advantages, int maneuvers, int qualities, int wanted, string expected)
		{
			Character character = new Character { BuildMethod = BP };
			character.Qualities.Add(new Quality(character) { Type = QualityType.Positive, BP = qualities * 5 });
			character.MartialArts.Add(new MartialArt(character));
			MartialArt art = new MartialArt(character) { Rating = before };
			character.MartialArts.Add(art);
			for (int i = 0; i < advantages; i++)
				art.Advantages.Add(new MartialArtAdvantage(character));
			for (int i = 0; i < maneuvers; i++)
				character.MartialArtManeuvers.Add(new MartialArtManeuver(character));

			CreationLimit limit = new CreationLimits(character).AssignRating(art, wanted);

			Assert.Equal(expected, art.Rating + " " + limit);
		}

		// The other art has a rating of 2.
		[Theory]
		[InlineData(1, 4, "None")]
		[InlineData(1, 5, "MartialArtManeuvers")]
		[InlineData(3, 4, "None")]
		[InlineData(3, 5, "MartialArtManeuvers")]
		public void LosingOneOfTwoMartialArts(int rating, int maneuvers, string expected)
		{
			Character character = new Character { BuildMethod = BP };
			MartialArt art = new MartialArt(character) { Rating = rating };
			character.MartialArts.AddRange(new[] { new MartialArt(character) { Rating = 2 }, art });
			character.MartialArtManeuvers.AddRange(Enumerable.Range(0, maneuvers).Select(i => new MartialArtManeuver(character)));

			Assert.Equal(expected, new CreationLimits(character).ForLosingMartialArt(art).ToString());
		}

		[Fact]
		public void ResonanceBoundsTheSelectedComplexForm()
		{
			FormHost.Shared.OpenChecked(DeleteButtonTests.TechnomancerInCreation, (form, character) =>
			{
				TreeView tree = FormHost.ControlField<TreeView>(form, "treComplexForms");
				tree.SelectedNode = tree.Nodes.Cast<TreeNode>().First(node => node.Nodes.Count > 0).Nodes[0];
				TechProgram selected = character.TechPrograms.Single(program => program.InternalId == (string)tree.SelectedNode.Tag);
				selected.MaxRating = 0;
				NumericUpDown rating = FormHost.ControlField<NumericUpDown>(form, "nudComplexFormRating");

				FormHost.ControlField<NumericUpDown>(form, "nudRES").Value = 2;

				Assert.Equal(2, rating.Maximum);
				foreach (int value in new[] { 1, 2, 1 })
				{
					rating.Value = value;
					Assert.Equal(value, selected.Rating);
				}

				rating.Value = 2;
				FormHost.ControlField<NumericUpDown>(form, "nudRES").Value = 1;
				Assert.Equal(1, selected.Rating);
				Assert.Equal(selected.DisplayName, tree.SelectedNode.Text);

				selected.MaxRating = 2;
				FormHost.ControlField<NumericUpDown>(form, "nudRES").Value = 3;
				Assert.Equal(2, rating.Maximum);
			}, loaded: WithEqualAttributes);
		}

		[Fact]
		public void AddingAMartialArt()
		{
			AssertSteps(@"
-- 400 BP
-- Aikido 2/0
	opens Select a Martial Art
20 and rating 2
	You cannot spend more than 35 BP on Positive Qualities.
21 and rating 2
-- FreePositiveQualities 1
	opens Select a Martial Art
1 of them free
	You cannot spend more than 35 BP on Positive Qualities.
36 and rating 2
	opens Select a Martial Art
house rule
	opens Select a Martial Art
ignored rules
-- 400 Karma
-- Aikido 2/0
	opens Select a Martial Art
20 and rating 2
	You cannot spend more than 70 Karma on Positive Qualities.
21 and rating 2
-- FreePositiveQualities 1
	opens Select a Martial Art
1 of them free
	You cannot spend more than 70 Karma on Positive Qualities.
36 and rating 2
	opens Select a Martial Art
house rule
	opens Select a Martial Art
ignored rules", steps =>
			{
				foreach (CharacterBuildMethod method in new[] { BP, Karma })
				{
					steps.Budget(method, 400);
					steps.Arts("Aikido 2/0");
					steps.Qualities(20);
					steps.Click("cmdAddMartialArt_Click", "20 and rating 2");
					steps.Qualities(21);
					steps.Click("cmdAddMartialArt_Click", "21 and rating 2");
					steps.Improve(Improvement.ImprovementType.FreePositiveQualities, 1);
					steps.Click("cmdAddMartialArt_Click", "1 of them free");
					steps.Qualities(36);
					steps.Click("cmdAddMartialArt_Click", "36 and rating 2");
					steps.Character.Options.ExceedPositiveQualities = true;
					steps.Click("cmdAddMartialArt_Click", "house rule");
					steps.Character.Options.ExceedPositiveQualities = false;
					steps.Character.IgnoreRules = true;
					steps.Click("cmdAddMartialArt_Click", "ignored rules");
				}
			});
		}

		[Fact]
		public void AddingAManeuverOrAnAdvantage()
		{
			AssertSteps(@"
-- 400 BP
	You may only have 2 Maneuvers per Martial Art Rating.
no art
-- Aikido 1/0, Boxing 1/0
	opens Select a Maneuver
3 of 4
	You may only have 2 Maneuvers per Martial Art Rating.
4 of 4
	opens Select a Maneuver
ignored rules
-- Aikido 2/1, Boxing 4/0
	opens Select an Advantage
1 of 2
-- Aikido 2/2, Boxing 4/0
	You may only have 1 Advantage per Rating of Aikido.
2 of 2
	opens Select an Advantage
ignored rules", steps =>
			{
				steps.Budget(BP, 400);
				steps.Arts();
				steps.Click("cmdAddManeuver_Click", "no art");
				steps.Arts("Aikido 1/0", "Boxing 1/0");
				steps.Maneuvers(3);
				steps.Click("cmdAddManeuver_Click", "3 of 4");
				steps.Maneuvers(4);
				steps.Click("cmdAddManeuver_Click", "4 of 4");
				steps.Character.IgnoreRules = true;
				steps.Click("cmdAddManeuver_Click", "ignored rules");
				steps.Character.IgnoreRules = false;
				steps.Arts("Aikido 2/1", "Boxing 4/0");
				steps.Select("Aikido");
				steps.Click("tsMartialArtsAddAdvantage_Click", "1 of 2");
				steps.Arts("Aikido 2/2", "Boxing 4/0");
				steps.Select("Aikido");
				steps.Click("tsMartialArtsAddAdvantage_Click", "2 of 2");
				steps.Character.IgnoreRules = true;
				steps.Click("tsMartialArtsAddAdvantage_Click", "ignored rules");
			});
		}

		[Fact]
		public void AddingAMetamagic()
		{
			AssertAddingAMetamagic(@"
-- 400 BP
MAG 2 = 2
	Your Initiate Grade must be higher than 0 to select Metamagics.
grade 0, 0 free, 0 paid
	opens Select a Metamagic
grade 2, 1 free, 0 paid
	An additional Metamagic will cost 15 Karma. Are you sure you want to add a new Metamagic?
	opens Select a Metamagic
grade 2, 2 free, 0 paid
	You may only have a number of Metamagics equal to your MAG + Initiate Grade.
grade 2, 1 free, 3 paid
	An additional Metamagic will cost 15 Karma. Are you sure you want to add a new Metamagic?
	opens Select a Metamagic
grade 2, 2 free, 1 paid
	You may only have a number of Metamagics equal to your MAG + Initiate Grade.
grade 2, 2 free, 2 paid
	You may only have a number of Metamagics equal to your MAG + Initiate Grade.
grade 2, 2 free, 9 paid
	An additional Metamagic will cost 15 Karma. Are you sure you want to add a new Metamagic?
	opens Select a Metamagic
grade 2, 3 free, 0 paid
	You may only have a number of Metamagics equal to your MAG + Initiate Grade.
grade 2, 4 free, 0 paid
	You may only have a number of Metamagics equal to your MAG + Initiate Grade.
grade 2, 4 free, 0 paid", DeleteButtonTests.MagicianInCreation);
		}

		[Fact]
		public void AddingAnEcho()
		{
			AssertAddingAMetamagic(@"
-- 400 BP
RES 2 = 2
	Your Submersion Grade must be higher than 0 to select Echoes.
grade 0, 0 free, 0 paid
	opens Select an Echo
grade 2, 1 free, 0 paid
	An additional Echo will cost you 15 Karma. Are you sure you want to add a new Echo?
	opens Select an Echo
grade 2, 2 free, 0 paid
	You may only have a number of Echoes equal to your RES + Submersion Grade.
grade 2, 1 free, 3 paid
	An additional Echo will cost you 15 Karma. Are you sure you want to add a new Echo?
	opens Select an Echo
grade 2, 2 free, 1 paid
	You may only have a number of Echoes equal to your RES + Submersion Grade.
grade 2, 2 free, 2 paid
	You may only have a number of Echoes equal to your RES + Submersion Grade.
grade 2, 2 free, 9 paid
	An additional Echo will cost you 15 Karma. Are you sure you want to add a new Echo?
	opens Select an Echo
grade 2, 3 free, 0 paid
	You may only have a number of Echoes equal to your RES + Submersion Grade.
grade 2, 4 free, 0 paid
	You may only have a number of Echoes equal to your RES + Submersion Grade.
grade 2, 4 free, 0 paid", DeleteButtonTests.TechnomancerInCreation);
		}

		private static void AssertAddingAMetamagic(string expected, string fixture)
		{
			AssertSteps(expected, steps =>
			{
				string attribute = steps.Character.MAGEnabled ? "MAG" : "RES";
				steps.Budget(BP, 400);
				steps.Set(attribute, 2);
				steps.Metamagics(grade: 0, free: 0, paid: 0);
				steps.Metamagics(grade: 2, free: 1, paid: 0);
				steps.Metamagics(grade: 2, free: 2, paid: 0);
				steps.Metamagics(grade: 2, free: 1, paid: 3);
				steps.Metamagics(grade: 2, free: 2, paid: 1);
				steps.Metamagics(grade: 2, free: 2, paid: 2);
				steps.Metamagics(grade: 2, free: 2, paid: 9);
				steps.Metamagics(grade: 2, free: 3, paid: 0);
				steps.Metamagics(grade: 2, free: 4, paid: 0);
				steps.Character.IgnoreRules = true;
				steps.Metamagics(grade: 2, free: 4, paid: 0);
			}, fixture: fixture, buttons: new[] { FormHost.IDYES, FormHost.IDCANCEL, FormHost.IDOK });
		}

		[Fact]
		public void RaisingTheGrade()
		{
			AssertRaisingTheGrade(@"
-- 400 BP
MAG 2 = 2
raised = 1
raised = 2
	Your Initiate Grade cannot exceed your MAG Attribute.
raised = 2
	Your Initiate Grade cannot exceed your MAG Attribute.
raised = 2", DeleteButtonTests.MagicianInCreation);
		}

		[Fact]
		public void RaisingTheSubmersionGrade()
		{
			AssertRaisingTheGrade(@"
-- 400 BP
RES 2 = 2
raised = 1
raised = 2
	Your Submersion Grade cannot exceed your RES Attribute.
raised = 2
	Your Submersion Grade cannot exceed your RES Attribute.
raised = 2", DeleteButtonTests.TechnomancerInCreation);
		}

		private static void AssertRaisingTheGrade(string expected, string fixture)
		{
			AssertSteps(expected, steps =>
			{
				steps.Budget(BP, 400);
				steps.Set(steps.Character.MAGEnabled ? "MAG" : "RES", 2);
				steps.Grade(0);
				steps.Raise();
				steps.Raise();
				steps.Raise();
				steps.Character.IgnoreRules = true;
				steps.Raise();
			}, fixture: fixture);
		}

		// One open form for all steps: opening it takes most of the time.
		private sealed class Steps
		{
			internal const string Marker = "step";

			private readonly Form form;
			internal readonly Character Character;

			public Steps(Form form, Character character)
			{
				this.form = form;
				Character = character;
			}

			// Attributes at their minimum, no martial arts, no qualities, every rule in force.
			public void Budget(CharacterBuildMethod method, int budget)
			{
				Character.IgnoreRules = true;
				foreach (string name in Primary.Concat(new[] { "EDG", "MAG", "RES" }))
					Field(name).Value = Field(name).Minimum;
				Arts();
				Maneuvers(0);
				Character.Improvements.Clear();
				Character.BuildMethod = method;
				Character.BuildPoints = budget;
				Character.BuildKarma = budget;
				Character.MetatypeBP = 0;
				Character.Options.SpecialAttributeKarmaLimit = false;
				Character.Options.AllowExceedAttributeBP = false;
				Character.Options.ExceedPositiveQualities = false;
				Character.IgnoreRules = false;
				typeof(frmCreate).GetMethod("FollowBudget", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, null);
				Say("-- " + budget + " " + method);
			}

			public void Set(string name, int value)
			{
				Field(name).Value = value;
				Assert.Equal(Field(name).Value, Character.GetAttribute(name).Value);
				Say(name + " " + value + " = " + Field(name).Value);
			}

			public void Improve(Improvement.ImprovementType type, int value)
			{
				Character.Improvements.Add(new Improvement { ImproveType = type, Value = value, Enabled = true });
				Say("-- " + type + " " + value);
			}

			// The negative and the uncounted quality must not matter.
			public void Qualities(int points)
			{
				Character.Qualities.Clear();
				foreach (int part in new[] { 5, points - 5 })
					Character.Qualities.Add(new Quality(Character) { Type = QualityType.Positive, BP = part });
				Character.Qualities.Add(new Quality(Character) { Type = QualityType.Positive, BP = 30, ContributeToLimit = false });
				Character.Qualities.Add(new Quality(Character) { Type = QualityType.Negative, BP = -10 });
			}

			// "name rating/advantages"
			public void Arts(params string[] arts)
			{
				Character.Qualities.Clear();
				Character.MartialArts.Clear();
				Tree.Nodes[0].Nodes.Clear();
				foreach (string[] art in arts.Select(text => text.Split(' ', '/')))
				{
					MartialArt added = new MartialArt(Character);
					added.Create(KarmaUndoTests.Data("martialarts.xml", "/chummer/martialarts/martialart", art[0]), Character);
					added.Rating = int.Parse(art[1]);
					for (int i = 0; i < int.Parse(art[2]); i++)
						added.Advantages.Add(new MartialArtAdvantage(Character));
					Character.MartialArts.Add(added);
					new FormFunctions(Character).CreateMartialArtTreeNode(added, Tree, null);
				}
				if (arts.Length > 0)
					Say("-- " + string.Join(", ", arts));
			}

			public void Maneuvers(int count)
			{
				Character.MartialArtManeuvers.Clear();
				Tree.Nodes[1].Nodes.Clear();
				for (int i = 0; i < count; i++)
				{
					Character.MartialArtManeuvers.Add(new MartialArtManeuver(Character));
					Tree.Nodes[1].Nodes.Add("maneuver");
				}
			}

			public void Select(string art)
			{
				Tree.SelectedNode = Tree.Nodes[0].Nodes.Cast<TreeNode>().Single(node => (string)node.Tag == art);
				FormHost.Click(form, "treMartialArts_AfterSelect", new TreeViewEventArgs(Tree.SelectedNode));
			}

			public void Rate(string art, int rating)
			{
				Select(art);
				Rating.Value = rating;
				Assert.Equal(Rating.Value, Character.MartialArts.Single(entry => entry.Name == art).Rating);
				Say(art + " " + rating + " = " + Rating.Value);
			}

			public void Click(string handler, string step)
			{
				FormHost.Click(form, handler);
				Say(step);
			}

			public void Metamagics(int grade, int free, int paid)
			{
				Grade(grade);
				Character.Metamagics.Clear();
				for (int i = 0; i < free + paid; i++)
					Character.Metamagics.Add(new Metamagic(Character) { PaidWithKarma = i >= free });
				Click("cmdAddMetamagic_Click", "grade " + grade + ", " + free + " free, " + paid + " paid");
			}

			public void Grade(int grade)
			{
				if (Character.MAGEnabled)
					Character.InitiateGrade = grade;
				else
					Character.SubmersionGrade = grade;
				GradeLabel.Text = grade.ToString();
			}

			public void Raise()
			{
				FormHost.Click(form, "cmdImproveInitiation_Click");
				Assert.Equal(GradeLabel.Text, KarmaUndoTests.Grade(Character).ToString());
				Say("raised = " + GradeLabel.Text);
			}

			private NumericUpDown Field(string name)
			{
				return FormHost.ControlField<NumericUpDown>(form, "nud" + name);
			}

			private NumericUpDown Rating => FormHost.ControlField<NumericUpDown>(form, "nudMartialArtsRating");

			private TreeView Tree => FormHost.ControlField<TreeView>(form, "treMartialArts");

			private Label GradeLabel => FormHost.ControlField<Label>(form, "lblInitiateGrade");

			// A message box of its own: the host lists it in order with those of the form.
			private static void Say(string line)
			{
				MessageBox.Show(line, Marker);
			}
		}

		private static void AssertSteps(string expected, Action<Steps> run, Func<string, string> rename = null,
			string fixture = DeleteButtonTests.MagicianInCreation, int[] buttons = null)
		{
			List<string> dialogs = new List<string>();
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture, (form, character) => run(new Steps(form, character)),
				dialog =>
				{
					dialogs.Add(dialog.Text);
					return false;
				}, WithEqualAttributes, buttons);

			IEnumerable<string> lines = result.DialogTitles.Zip(result.DialogTexts, (title, text) =>
				title == Steps.Marker ? Message(text) : "\t" + (dialogs.Contains(title) ? "opens " + title : Message(text)));
			string seen = string.Join("\n", lines);
			FinishProbe.AssertSame(expected, rename == null ? seen : rename(seen));
		}

		// The text of a message box is the last one of its children.
		internal static string Message(string text)
		{
			int start = text.LastIndexOf('[') + 1;
			return text.Substring(start, text.LastIndexOf(']') - start);
		}

		private static void WithEqualAttributes(Character character)
		{
			character.Improvements.Clear();
			character.Metamagics.Clear();
			character.InitiationGrades.Clear();
			character.InitiationEnabled = true;
			foreach (string name in Primary.Concat(new[] { "EDG", "MAG", "RES" }))
			{
				Attribute attribute = character.GetAttribute(name);
				attribute.MetatypeMinimum = 1;
				attribute.MetatypeMaximum = 6;
				attribute.MetatypeAugmentedMaximum = 9;
				attribute.Value = 1;
			}
		}
	}
}
