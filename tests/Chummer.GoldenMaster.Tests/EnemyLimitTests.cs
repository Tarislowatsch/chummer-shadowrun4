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
		[InlineData(BP, "6/6/0 6/5/0 1/1/0", 0, "group", 3, "6/6/0 6/5/0 1/1/0 = -25 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/4/0 1/1/0", 0, "connection", 2, "6/6/0 6/4/0 2/1/0 = -25 BP")]
		[InlineData(BP, "6/6/0 6/4/0 1/1/0", 0, "loyalty", 4, "6/6/0 6/4/0 1/2/0 = -25 BP [25 BP]")]
		[InlineData(Karma, "6/6/0 6/4/0 1/1/0", 0, "connection", 2, "6/6/0 6/4/0 2/1/0 = -50 Karma")]
		[InlineData(Karma, "6/6/0 6/4/0 1/1/0", 0, "connection", 4, "ArgumentOutOfRangeException")]
		[InlineData(Karma, "6/6/0 6/5/0 1/1/0", 0, "connection", 6, "ArgumentOutOfRangeException")]
		[InlineData(Karma, "6/6/0 6/5/0 1/1/0", 0, "loyalty", 6, "ArgumentOutOfRangeException")]
		[InlineData(BP, "1/1/0", 32, "loyalty", 4, "1/2/0 = -3 BP [35 BP]")]
		[InlineData(BP, "1/1/0", 32, "connection", 4, "2/1/0 = -3 BP [35 BP]")]
		[InlineData(BP, "1/1/0", 32, "group", 4, "1/1/0 = -2 BP [35 BP]")]
		[InlineData(Karma, "1/1/0", 32, "loyalty", 4, "1/2/0 = -6 Karma [70 Karma]")]
		[InlineData(BP, "6/6/0free 6/5/0free 1/1/0", 0, "connection", 6, "6/6/0free 6/5/0free 1/1/0 = -2 BP [25 BP]")]
		[InlineData(BP, "6/6/0 6/5/0 6/6/0free", 0, "free", 0, "6/6/0 6/5/0 6/6/0 = -23 BP [25 BP]")]
		public void ChangingAnEnemy(CharacterBuildMethod method, string enemies, int qualities, string change, int value, string expected)
		{
			Assert.Equal(expected, After(method, enemies, qualities, form => Change(form, change, value)));
		}

		// - above the limit: saved with the house rule, opened without it
		// - the free enemy needs no house rule, the quality dialog does not count it
		[Theory]
		[InlineData(BP, "6/6/0 6/6/0 5/5/0", 0, "6/6/0 6/6/0 5/5/0 = -34 BP")]
		[InlineData(Karma, "6/6/0 6/6/0 5/5/0", 0, "6/6/0 6/6/0 5/5/0 = -68 Karma")]
		[InlineData(BP, "6/6/0 6/6/0 5/5/0 2/2/0", 0, "ArgumentOutOfRangeException")]
		[InlineData(Karma, "6/6/0 6/6/0 5/5/0 2/2/0", 0, "ArgumentOutOfRangeException")]
		[InlineData(BP, "3/3/0 2/2/0", 35, "ArgumentOutOfRangeException")]
		[InlineData(BP, "5/5/0free 2/2/0", 31, "ArgumentOutOfRangeException")]
		[InlineData(BP, "1/5/0free 6/6/0", 23, "1/5/0free 6/6/0 = -12 BP")]
		public void Opening(CharacterBuildMethod method, string enemies, int qualities, string expected)
		{
			Assert.Equal(expected, After(method, enemies, qualities, form => { }));
		}

		// Far above the limit: one step cannot make up for it.
		[Theory]
		[InlineData("connection", 4, "ArgumentOutOfRangeException")]
		[InlineData("loyalty", 4, "ArgumentOutOfRangeException")]
		[InlineData("loyalty", 1, "ArgumentOutOfRangeException")]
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
				// The dialog writes to the contact, then the row raises its event.
				case "group":
					row.ContactObject.Membership = value;
					Call(form, "objEnemy_ConnectionGroupRatingChanged", row);
					break;
				case "free":
					row.ContactObject.Free = false;
					Call(form, "objEnemy_ConnectionGroupRatingChanged", row);
					break;
				default:
					throw new ArgumentException(change);
			}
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
			Action<Character> options = null)
		{
			string seen = "";
			FormHost.Result result = FormHost.Shared.Open(@"examples\Combat Mage.chum", (form, character) =>
			{
				act(form);
				seen = string.Join(" ", character.Contacts.Where(contact => contact.EntityType == ContactType.Enemy).Select(Describe))
					+ " = " + FormHost.ControlField<Label>(form, "lblEnemiesBP").Text;
				return null;
			}, answer: dialog => false, loaded: character =>
			{
				character.BuildMethod = method;
				character.Contacts.Clear();
				character.Qualities.Clear();
				character.Qualities.Add(new Quality(character) { Name = "Probe", Type = QualityType.Negative, BP = -qualities });
				foreach (string enemy in enemies.Split(' '))
					character.Contacts.Add(Parse(character, enemy));
				if (options != null)
					options(character);
			});
			if (result.Error != null)
				return (result.Error.InnerException ?? result.Error).GetType().Name;
			return seen + string.Concat(result.DialogTexts.Select(text => " [" + Limit(text) + "]"));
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
