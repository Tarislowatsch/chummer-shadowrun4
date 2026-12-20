using System;
using System.Drawing;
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

		// Known defect: each enemy adds the sum so far, not its own points. Three of 18 BP should lose nothing.
		[Theory]
		[InlineData(2, 0)]
		[InlineData(3, 1)]
		[InlineData(4, 25)]
		public void SeveralEnemiesReachTheRefundLimitTooEarly(int enemies, int lost)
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
