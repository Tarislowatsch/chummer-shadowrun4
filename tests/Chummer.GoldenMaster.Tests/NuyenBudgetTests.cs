using System;
using System.Collections.Generic;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// No form here: the mutation job runs this class once per mutant.
	[Collection(AppHost.Collection)]
	public class NuyenBudgetTests
	{
		[Theory]
		[InlineData(CharacterBuildMethod.BP, 0, 0, 0)]
		[InlineData(CharacterBuildMethod.BP, 3, 0, 15000)]
		[InlineData(CharacterBuildMethod.BP, 3, 700, 15700)]
		[InlineData(CharacterBuildMethod.Karma, 3, 700, 8200)]
		public void EachPointBuysNuyenAndABonusAddsToThem(CharacterBuildMethod method, int points, int bonus, int total)
		{
			NuyenBudget budget = new NuyenBudget(NewCharacter(method, points, bonus));

			Assert.Equal(total + " | " + total, budget.Total + " | " + budget.Remaining);
		}

		private static readonly Dictionary<string, Action<Character>> Items = new Dictionary<string, Action<Character>>
		{
			{ "Cyberware", character => character.Cyberware.Add(new Cyberware(character) { Cost = "300" }) },
			{ "Armor", character => character.Armor.Add(new Armor(character) { Cost = 300 }) },
			{ "Weapon", character => character.Weapons.Add(new Weapon(character) { Cost = 300 }) },
			{ "Gear", character => character.Gear.Add(new Gear(character) { Cost = "300", Quantity = 1 }) },
			{ "Lifestyle", character => character.Lifestyles.Add(new Lifestyle(character) { Cost = 100, Months = 3, Percentage = 100 }) },
			{ "Vehicle", character => character.Vehicles.Add(new Vehicle(character) { Cost = "300" }) },
		};

		public static IEnumerable<object[]> ItemNames()
		{
			foreach (string name in Items.Keys)
				yield return new object[] { name };
		}

		// Two of a kind: a sum that stops at the first one must fail.
		[Theory]
		[MemberData(nameof(ItemNames))]
		public void EveryItemIsPaidFromTheTotal(string name)
		{
			Character character = NewCharacter(CharacterBuildMethod.BP, 1, 0);
			Items[name](character);
			Items[name](character);

			NuyenBudget budget = new NuyenBudget(character);

			Assert.Equal("5000 | 4400", budget.Total + " | " + budget.Remaining);
		}

		[Fact]
		public void EquipmentAboveTheTotalLeavesANegativeRest()
		{
			Character character = NewCharacter(CharacterBuildMethod.BP, 0, 0);
			Items["Armor"](character);

			Assert.Equal(-300, new NuyenBudget(character).Remaining);
		}

		// A Banshee costs 1,000,000,000¥: three of them pass the end of an int.
		[Fact]
		public void TheDearestVehiclesStillLeaveADebt()
		{
			Character character = NewCharacter(CharacterBuildMethod.BP, 0, 0);
			for (int i = 0; i < 3; i++)
				character.Vehicles.Add(new Vehicle(character) { Cost = "1000000000" });

			Assert.Equal(-3000000000, new NuyenBudget(character).Remaining);
		}

		private static Character NewCharacter(CharacterBuildMethod method, int points, int bonus)
		{
			Character character = new Character { NuyenBP = points };
			SetNuyen(character, method, bonus);
			return character;
		}

		internal static void SetNuyen(Character character, CharacterBuildMethod method, int bonus)
		{
			character.BuildMethod = method;
			character.Options.NuyenPerBP = 5000;
			character.Options.KarmaNuyenPer = 2500;
			if (bonus != 0)
				character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.Nuyen, "", "", bonus,
					Improvement.ImprovementSource.Custom, "Probe", true));
		}
	}
}
