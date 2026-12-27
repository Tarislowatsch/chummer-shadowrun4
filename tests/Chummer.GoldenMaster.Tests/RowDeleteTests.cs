using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Deleting one contact, enemy, pet, spirit or sprite, through the row's own Delete button.
	[Collection(AppHost.Collection)]
	public class RowDeleteTests
	{
		private const string Career = @"Another Rainy Night\Thomas McAllister.chum";
		private const string Creation = @"examples\Combat Mage.chum";
		private static readonly string[] All = { "A", "B", "C", "D" };

		// The last row alone never showed the loss: nothing follows it.
		public static IEnumerable<object[]> Cases
		{
			get
			{
				foreach (string fixture in new[] { Career, Creation })
					foreach (string panel in new[] { "panContacts", "panEnemies", "panPets", "panSpirits", "panSprites" })
						foreach (string deleted in new[] { "B", "D" })
							yield return new object[] { fixture, panel, deleted };
			}
		}

		[Theory]
		[MemberData(nameof(Cases))]
		public void OnlyTheDeletedRowLeavesTheCharacter(string fixture, string panel, string deleted)
		{
			string[] expected = All.Where(name => name != deleted).ToArray();

			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				Control.ControlCollection rows = FormHost.ControlField<Panel>(form, panel).Controls;
				Assert.Equal(All, rows.Cast<Control>().Select(NameOf));
				int[] places = rows.Cast<Control>().Select(row => row.Top).ToArray();

				FormHost.Click(rows.Cast<Control>().Single(row => NameOf(row) == deleted), "cmdDelete_Click");

				Assert.Equal(expected, Names(character, panel));
				Assert.Equal(expected, rows.Cast<Control>().Select(NameOf));
				// The rows below close the gap.
				Assert.Equal(places.Take(3), rows.Cast<Control>().Select(row => row.Top));
				Assert.Equal(expected, Names(SavedAndLoaded(character), panel));
			}, loaded: character =>
			{
				character.Options.ConfirmDelete = false;
				character.Options.ConfirmKarmaExpense = false;
				character.Karma = 100;
				character.Contacts.Clear();
				character.Spirits.Clear();
				foreach (string name in All)
					Add(character, panel, name);
			});
		}

		// - the group rating counts towards the karma
		// - the price per point is KarmaQuality, not KarmaContact
		[Fact]
		public void DeletingAnEnemyInCareerCostsItsPoints()
		{
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				FormHost.Click(FormHost.ControlField<Panel>(form, "panEnemies").Controls[0], "cmdDelete_Click");

				Assert.Equal(100 - 7 * 5, character.Karma);
			}, loaded: character =>
			{
				character.Options.ConfirmDelete = false;
				character.Options.ConfirmKarmaExpense = false;
				character.Options.KarmaQuality = 5;
				character.Options.KarmaContact = 3;
				character.Karma = 100;
				character.Contacts.Clear();
				character.Contacts.Add(Enemy(character));
			});
		}

		// 7 points.
		internal static Contact Enemy(Character character)
		{
			return new Contact(character) { Name = "A", EntityType = ContactType.Enemy, Connection = 3, Loyalty = 2, Membership = 2 };
		}

		private static void Add(Character character, string panel, string name)
		{
			if (IsSpirit(panel))
				character.Spirits.Add(new Spirit(character) { Name = name, EntityType = SpiritOf(panel), Force = 1 });
			else
				character.Contacts.Add(new Contact(character) { Name = name, EntityType = ContactOf(panel), Connection = 1, Loyalty = 1 });
		}

		private static string[] Names(Character character, string panel)
		{
			return IsSpirit(panel)
				? character.Spirits.Where(spirit => spirit.EntityType == SpiritOf(panel)).Select(spirit => spirit.Name).ToArray()
				: character.Contacts.Where(contact => contact.EntityType == ContactOf(panel)).Select(contact => contact.Name).ToArray();
		}

		private static string NameOf(Control row)
		{
			if (row is SpiritControl)
				return ((SpiritControl)row).SpiritObject.Name;
			return (row is PetControl ? ((PetControl)row).ContactObject : ((ContactControl)row).ContactObject).Name;
		}

		private static bool IsSpirit(string panel)
		{
			return panel == "panSpirits" || panel == "panSprites";
		}

		private static SpiritType SpiritOf(string panel)
		{
			return panel == "panSpirits" ? SpiritType.Spirit : SpiritType.Sprite;
		}

		private static ContactType ContactOf(string panel)
		{
			return panel == "panContacts" ? ContactType.Contact : panel == "panEnemies" ? ContactType.Enemy : ContactType.Pet;
		}

		private static Character SavedAndLoaded(Character character)
		{
			string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".chum");
			try
			{
				return Fixtures.SaveAndLoad(character, path);
			}
			finally
			{
				File.Delete(path);
			}
		}
	}
}
