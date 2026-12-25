using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// What finishing a character in creation checks and changes.
	[Collection(AppHost.Collection)]
	public class FinishCreationTests : FinishTestBase
	{
		private const CharacterBuildMethod BP = CharacterBuildMethod.BP;
		private const CharacterBuildMethod Karma = CharacterBuildMethod.Karma;

		private static readonly string Backup = BackupOf("FinishCreationTests");

		public FinishCreationTests() : base(Backup)
		{
		}

		[Fact]
		public void EachBrokenRuleIsNamed()
		{
			FinishProbe.AssertComplaints(@"
BP 0:
BP -1: 1 BP over allotted limit
Karma 0:
Karma -3: 3 Karma over allotted limit
Nuyen 0:
Nuyen -19800: 19,800¥ over your Nuyen total
Essence 0.01:
Essence 0: 0.01 over the Essence limit
Essence -0.5: 0.51 over the Essence limit
no stream: No Technomancer Stream has been selected
stream:", new Dictionary<string, Action<Character>>
			{
				{ "BP 0", character => { } },
				{ "BP -1", character => FinishProbe.SetRemainingPoints(character, -1) },
				{ "Karma 0", character => SetKarma(character, 0) },
				{ "Karma -3", character => SetKarma(character, -3) },
				{ "Nuyen 0", character => NuyenBudgetTests.SetNuyen(character, BP, 0) },
				{ "Nuyen -19800", character => SetNuyen(character, -19800) },
				{ "Essence 0.01", character => FinishProbe.AddEssenceCost(character, "5.99") },
				{ "Essence 0", character => FinishProbe.AddEssenceCost(character, "6") },
				{ "Essence -0.5", character => FinishProbe.AddEssenceCost(character, "6.5") },
				{ "no stream", character => FinishProbe.SetTechnomancer(character, "") },
				{ "stream", character => FinishProbe.SetTechnomancer(character, "Cyberadept") },
			});
		}

		[Fact]
		public void AMundaneCharacterNeedsNoTradition()
		{
			Assert.True(FinishProbe.Finish(character =>
			{
				character.MagicianEnabled = false;
				character.MagicTradition = "";
				FinishProbe.SetRemainingPoints(character, 0);
			}).Finished);
		}

		// 50 critters and one metatype have no Essence at all.
		[Fact]
		public void AMetatypeWithoutEssenceBreaksNoLimit()
		{
			decimal essence = -1;
			FinishProbe.Outcome outcome = FinishProbe.Finish(character =>
			{
				character.ESS.MetatypeMaximum = 0;
				FinishProbe.SetRemainingPoints(character, 0);
			}, after: (form, character) => essence = character.Essence);

			Assert.Equal(0, essence);
			Assert.True(outcome.Finished);
		}

		[Fact]
		public void WithoutABudgetThePointsAreNotChecked()
		{
			FinishProbe.AssertComplaints(@"
BP:
Karma:", new Dictionary<string, Action<Character>>
			{
				{ "BP", character => character.BuildPoints = 0 },
				{ "Karma", character => character.BuildMethod = Karma },
			}, character => character.BuildPoints = 0);
		}

		private static readonly string[] Places =
		{
			"Gear", "Gear/Gear", "Gear/Gear/Gear", "Gear/Gear/Gear/Gear",
			"Cyberware", "Cyberware/Cyberware", "Cyberware/Cyberware/Cyberware",
			"Cyberware/Gear", "Cyberware/Gear/Gear", "Cyberware/Gear/Gear/Gear", "Cyberware/Gear/Gear/Gear/Gear",
			"Cyberware/Cyberware/Gear", "Cyberware/Cyberware/Gear/Gear", "Cyberware/Cyberware/Gear/Gear/Gear",
			"Armor", "Armor/ArmorMod", "Armor/Gear", "Armor/Gear/Gear", "Armor/Gear/Gear/Gear",
			"Weapon", "Weapon/WeaponMod", "Weapon/Accessory",
			"Weapon/Accessory/Gear", "Weapon/Accessory/Gear/Gear", "Weapon/Accessory/Gear/Gear/Gear",
			"Vehicle", "Vehicle/VehicleMod", "Vehicle/VehicleMod/Weapon",
			"Vehicle/VehicleMod/Weapon/WeaponMod", "Vehicle/VehicleMod/Weapon/Accessory",
			"Vehicle/Gear", "Vehicle/Gear/Gear", "Vehicle/Gear/Gear/Gear",
		};

		// The fourth level of gear and the third of cyberware are not checked
		[Fact]
		public void AnItemAboveTheAvailabilityIsNamed()
		{
			FinishProbe.AssertComplaints(@"
Gear: above 12: Over
Gear/Gear: above 12: Over
Gear/Gear/Gear: above 12: Over
Gear/Gear/Gear/Gear:
Cyberware: above 12: Over
Cyberware/Cyberware: above 12: Over
Cyberware/Cyberware/Cyberware:
Cyberware/Gear: above 12: Over
Cyberware/Gear/Gear: above 12: Over
Cyberware/Gear/Gear/Gear: above 12: Over
Cyberware/Gear/Gear/Gear/Gear:
Cyberware/Cyberware/Gear: above 12: Over
Cyberware/Cyberware/Gear/Gear: above 12: Over
Cyberware/Cyberware/Gear/Gear/Gear: above 12: Over
Armor: above 12: Over
Armor/ArmorMod: above 12: Over
Armor/Gear: above 12: Over
Armor/Gear/Gear: above 12: Over
Armor/Gear/Gear/Gear: above 12: Over
Weapon: above 12: Over
Weapon/WeaponMod: above 12: Over
Weapon/Accessory: above 12: Over
Weapon/Accessory/Gear: above 12: Over
Weapon/Accessory/Gear/Gear: above 12: Over
Weapon/Accessory/Gear/Gear/Gear: above 12: Over
Vehicle: above 12: Over
Vehicle/VehicleMod: above 12: Over
Vehicle/VehicleMod/Weapon: above 12: Over
Vehicle/VehicleMod/Weapon/WeaponMod: above 12: Over
Vehicle/VehicleMod/Weapon/Accessory: above 12: Over
Vehicle/Gear: above 12: Over
Vehicle/Gear/Gear: above 12: Over
Vehicle/Gear/Gear/Gear: above 12: Over", Places.ToDictionary(place => place, place => (Action<Character>)(character =>
			{
				FinishProbe.Put(character, place, "13R", "Over");
				FinishProbe.Put(character, place, "12F", "Within");
			})));
		}

		// - a surcharge raises the availability of what it is built into
		// - loose gear has nothing to raise and counts itself
		[Fact]
		public void ASurchargeCountsWhereItIsBuiltIn()
		{
			string[] holders = { "Cyberware", "Armor", "Weapon", "Vehicle", "Vehicle/VehicleMod/Weapon" };
			FinishProbe.AssertComplaints(@"
Gear: above 12: Item
Gear/Gear: above 12: Holder1
Gear/Gear/Gear: above 12: Holder2
Gear/Gear/Gear/Gear: above 12: Holder3
Cyberware/Cyberware: above 12: Holder1
Cyberware/Cyberware/Cyberware: above 12: Holder2
Cyberware/Gear:
Cyberware/Gear/Gear: above 12: Holder2
Cyberware/Gear/Gear/Gear: above 12: Holder3
Cyberware/Gear/Gear/Gear/Gear: above 12: Holder4
Cyberware/Cyberware/Gear:
Cyberware/Cyberware/Gear/Gear: above 12: Holder3
Cyberware/Cyberware/Gear/Gear/Gear: above 12: Holder4
Armor/ArmorMod: above 12: Holder1
Armor/Gear: above 12: Holder1
Armor/Gear/Gear: above 12: Holder2
Armor/Gear/Gear/Gear: above 12: Holder3
Weapon/WeaponMod:
Weapon/Accessory:
Weapon/Accessory/Gear:
Weapon/Accessory/Gear/Gear: above 12: Holder3
Weapon/Accessory/Gear/Gear/Gear: above 12: Holder4
Vehicle/VehicleMod:
Vehicle/VehicleMod/Weapon/WeaponMod:
Vehicle/VehicleMod/Weapon/Accessory:
Vehicle/Gear:
Vehicle/Gear/Gear: above 12: Holder2
Vehicle/Gear/Gear/Gear: above 12: Holder3", Places.Except(holders).ToDictionary(place => place, place =>
				(Action<Character>)(character => FinishProbe.Put(character, place, "+13R"))));
		}

		// Biofeedback is +12R, its own surcharge of 1 lifts it above the limit.
		[Fact]
		public void LooseGearCountsWithItsSurcharges()
		{
			FinishProbe.AssertComplaints(@"
+12R:
+12R with +1: above 12: Item", new Dictionary<string, Action<Character>>
			{
				{ "+12R", character => FinishProbe.Put(character, "Gear", "+12R") },
				{ "+12R with +1", character => FinishProbe.Add(character, FinishProbe.Put(character, "Gear", "+12R"), "Gear", avail: "+1") },
			});
		}

		// Built-in armor mods are the exception.
		[Fact]
		public void BuiltInPartsAreNotChecked()
		{
			string[] parts = Places.Where(place => place.EndsWith("Mod") || place.EndsWith("Accessory")).ToArray();
			FinishProbe.AssertComplaints(@"
Armor/ArmorMod: above 12: Item
Weapon/WeaponMod:
Weapon/Accessory:
Vehicle/VehicleMod:
Vehicle/VehicleMod/Weapon/WeaponMod:
Vehicle/VehicleMod/Weapon/Accessory:", parts.ToDictionary(place => place, place =>
				(Action<Character>)(character => FinishProbe.Put(character, place, "13R", included: true))));
		}

		[Fact]
		public void RestrictedGearAllowsSomeItems()
		{
			Func<int, Action<Character>> items = count => character =>
			{
				character.Improvements.Add(ProbeObjects.NewImprovement(Improvement.ImprovementType.RestrictedItemCount,
					"", "", 2, Improvement.ImprovementSource.Custom, "Probe", true));
				character.MaximumAvailability = 8;
				for (int i = 1; i <= count; i++)
					FinishProbe.Put(character, "Armor", "9", "Item" + i);
			};
			FinishProbe.AssertComplaints(@"
2:
3: 1 more items with Avail higher than 8 than allowed > Item1 > Item2 > Item3
4: 2 more items with Avail higher than 8 than allowed > Item1 > Item2 > Item3 > Item4", new Dictionary<string, Action<Character>>
				{ { "2", items(2) }, { "3", items(3) }, { "4", items(4) } });
		}

		// - "full" uses up the capacity, "over" one more than that
		// - only gear and cyberware have plugins with a capacity of their own
		[Fact]
		public void OverfilledItemsAreCounted()
		{
			string[] places =
			{
				"Armor", "Armor/Gear", "Weapon", "Weapon/Underbarrel", "Gear", "Gear/Gear", "Gear/Gear/Gear",
				"Cyberware", "Cyberware/Cyberware", "Cyberware/Cyberware/Cyberware", "Cyberware/Gear",
				"Vehicle", "Vehicle/Weapon", "Vehicle/Weapon/Underbarrel",
				"Vehicle/Gear", "Vehicle/Gear/Gear", "Vehicle/Gear/Gear/Gear",
				"Vehicle/VehicleMod/Weapon", "Vehicle/VehicleMod/Weapon/Underbarrel", "Vehicle/VehicleMod/Cyberware",
			};
			Dictionary<string, Action<Character>> cases = places.ToDictionary(place => place, place =>
				(Action<Character>)(character =>
			{
				character.Options.EnforceCapacity = true;
				character.Options.ArmorSuitCapacity = true;
				Fill(character, FinishProbe.Put(character, place, "0"), 0);
				Fill(character, FinishProbe.Put(character, place, "0"), 1);
				Fill(character, FinishProbe.Put(character, place, "0"), 1);
			}));
			cases.Add("not enforced", character => Fill(character, FinishProbe.Put(character, "Gear", "0"), 1));
			FinishProbe.AssertComplaints(@"
Armor: 2 items over their Capacity.
Armor/Gear:
Weapon: 2 items over their Capacity.
Weapon/Underbarrel: 2 items over their Capacity.
Gear: 2 items over their Capacity.
Gear/Gear: 2 items over their Capacity.
Gear/Gear/Gear:
Cyberware: 2 items over their Capacity.
Cyberware/Cyberware: 2 items over their Capacity.
Cyberware/Cyberware/Cyberware:
Cyberware/Gear:
Vehicle: 2 items over their Capacity.
Vehicle/Weapon: 2 items over their Capacity.
Vehicle/Weapon/Underbarrel: 2 items over their Capacity.
Vehicle/Gear: 2 items over their Capacity.
Vehicle/Gear/Gear: 2 items over their Capacity.
Vehicle/Gear/Gear/Gear:
Vehicle/VehicleMod/Weapon: 2 items over their Capacity.
Vehicle/VehicleMod/Weapon/Underbarrel: 2 items over their Capacity.
Vehicle/VehicleMod/Cyberware:
not enforced:", cases);
		}

		[Fact]
		public void TheRestOfTheKarmaIsCutToTheCarryover()
		{
			string kept = "";
			foreach (int rest in new[] { 5, 6 })
			{
				FinishProbe.Outcome outcome = FinishProbe.Finish(character =>
				{
					character.Karma = 1;
					character.Options.KarmaCarryover = 5;
					SetKarma(character, rest);
				}, buttons: new[] { FormHost.IDYES }, after: (form, character) =>
					kept += (kept == "" ? "" : ", ") + rest + " -> " + character.Karma);
				Assert.True(outcome.Finished);
				kept += outcome.Dialogs.Length == 2 ? " after a question" : "";
			}
			Assert.Equal("5 -> 1, 6 -> 5 after a question", kept);
		}

		// The multiplier decides, not the dice and not the order.
		[Theory]
		[InlineData("4/100 3/500 5/200",
			"3D6 + 0 x 500 = 1500¥, Probe,Probe,Probe, in the tree: Low")]
		[InlineData("", "1D6 + 0 x 10 = 10¥, Street, in the tree: Low,Street")]
		public void TheBestLifestyleGivesTheStartingNuyen(string lifestyles, string expected)
		{
			string owned = "";
			FinishProbe.Outcome outcome = FinishProbe.Finish(character =>
			{
				foreach (string lifestyle in lifestyles.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
					AddLifestyle(character, int.Parse(lifestyle.Split('/')[0]), int.Parse(lifestyle.Split('/')[1]));
			}, after: (form, character) => owned = character.Nuyen + "¥, "
				+ string.Join(",", character.Lifestyles.Select(lifestyle => lifestyle.Name)) + ", in the tree: "
				+ string.Join(",", FormHost.ControlField<TreeView>(form, "treLifestyles").Nodes[0].Nodes
					.Cast<TreeNode>().Select(node => node.Text)));

			Assert.True(outcome.Finished);
			FinishProbe.AssertSame(expected, outcome.Roll + " = " + owned);
		}

		// - three times the dice is the most, a debt has no such limit
		// - a debt rounds away from zero: 50¥ already cost a point
		[Theory]
		[InlineData(99, "3D6 + 0 x 50 = 150")]
		[InlineData(100, "3D6 + 1 x 50 = 200")]
		[InlineData(50000, "3D6 + 9 x 50 = 600")]
		[InlineData(-50, "3D6 + -1 x 50 = 100")]
		[InlineData(-100, "3D6 + -1 x 50 = 100")]
		[InlineData(-5000, "3D6 + -50 x 50 = 0")]
		public void EachHundredNuyenLeftChangeTheStartingRoll(int rest, string expected)
		{
			int nuyen = -1;
			FinishProbe.Outcome outcome = FinishProbe.Finish(character =>
			{
				character.IgnoreRules = true;
				SetNuyen(character, rest);
				AddLifestyle(character, 3, 50);
			}, after: (form, character) => nuyen = character.Nuyen);

			Assert.True(outcome.Finished);
			Assert.Equal(expected, outcome.Roll + " = " + nuyen);
		}

		[Fact]
		public void IgnoredRulesFinishWithoutAComplaint()
		{
			FinishProbe.Outcome outcome = FinishProbe.Finish(character =>
			{
				character.IgnoreRules = true;
				character.MagicTradition = "";
				FinishProbe.Put(character, "Gear", "20F");
				FinishProbe.SetRemainingPoints(character, -10);
			});

			Assert.True(outcome.Finished);
			Assert.Single(outcome.Dialogs);
		}

		// The group keeps its rating, only its mark changes
		[Fact]
		public void AGroupBreaksWhenASkillHasAnotherRating()
		{
			string groups = "";
			FinishProbe.Outcome outcome = FinishProbe.Finish(character =>
			{
				SetGroup(character, "Athletics", 2);
				SetGroup(character, "Stealth", 3);
				character.Skills.Last(skill => skill.SkillGroup == "Stealth").Rating = 4;
				FinishProbe.SetRemainingPoints(character, 0);
			}, after: (form, character) => groups = string.Join(", ", character.SkillGroups
				.Where(group => group.Name == "Athletics" || group.Name == "Stealth")
				.Select(group => group.Name + " " + group.Rating + (group.Broken ? " broken" : ""))));

			Assert.True(outcome.Finished);
			Assert.Equal("Athletics 2, Stealth 3 broken", groups);
		}

		// - the copy keeps what finishing takes away
		// - without the tick on Created there is none
		[Theory]
		[InlineData(true, true, "Karma 77, lifestyles 0, created False")]
		[InlineData(true, false, "none")]
		[InlineData(false, true, "none")]
		public void TheBackupHoldsTheCharacterBeforeTheCareer(bool option, bool ticked, string expected)
		{
			string name = "";
			FinishProbe.Finish(character =>
			{
				character.FileName = Path.Combine("somewhere", "FinishCreationTests.chum");
				character.Options.CreateBackupOnCareer = option;
				character.Karma = 77;
				SetKarma(character, 20);
			}, form =>
			{
				FormHost.ControlField<CheckBox>(form, "chkCharacterCreated").Checked = ticked;
				FinishProbe.Validate(form);
			}, new[] { FormHost.IDYES }, (form, character) => name = character.FileName);

			Assert.Equal(Path.Combine("somewhere", "FinishCreationTests.chum"), name);
			Assert.Equal(expected, Saved(Backup));
		}

		// Without a file name the alias names the copy, then the name, then a part of a GUID.
		[Theory]
		[InlineData("FinishCreationTests", "Other", "^FinishCreationTests$")]
		[InlineData("", "FinishCreationTests", "^FinishCreationTests$")]
		[InlineData("", "", "^[0-9a-f]{12}$")]
		public void ABackupOfAnUnsavedCharacterIsNamed(string alias, string name, string expected)
		{
			string[] before = Backups();
			FinishProbe.Finish(character =>
			{
				character.FileName = "";
				character.Alias = alias;
				character.Name = name;
				character.Options.CreateBackupOnCareer = true;
			}, form =>
			{
				FormHost.ControlField<CheckBox>(form, "chkCharacterCreated").Checked = true;
				FinishProbe.Validate(form);
			});

			string added = Assert.Single(Backups().Except(before));
			File.Delete(added);
			Assert.EndsWith(" (Create Mode).chum", added);
			Assert.Matches(expected, Path.GetFileName(added).Replace(" (Create Mode).chum", ""));
		}

		private static string[] Backups()
		{
			return Directory.Exists(BackupFolder) ? Directory.GetFiles(BackupFolder) : new string[0];
		}

		private static string Saved(string file)
		{
			if (!File.Exists(file))
				return "none";
			Character saved = new Character { FileName = file };
			saved.Load();
			return "Karma " + saved.Karma + ", lifestyles " + saved.Lifestyles.Count + ", created " + saved.Created;
		}

		private static void SetKarma(Character character, int remaining)
		{
			character.BuildMethod = Karma;
			FinishProbe.SetRemainingPoints(character, remaining);
		}

		private static void SetNuyen(Character character, int rest)
		{
			NuyenBudgetTests.SetNuyen(character, BP, rest);
		}

		private static void AddLifestyle(Character character, int dice, int multiplier)
		{
			character.Lifestyles.Add(new Lifestyle(character) { Name = "Probe", Dice = dice, Multiplier = multiplier });
		}

		private static void SetGroup(Character character, string name, int group)
		{
			SkillGroup found = character.SkillGroups.Single(candidate => candidate.Name == name);
			found.Rating = group;
			found.Broken = false;
			foreach (Skill skill in character.Skills.Where(skill => skill.SkillGroup == name))
				skill.Rating = group;
		}

		// Uses up the item's own capacity and the given number on top.
		private static void Fill(Character character, object item, int over)
		{
			string part = "[" + (2 + over) + "]";
			switch (item)
			{
				case Gear gear:
					gear.Capacity = "2";
					((Gear)FinishProbe.Add(character, item, "Gear")).Capacity = part;
					break;
				case Cyberware ware:
					// The holder sees the second half.
					ware.Capacity = "2/[0]";
					((Cyberware)FinishProbe.Add(character, item, "Cyberware")).Capacity = part;
					break;
				case Armor armor:
					armor.ArmorCapacity = "2";
					((ArmorMod)FinishProbe.Add(character, item, "ArmorMod")).ArmorCapacity = part;
					break;
				case Weapon _:
					((WeaponMod)FinishProbe.Add(character, item, "WeaponMod")).Slots = 6 + over;
					break;
				case Vehicle _:
					((VehicleMod)FinishProbe.Add(character, item, "VehicleMod")).Slots = (4 + over).ToString();
					break;
				default:
					throw new ArgumentException(item.GetType().Name);
			}
		}
	}
}
