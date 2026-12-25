using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No form here: the mutation job runs this class once per mutant.
	[Collection(AppHost.Collection)]
	public class CreationCheckTests
	{
		private static readonly Dictionary<string, Action<Character>> Cases = new Dictionary<string, Action<Character>>
		{
			{ "nothing", character => { } },
			{ "points", character => FinishProbe.SetRemainingPoints(character, -3) },
			{ "35 of qualities", character => AddQuality(character, 35) },
			{ "36 of qualities", character => AddQuality(character, 36) },
			{ "26 of enemies", character => AddEnemies(character) },
			{ "nuyen", character => NuyenBudgetTests.SetNuyen(character, CharacterBuildMethod.BP, -19800) },
			{ "essence left", character => FinishProbe.AddEssenceCost(character, "5.99") },
			{ "essence", character => FinishProbe.AddEssenceCost(character, "6.5") },
			{ "no essence", character => character.ESS.MetatypeMaximum = 0 },
			{ "no tradition", character => character.MagicianEnabled = true },
			{ "tradition", character => { character.MagicianEnabled = true; character.MagicTradition = "Hermetic"; } },
			{ "no stream", character => FinishProbe.SetTechnomancer(character, "") },
			{ "stream", character => FinishProbe.SetTechnomancer(character, "Cyberadept") },
			{ "avail 12F", character => FinishProbe.Put(character, "Gear", "12F") },
			{ "avail 13", character => FinishProbe.Put(character, "Gear", "13") },
			{ "avail 13R", character => FinishProbe.Put(character, "Gear", "13R") },
			{ "avail 13F", character => FinishProbe.Put(character, "Gear", "13F") },
			{ "loose surcharge", character => FinishProbe.Put(character, "Gear", "+13R") },
			{ "loose surcharge with a part", character =>
				FinishProbe.Add(character, FinishProbe.Put(character, "Gear", "+12R"), "Gear", avail: "+1") },
			{ "surcharge", character => FinishProbe.Put(character, "Weapon/Accessory/Gear", "+13R") },
			{ "built in", character => FinishProbe.Put(character, "Weapon/WeaponMod", "13R", included: true) },
			{ "two items", character => { FinishProbe.Put(character, "Armor", "13", "A"); FinishProbe.Put(character, "Armor", "20", "B"); } },
			{ "one allowed", character => { Allow(character, 1); FinishProbe.Put(character, "Armor", "13"); } },
			{ "one above the allowed", character =>
				{ Allow(character, 1); FinishProbe.Put(character, "Armor", "13", "A"); FinishProbe.Put(character, "Armor", "20", "B"); } },
			{ "all", character =>
				{
					character.MagicianEnabled = true;
					FinishProbe.AddEssenceCost(character, "7", "13");
					FinishProbe.SetTechnomancer(character, "");
					NuyenBudgetTests.SetNuyen(character, CharacterBuildMethod.BP, -5);
					character.Options.EnforceCapacity = true;
					Overfill(FinishProbe.Put(character, "Armor", "0"));
					FinishProbe.SetRemainingPoints(character, -1);
				} },
		};

		private static void AddQuality(Character character, int points)
		{
			character.Qualities.Add(new Quality(character) { Name = "Probe", Type = QualityType.Negative, BP = -points });
			FinishProbe.SetRemainingPoints(character, 0);
		}

		// Two enemies: one alone gives at most 20 BP.
		private static void AddEnemies(Character character)
		{
			for (int i = 0; i < 2; i++)
				character.Contacts.Add(new Contact(character) { EntityType = ContactType.Enemy, Connection = 12, Loyalty = 1 });
			FinishProbe.SetRemainingPoints(character, 0);
		}

		private static void Allow(Character character, int items)
		{
			character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.RestrictedItemCount,
				"", "", items, Improvement.ImprovementSource.Custom, "Probe", true));
		}

		private static Character NewCharacter(Action<Character> arrange)
		{
			Character character = new Character { MaximumAvailability = 12 };
			character.ESS.MetatypeMaximum = 6;
			FinishProbe.SetRemainingPoints(character, 0);
			arrange(character);
			return character;
		}

		private static string Seen(CreationCheck check)
		{
			return string.Join("; ", check.Problems.Select(problem => problem.Rule + " " + problem.Excess.ToString(CultureInfo.InvariantCulture)
				+ (problem.Limit > 0 ? " of " + problem.Limit : "")
				+ string.Concat(problem.Items.Select(item => " " + item.Name)))) + (check.Passed ? "passed" : "");
		}

		[Fact]
		public void EachBrokenRuleIsReported()
		{
			FinishProbe.AssertSame(@"
nothing: passed
points: Points 3
35 of qualities: passed
36 of qualities: NegativeQualities 1 of 35
26 of enemies: Enemies 1 of 25
nuyen: Nuyen 19800
essence left: passed
essence: Essence 0.51
no essence: passed
no tradition: Tradition 0
tradition: passed
no stream: Stream 0
stream: passed
avail 12F: passed
avail 13: Availability 1 of 12 Item
avail 13R: Availability 1 of 12 Item
avail 13F: Availability 1 of 12 Item
loose surcharge: Availability 1 of 12 Item
loose surcharge with a part: Availability 1 of 12 Item
surcharge: passed
built in: passed
two items: Availability 2 of 12 A B
one allowed: passed
one above the allowed: Availability 1 of 12 A B
all: Points 1; Nuyen 5; Essence 1.01; Tradition 0; Stream 0; Availability 1 of 12 Item; Capacity 1", string.Join("\n", Cases.Select(entry =>
				entry.Key + ": " + Seen(new CreationCheck(NewCharacter(entry.Value))))));
		}

		[Fact]
		public void ACharacterThatIgnoresTheRulesPassesWithItsProblems()
		{
			Character character = NewCharacter(Cases["points"]);
			character.IgnoreRules = true;

			Assert.Equal("Points 3passed", Seen(new CreationCheck(character)));
		}

		[Fact]
		public void WithoutABudgetThePointsMayRunOut()
		{
			Character character = new Character { BuildPoints = 0, MetatypeBP = 3 };
			character.ESS.MetatypeMaximum = 6;
			CreationCheck check = new CreationCheck(character);

			Assert.Equal("passed -3", Seen(check) + " " + check.PointsLeft);
		}

		[Theory]
		[InlineData(CharacterBuildMethod.BP, 0, 750, false, true)]
		[InlineData(CharacterBuildMethod.BP, 400, 0, false, false)]
		[InlineData(CharacterBuildMethod.BP, 0, 750, true, false)]
		[InlineData(CharacterBuildMethod.Karma, 400, 0, false, true)]
		[InlineData(CharacterBuildMethod.Karma, 0, 750, false, false)]
		[InlineData(CharacterBuildMethod.Karma, 400, 0, true, true)]
		public void OnlyTheBudgetOfTheOwnMethodCounts(
			CharacterBuildMethod method, int points, int karma, bool critter, bool freestyle)
		{
			Assert.Equal(freestyle, BuildPointCalculator.IsFreestyle(new Character
				{ BuildMethod = method, BuildPoints = points, BuildKarma = karma, IsCritter = critter }));
		}

		[Fact]
		public void TheNuyenLeftIncludeADebt()
		{
			Assert.Equal(-19800, new CreationCheck(NewCharacter(Cases["nuyen"])).NuyenLeft);
		}

		// A capacity below zero is overfilled without any part.
		private static void Overfill(object item)
		{
			switch (item)
			{
				case Gear gear:
					gear.Capacity = "-1";
					break;
				case Cyberware ware:
					ware.Capacity = "-1";
					break;
				case Armor armor:
					armor.ArmorCapacity = "-1";
					break;
				case Weapon weapon:
					weapon.WeaponMods.Add(new WeaponMod(null) { Slots = 7 });
					break;
				case Vehicle vehicle:
					vehicle.Mods.Add(new VehicleMod(null) { Slots = "5", Avail = "0" });
					break;
			}
		}

		[Theory]
		[InlineData("Armor", 1)]
		[InlineData("Weapon", 1)]
		[InlineData("Vehicle", 1)]
		[InlineData("Cyberware/Cyberware", 1)]
		[InlineData("Vehicle/VehicleMod/Cyberware", 0)]
		[InlineData("Gear", 1)]
		[InlineData("Gear/Gear", 1)]
		[InlineData("Gear/Gear/Gear", 0)]
		[InlineData("Armor/Gear", 0)]
		[InlineData("Vehicle/Gear", 1)]
		[InlineData("Vehicle/Gear/Gear", 1)]
		[InlineData("Vehicle/Gear/Gear/Gear", 0)]
		public void OverfilledItemsAreCountedWhereTheCapacityIsChecked(string path, int count)
		{
			Character character = new Character();
			FinishProbe.Put(character, path, "0");
			int before = OverfilledItems.Count(character);
			Overfill(FinishProbe.Put(character, path, "0"));

			Assert.Equal("0 " + count, before + " " + OverfilledItems.Count(character));
		}

		[Theory]
		[InlineData(true, "Capacity 1")]
		[InlineData(false, "passed")]
		public void TheCapacityIsCheckedOnlyIfTheOptionSaysSo(bool enforced, string expected)
		{
			Character character = NewCharacter(owner => Overfill(FinishProbe.Put(owner, "Armor", "0")));
			character.Options.EnforceCapacity = enforced;

			Assert.Equal(expected, Seen(new CreationCheck(character)));
		}
	}
}
