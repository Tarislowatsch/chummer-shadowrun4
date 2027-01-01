using System;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - enemies may give 25 BP or 50 Karma, together with negative qualities 35 BP or 70 Karma
	// - an enemy is written "connection/loyalty/group", with "free" behind it if it gives no points
	[Collection(AppHost.Collection)]
	public class EnemyLimitTests
	{
		private const CharacterBuildMethod BP = CharacterBuildMethod.BP;
		private const CharacterBuildMethod Karma = CharacterBuildMethod.Karma;

		[Theory]
		[InlineData(BP, "5/5/2 5/5/2", 0, "5/5/2 5/5/2 = -24 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/6/0", 0, "6/6/0 6/6/0 = -24 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/5/0", 0, "6/6/0 6/5/0 1/1/0 = -25 BP")]
		[InlineData(Karma, "5/5/2 5/5/2", 0, "5/5/2 5/5/2 = -48 Karma [50 Karma]")]
		[InlineData(Karma, "6/6/0 6/6/0", 0, "6/6/0 6/6/0 = -48 Karma [50 Karma]")]
		[InlineData(Karma, "6/6/0 6/5/0", 0, "6/6/0 6/5/0 1/1/0 = -50 Karma")]
		[InlineData(BP, "6/6/0free 6/6/0free", 0, "6/6/0free 6/6/0free 1/1/0 = -2 BP")]
		[InlineData(BP, "1/1/0", 31, "1/1/0 1/1/0 = -4 BP")]
		[InlineData(BP, "1/1/0", 32, "1/1/0 = -2 BP [35 BP]")]
		[InlineData(Karma, "1/1/0", 31, "1/1/0 1/1/0 = -8 Karma")]
		[InlineData(Karma, "1/1/0", 32, "1/1/0 = -4 Karma [70 Karma]")]
		public void AddingAnEnemy(CharacterBuildMethod method, string enemies, int qualities, string expected)
		{
			Assert.Equal(expected, After(method, enemies, qualities, form => Call(form, "cmdAddEnemy_Click", form, EventArgs.Empty)));
		}

		// The last enemy gets the new value.
		[Theory]
		[InlineData(BP, "6/6/0 6/5/0 1/1/0", 0, "connection", 6, "6/6/0 6/5/0 1/1/0 = -25 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/5/0 1/1/0", 0, "loyalty", 6, "6/6/0 6/5/0 1/1/0 = -25 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/5/0 1/1/0", 0, "members", 3, "6/6/0 6/5/0 1/1/0 = -25 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/4/0 1/1/0", 0, "connection", 2, "6/6/0 6/4/0 2/1/0 = -25 BP")]
		[InlineData(BP, "6/6/0 6/4/0 1/1/0", 0, "loyalty", 4, "6/6/0 6/4/0 1/2/0 = -25 BP [25 BP]")]
		[InlineData(Karma, "6/6/0 6/4/0 1/1/0", 0, "connection", 2, "6/6/0 6/4/0 2/1/0 = -50 Karma")]
		[InlineData(Karma, "6/6/0 6/4/0 1/1/0", 0, "connection", 4, "6/6/0 6/4/0 2/1/0 = -50 Karma [50 Karma]")]
		[InlineData(Karma, "6/6/0 6/5/0 1/1/0", 0, "connection", 6, "6/6/0 6/5/0 1/1/0 = -50 Karma [50 Karma]")]
		[InlineData(Karma, "6/6/0 6/5/0 1/1/0", 0, "loyalty", 6, "6/6/0 6/5/0 1/1/0 = -50 Karma [50 Karma]")]
		[InlineData(BP, "1/1/0", 32, "loyalty", 4, "1/2/0 = -3 BP [35 BP]")]
		[InlineData(BP, "1/1/0", 32, "connection", 4, "2/1/0 = -3 BP [35 BP]")]
		[InlineData(BP, "1/1/0", 32, "members", 3, "1/1/0 = -2 BP [35 BP]")]
		[InlineData(Karma, "1/1/0", 32, "loyalty", 4, "1/2/0 = -6 Karma [70 Karma]")]
		[InlineData(BP, "6/6/0free 6/5/0free 1/1/0", 0, "connection", 6, "6/6/0free 6/5/0free 6/1/0 = -7 BP")]
		[InlineData(BP, "6/6/0 6/5/0 6/6/0free", 0, "free", 0, "6/6/0 6/5/0 6/6/0free = -23 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/5/0 1/1/0free", 0, "free", 0, "6/6/0 6/5/0 1/1/0 = -25 BP")]
		[InlineData(BP, "6/6/0 6/5/0 1/1/2free", 0, "free", 0, "6/6/0 6/5/0 1/1/0 = -25 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/6/0 5/5/0", 0, "free", 1, "6/6/0 6/6/0 5/5/0free = -24 BP")]
		[InlineData(BP, "6/6/0 6/6/0 5/5/0", 0, "nothing", 0, "6/6/0 6/6/0 5/5/0 = -34 BP")]
		[InlineData(BP, "6/6/0 6/6/0 5/5/2", 0, "nothing", 0, "6/6/0 6/6/0 5/5/2 = -36 BP")]
		[InlineData(BP, "6/6/0 6/6/0 5/5/0", 0, "members", 1, "6/6/0 6/6/0 5/5/0 = -34 BP [25 BP]")]
		public void ChangingAnEnemy(CharacterBuildMethod method, string enemies, int qualities, string change, int value, string expected)
		{
			Assert.Equal(expected, After(method, enemies, qualities, form => Change(form, change, value),
				answer: dialog => FormHost.Confirm<frmSelectContactConnection>(dialog, () => ChangeGroup(dialog, change, value))));
		}

		// - Combat Paralysis gives 20 BP, in Karma twice that
		// - the enemies count with the cost of a contact
		[Theory]
		[InlineData(BP, "6/6/0 2/1/0", 1, "6/6/0 2/1/0 = -15 BP added")]
		[InlineData(BP, "6/6/0 2/2/0", 1, "6/6/0 2/2/0 = -16 BP [35 BP]")]
		[InlineData(Karma, "6/6/0 2/1/0", 2, "6/6/0 2/1/0 = -30 Karma added")]
		[InlineData(Karma, "6/6/0 2/2/0", 2, "6/6/0 2/2/0 = -32 Karma [70 Karma]")]
		[InlineData(BP, "4/3/0", 2, "4/3/0 = -14 BP added")]
		[InlineData(BP, "4/4/0", 2, "4/4/0 = -16 BP [35 BP]")]
		[InlineData(Karma, "6/4/0", 3, "6/4/0 = -30 Karma added")]
		[InlineData(Karma, "6/5/0", 3, "6/5/0 = -33 Karma [70 Karma]")]
		[InlineData(BP, "6/6/0 2/1/0 1/1/0free", 1, "6/6/0 2/1/0 1/1/0free = -15 BP added")]
		public void AddingANegativeQuality(CharacterBuildMethod method, string enemies, int contactCost, string expected)
		{
			string added = "";
			string seen = After(method, enemies, 0, form =>
			{
				Call(form, "cmdAddQuality_Click", form, EventArgs.Empty);
				added = FormHost.CharacterOf(form).Qualities.Any(quality => quality.Name == "Combat Paralysis")
					? " added" : "";
			}, character =>
			{
				character.Qualities.Clear();
				character.Options.BPContact = contactCost;
				character.Options.KarmaContact = contactCost;
			}, dialog => KarmaPurchaseTests.PickQuality(dialog, "Combat Paralysis", "Negative"));

			Assert.Equal(expected, seen + added);
		}

		[Fact]
		public void EveryChangeIsChecked()
		{
			Assert.Equal("6/6/0 6/5/0 1/1/0 = -25 BP [25 BP] [25 BP]", After(BP, "6/6/0 6/5/0 1/1/0", 0, form =>
			{
				Change(form, "connection", 4);
				Change(form, "loyalty", 4);
			}));
		}

		// A free enemy cannot make up for the others.
		[Fact]
		public void ChangingAFreeEnemyAboveTheLimit()
		{
			Assert.Equal("6/6/0 6/6/0 3/1/0free = -24 BP", After(BP, "6/6/0 6/6/0 1/1/0free", 35, form => Change(form, "connection", 3)));
		}

		// Enemy points over the limit of 50 Karma, total points over the limit of 70 Karma.
		[Theory]
		[InlineData("6/6/0 2/2/0", 0, 3, 3, 0, 0)]
		[InlineData("6/6/0 3/2/0", 0, 3, 3, 1, 0)]
		[InlineData("6/6/0 6/2/0", 0, 3, 3, 4, 0)]
		[InlineData("6/6/0", 11, 3, 3, 0, 0)]
		[InlineData("6/6/0", 12, 3, 3, 0, 1)]
		[InlineData("6/6/0 6/6/0", 12, 1, 1, 0, 0)]
		[InlineData("6/6/0 6/6/0", 12, 0, 0, 0, 0)]
		[InlineData("6/6/0 6/6/0", 0, 3, 2, 8, 1)]
		[InlineData("6/5/0", 20, 3, 2, 0, 1)]
		[InlineData("6/6/0 6/2/0", 25, 1, 2, 0, 0)]
		[InlineData("6/6/0", 36, 0, 2, 0, 2)]
		public void APartOfAPointCountsAsAWholeOne(string enemies, int qualities, int contactCost, int qualityCost, int enemiesOver, int totalOver)
		{
			Character character = With(new Character(), Karma, enemies, qualities);
			character.Options.KarmaContact = contactCost;
			character.Options.KarmaQuality = qualityCost;

			EnemyLimit limit = new EnemyLimit(character);

			Assert.Equal(new[] { enemiesOver, totalOver }, new[] { limit.EnemiesOver, limit.TotalOver });
		}

		[Fact]
		public void EnemiesCountWithTheirCostInBuildPointsToo()
		{
			Character character = With(new Character(), BP, "6/6/0", 12);
			Assert.Equal(0, new EnemyLimit(character).TotalOver);

			character.Options.BPContact = 2;
			Assert.Equal(1, new EnemyLimit(character).TotalOver);
		}

		[Fact]
		public void OnlyEnemiesAndCountedNegativeQualitiesUseUpTheLimit()
		{
			Character character = With(new Character(), BP, "3/3/0", 30);
			Assert.Equal(1, new EnemyLimit(character).TotalOver);

			character.Contacts.Add(new Contact(character) { EntityType = ContactType.Contact, Connection = 6 });
			// Different values: counted by mistake, they must not cancel out.
			character.Qualities.Add(new Quality(character) { Type = QualityType.Positive, BP = 10 });
			character.Qualities.Add(new Quality(character) { Type = QualityType.Negative, BP = -20, ContributeToLimit = false });
			Assert.Equal(1, new EnemyLimit(character).TotalOver);

			// Free negative qualities are saved with a negative value.
			character.Improvements.Add(new Improvement
			{
				ImproveType = Improvement.ImprovementType.FreeNegativeQualities, Value = -5, Enabled = true,
			});
			Assert.Equal(0, new EnemyLimit(character).TotalOver);
		}

		// - enemies above 25 BP: saved before the limit counted the group rating, or edited by hand
		// - 35 BP of qualities with paid enemies: saved with the house rule, opened without it
		// - the free enemy needs neither, the quality dialog does not count it
		[Theory]
		[InlineData(BP, "6/6/0 6/6/0 5/5/0", 0, "6/6/0 6/6/0 5/5/0 = -34 BP")]
		[InlineData(Karma, "6/6/0 6/6/0 5/5/0", 0, "6/6/0 6/6/0 5/5/0 = -68 Karma")]
		[InlineData(BP, "6/6/0 6/6/0 5/5/0 2/2/0", 0, "6/6/0 6/6/0 5/5/0 2/2/0 = -38 BP")]
		[InlineData(Karma, "6/6/0 6/6/0 5/5/0 2/2/0", 0, "6/6/0 6/6/0 5/5/0 2/2/0 = -76 Karma")]
		[InlineData(BP, "3/3/0 2/2/0", 35, "3/3/0 2/2/0 = -10 BP")]
		[InlineData(BP, "5/5/0free 2/2/0", 31, "5/5/0free 2/2/0 = -4 BP")]
		[InlineData(BP, "1/5/0free 6/6/0", 23, "1/5/0free 6/6/0 = -12 BP")]
		public void Opening(CharacterBuildMethod method, string enemies, int qualities, string expected)
		{
			Assert.Equal(expected, After(method, enemies, qualities, form => { }));
		}

		// Far above the limit: one step cannot make up for it.
		[Theory]
		[InlineData("connection", 4, "6/6/0 6/6/0 1/3/0 = -28 BP [25 BP]")]
		[InlineData("loyalty", 4, "6/6/0 6/6/0 3/1/0 = -28 BP [25 BP]")]
		[InlineData("loyalty", 1, "6/6/0 6/6/0 3/1/0 = -28 BP [25 BP]")]
		public void ChangingAnEnemyFarAboveTheLimit(string change, int value, string expected)
		{
			Assert.Equal(expected, After(BP, "6/6/0 6/6/0 3/3/0", 35, form => Change(form, change, value)));
		}

		[Fact]
		public void IgnoredRulesAndTheHouseRuleLiftTheLimits()
		{
			Action<Form> add = form => Call(form, "cmdAddEnemy_Click", form, EventArgs.Empty);

			Assert.Equal("6/6/0 6/6/0 1/1/0 = -26 BP", After(BP, "6/6/0 6/6/0", 35, add, character => character.IgnoreRules = true));
			Assert.Equal("6/6/0 6/5/0 1/1/0 = -25 BP", After(BP, "6/6/0 6/5/0", 35, add, character => character.Options.ExceedNegativeQualities = true));
			Assert.Equal("6/6/0 6/6/0 = -24 BP [25 BP]", After(BP, "6/6/0 6/6/0", 35, add, character => character.Options.ExceedNegativeQualities = true));
		}

		private static void Change(Form form, string change, int value)
		{
			ContactControl row = FormHost.ControlField<Panel>(form, "panEnemies").Controls.Cast<ContactControl>().Last();
			switch (change)
			{
				case "connection":
					Enter(row, "nudConnection", value);
					break;
				case "loyalty":
					Enter(row, "nudLoyalty", value);
					break;
				case "members":
				case "free":
				case "nothing":
					FormHost.Click(row, "cmdGroup_Click");
					break;
				default:
					throw new ArgumentException(change);
			}
		}

		// "nothing" is OK without a change, as after a new name or colour.
		private static void ChangeGroup(Form dialog, string change, int value)
		{
			if (change == "members")
				FormHost.ControlField<ComboBox>(dialog, "cboMembership").SelectedIndex = value;
			if (change == "free")
				FormHost.ControlField<CheckBox>(dialog, "chkFreeContact").Checked = value == 1;
		}

		// Through the field, as a user would: the property writes its own value back over the handler's.
		private static void Enter(ContactControl row, string field, int value)
		{
			((NumericUpDown)row.Controls.Find(field, true).Single()).Value = value;
		}

		private static void Call(Form form, string method, params object[] arguments)
		{
			typeof(frmCreate).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(form, arguments);
		}

		private static string After(CharacterBuildMethod method, string enemies, int qualities, Action<Form> act,
			Action<Character> options = null, Func<Form, bool> answer = null)
		{
			string seen = "";
			FormHost.Result result = FormHost.Shared.Open(Fixtures.MagicianInCreation, (form, character) =>
			{
				act(form);
				seen = string.Join(" ", character.Contacts.Where(contact => contact.EntityType == ContactType.Enemy).Select(Describe))
					+ " = " + FormHost.ControlField<Label>(form, "lblEnemiesBP").Text;
				return null;
			}, answer: shown => answer != null && answer(shown), loaded: character =>
			{
				With(character, method, enemies, qualities);
				if (options != null)
					options(character);
			});
			if (result.Error != null)
				return (result.Error.InnerException ?? result.Error).GetType().Name;
			return seen + string.Concat(result.DialogTexts
				.Where(text => !text.EndsWith("-> answered")).Select(text => " [" + Limit(text) + "]"));
		}

		private static Character With(Character character, CharacterBuildMethod method, string enemies, int qualities)
		{
			character.BuildMethod = method;
			character.Contacts.Clear();
			character.Qualities.Clear();
			character.Qualities.Add(new Quality(character) { Name = "Probe", Type = QualityType.Negative, BP = -qualities });
			foreach (string enemy in enemies.Split(' '))
				character.Contacts.Add(Parse(character, enemy));
			return character;
		}

		// The message names the limit that was hit.
		private static string Limit(string message)
		{
			return new[] { "25 BP", "35 BP", "50 Karma", "70 Karma" }.SingleOrDefault(message.Contains) ?? message;
		}

		private static string Describe(Contact enemy)
		{
			return enemy.Connection + "/" + enemy.Loyalty + "/" + enemy.Group + (enemy.Free ? "free" : "");
		}

		private static Contact Parse(Character character, string enemy)
		{
			int[] values = enemy.Replace("free", "").Split('/').Select(int.Parse).ToArray();
			return new Contact(character)
			{
				EntityType = ContactType.Enemy, Connection = values[0], Loyalty = values[1], Membership = values[2],
				Free = enemy.EndsWith("free"),
			};
		}
	}
}
