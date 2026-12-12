using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the Force limit of bound spirits: creation MAG, career 2 × MAG
	// - a mystic adept counts the magician's share, the house rule the total MAG
	// - sprites keep a rating in the same field: creation RES, career 2 × RES
	[Collection(AppHost.Collection)]
	public class SpiritForceLimitTests
	{
		private const string Creation = @"examples\Combat Mage.chum";
		private const string Career = @"Horizon Adventures\Fistful of Credsticks\Bandril.chum";
		private const string SpriteCreation = @"examples\Technomancer.chum";
		private const string SpriteCareer = @"Horizon Adventures\Columbian Subterfuge\Nahimana Three-Fires.chum";
		private const int NoShare = SpiritForms.NoShare;

		private readonly string scratchDirectory = Scratch.Fresh("SpiritForceLimit");

		// - Combat Mage has MAG 5
		// - no fixture in creation has a spirit: the test adds and saves one
		[Theory]
		[InlineData(false, NoShare, 3, "5/3", false)]
		[InlineData(false, NoShare, 5, "5/5", false)]
		[InlineData(false, 2, 2, "2/2", false)]
		[InlineData(false, 0, 3, "1/1", true)]
		[InlineData(true, 2, 5, "5/5", false)]
		[InlineData(false, 2, 4, "2/2", true)]
		[InlineData(false, NoShare, 0, "5/1", false)]
		public void CreationLoadsASavedSpirit(bool totalMagic, int magicianShare, int force,
			string expected, bool lowered)
		{
			Reloaded reloaded = Reopen(Creation, (form, character) =>
			{
				SpiritForms.Add(form);
				SpiritForms.MysticAdept(character, magicianShare);
				character.Spirits.Last().Force = force;
			}, totalMagic);

			Assert.Equal(new[] { expected }, reloaded.Spirits);
			AssertLowered(reloaded, lowered, expected);
		}

		// Bandril has MAG 6 and two spirits of Force 5.
		[Theory]
		[InlineData(NoShare, 5, "12/5", false)]
		[InlineData(NoShare, 12, "12/12", false)]
		[InlineData(NoShare, 13, "12/12", true)]
		[InlineData(2, 4, "4/4", false)]
		[InlineData(2, 6, "4/4", true)]
		[InlineData(0, 1, "2/1", false)]
		[InlineData(0, 0, "2/1", false)]
		[InlineData(NoShare, 0, "12/1", false)]
		public void CareerLoadsASavedSpirit(int magicianShare, int force, string expected, bool lowered)
		{
			Reloaded reloaded = Reopen(Career, (form, character) =>
			{
				SpiritForms.MysticAdept(character, magicianShare);
				foreach (Spirit spirit in character.Spirits)
					spirit.Force = force;
			});

			Assert.Equal(new[] { expected, expected }, reloaded.Spirits);
			AssertLowered(reloaded, lowered, expected);
		}

		[Theory]
		[InlineData(false, NoShare, "12/6")]
		[InlineData(false, 2, "4/2")]
		[InlineData(false, 0, "2/1")]
		[InlineData(true, 2, "12/6")]
		public void CareerAddsASpiritAtMagic(bool totalMagic, int magicianShare, string expected)
		{
			string added = null;
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				character.Options.SpiritForceBasedOnTotalMAG = totalMagic;
				SpiritForms.MysticAdept(character, magicianShare);
				added = Describe(SpiritForms.Add(form));
			});

			Assert.Equal(expected, added);
		}

		// A Force above the new limit is capped.
		[Theory]
		[InlineData(false, 2, "4/4")]
		[InlineData(false, 0, "2/2")]
		[InlineData(true, 2, "12/5")]
		public void CareerUpdatesTheLimit(bool totalMagic, int magicianShare, string expected)
		{
			string[] spirits = null;
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				character.Options.SpiritForceBasedOnTotalMAG = totalMagic;
				SpiritForms.MysticAdept(character, magicianShare);
				((frmCareer)form).UpdateCharacterInfo();
				spirits = Describe(form);
			});

			Assert.Equal(new[] { expected, expected }, spirits);
		}

		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public void MagicOfZeroGivesALimitOfOne(bool totalMagic)
		{
			Character character = new Character();
			character.Options.SpiritForceBasedOnTotalMAG = totalMagic;
			character.MAG.MetatypeMaximum = 0;

			Assert.Equal(0, character.MAG.TotalValue);
			Assert.Equal(1, character.SpiritForceMAG);
		}

		// - Technomancer has RES 5 and no sprite: the test adds one
		// - creation sets every sprite's rating to RES
		[Theory]
		[InlineData(3, "5/5", false)]
		[InlineData(5, "5/5", false)]
		[InlineData(6, "5/5", true)]
		[InlineData(0, "5/5", false)]
		public void CreationLoadsASavedSprite(int rating, string expected, bool lowered)
		{
			Reloaded reloaded = Reopen(SpriteCreation, (form, character) =>
			{
				SpiritForms.AddSprite(form);
				character.Spirits.Last().Force = rating;
			});

			Assert.Equal(new[] { expected }, reloaded.Sprites);
			AssertLowered(reloaded, lowered, expected, SpiritType.Sprite);
		}

		// Nahimana Three-Fires has RES 8 and four sprites.
		[Theory]
		[InlineData(3, "16/3", false)]
		[InlineData(16, "16/16", false)]
		[InlineData(17, "16/16", true)]
		[InlineData(0, "16/1", false)]
		public void CareerLoadsASavedSprite(int rating, string expected, bool lowered)
		{
			Reloaded reloaded = Reopen(SpriteCareer, (form, character) => SetSprites(character, rating));

			Assert.Equal(Enumerable.Repeat(expected, 4), reloaded.Sprites);
			AssertLowered(reloaded, lowered, expected, SpiritType.Sprite);
		}

		private static void SetSprites(Character character, int rating)
		{
			foreach (Spirit sprite in character.Spirits.Where(s => s.EntityType == SpiritType.Sprite))
				sprite.Force = rating;
		}

		// A RES bonus of 1 raises Technomancer's RES to 6.
		[Theory]
		[InlineData(0, "5/5")]
		[InlineData(1, "6/6")]
		public void CreationAddsASpriteAtResonance(int bonus, string expected)
		{
			string added = null;
			FormHost.Shared.OpenChecked(SpriteCreation, (form, character) =>
			{
				if (bonus != 0)
					new ImprovementManager(character).CreateImprovement("RES", Improvement.ImprovementSource.Custom,
						"probe", Improvement.ImprovementType.Attribute, "", 0, 1, 0, 0, bonus, bonus);
				((frmCreate)form).UpdateCharacterInfo();
				added = Describe(SpiritForms.AddSprite(form));
			});

			Assert.Equal(expected, added);
		}

		// An Essence loss of 5 lowers Nahimana's RES from 8 to 3.
		[Fact]
		public void CareerAddsASpriteAtResonance()
		{
			string added = null;
			FormHost.Shared.OpenChecked(SpriteCareer, (form, character) => added = Describe(SpiritForms.AddSprite(form)));

			Assert.Equal("16/8", added);
		}

		[Fact]
		public void CareerAddThrowsAfterAnEssenceLoss()
		{
			Exception error = Assert.Throws<TargetInvocationException>(() =>
				FormHost.Shared.OpenChecked(SpriteCareer, (form, character) =>
				{
					EssencePenaltyTests.ChangeEssence(character, -5);
					((frmCareer)form).UpdateCharacterInfo();
					SpiritForms.AddSprite(form);
				}));

			Assert.IsType<ArgumentOutOfRangeException>(error.InnerException);
		}

		[Theory]
		[InlineData(0, "16/4", "16/5")]
		[InlineData(-5, "6/4", "6/5")]
		public void CareerUpdatesTheSpriteLimit(int essence, string first, string others)
		{
			string[] sprites = null;
			FormHost.Shared.OpenChecked(SpriteCareer, (form, character) =>
			{
				if (essence != 0)
					EssencePenaltyTests.ChangeEssence(character, essence);
				((frmCareer)form).UpdateCharacterInfo();
				sprites = SpiritForms.Sprites(form).Select(Describe).ToArray();
			});

			Assert.Equal(new[] { first, others, others, others }, sprites);
		}

		// - Bandril as a mystic adept: an Essence loss of 2 lowers MAG 6 to 4
		// - the adept's side loses first: a share of 3 keeps its value
		[Theory]
		[InlineData(6, 4, "8/5")]
		[InlineData(3, 3, "6/5")]
		public void CareerEssenceLossLowersTheShareAboveMagic(int before, int after, string expected)
		{
			int share = 0;
			string[] spirits = null;
			FormHost.Shared.OpenChecked(Career, (form, character) =>
			{
				SetShare(form, character, before);
				EssencePenaltyTests.ChangeEssence(character, -2);
				((frmCareer)form).UpdateCharacterInfo();
				share = character.MAGMagician;
				spirits = Describe(form);
			});

			Assert.Equal(after, share);
			Assert.Equal(new[] { expected, expected }, spirits);
		}

		// - updated: a save from before the fix, MAG 4 and share 6, which threw on load
		// - not updated: the loss applies only on load, after the field is set
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void CareerLoadsAShareAboveMagicAtMagic(bool update)
		{
			Reloaded reloaded = Reopen(Career, (form, character) =>
			{
				SetShare(form, character, 6);
				EssencePenaltyTests.ChangeEssence(character, -2);
				if (update)
				{
					((frmCareer)form).UpdateCharacterInfo();
					character.MAGMagician = 6;
				}
			});

			Assert.Equal(4, reloaded.Share);
			Assert.Equal(new[] { "8/5", "8/5" }, reloaded.Spirits);
			Assert.Empty(reloaded.Notices);
			Assert.True(reloaded.Dirty);
		}

		// Set through the field, as a player would: its handler updates the character.
		private static void SetShare(Form form, Character character, int share)
		{
			SpiritForms.MysticAdept(character, share);
			NumericUpDown field = FormHost.ControlField<NumericUpDown>(form, "nudMysticAdeptMAGMagician");
			field.Maximum = character.MAG.TotalValue;
			field.Value = share;
		}

		// - one notice for the whole load, naming the limit and the file
		// - a lowered Force leaves the character unsaved: only a save keeps it
		private static void AssertLowered(Reloaded reloaded, bool lowered, string expected,
			SpiritType type = SpiritType.Spirit)
		{
			bool sprite = type == SpiritType.Sprite;
			string limit = expected.Substring(expected.IndexOf('/') + 1);
			string text = (sprite ? "One or more sprites had a rating" : "One or more spirits had a Force")
				+ " above the limit of " + limit + ":";
			string heading = (sprite ? "Sprite Rating" : "Spirit Force") + " - " + reloaded.FileName;
			Assert.Equal(lowered ? 1 : 0, reloaded.Notices.Length);
			Assert.All(reloaded.Notices, notice => Assert.Contains(text, notice));
			Assert.All(reloaded.Titles, title => Assert.Equal(heading, title));
			Assert.Equal(lowered, reloaded.Dirty);
		}

		private class Reloaded
		{
			public string[] Spirits;
			public string[] Sprites;
			public int Share;
			public string[] Notices;
			public string[] Titles;
			public bool Dirty;
			public string FileName;
		}

		// - change runs on the fixture, then the save opens in a new form
		// - totalMagic is set as the save's settings file would set it
		// - notices are the dialogs of the reopened form: the hook dismisses each with OK
		private Reloaded Reopen(string fixture, Action<Form, Character> change, bool totalMagic = false)
		{
			string saved = Path.Combine(scratchDirectory, Guid.NewGuid().ToString("N") + ".chum");
			try
			{
				FormHost.Shared.OpenChecked(fixture, (form, character) =>
				{
					change(form, character);
					character.FileName = saved;
					character.Save();
				});
				Reloaded reloaded = new Reloaded { FileName = Path.GetFileName(saved) };
				FormHost.Result reopened = FormHost.Shared.OpenChecked(saved, (form, character) =>
				{
					reloaded.Spirits = Describe(form);
					reloaded.Sprites = SpiritForms.Sprites(form).Select(Describe).ToArray();
					reloaded.Share = character.MAGMagician;
					reloaded.Dirty = FormHost.IsDirty(form);
				}, answer: dialog => false,
					loaded: character => character.Options.SpiritForceBasedOnTotalMAG = totalMagic);
				reloaded.Notices = reopened.DialogTexts;
				reloaded.Titles = reopened.DialogTitles;
				return reloaded;
			}
			finally
			{
				File.Delete(saved);
			}
		}

		private static string[] Describe(Form form)
		{
			return SpiritForms.Controls(form).Select(Describe).ToArray();
		}

		// Reads as "maximum/force", for spirits and sprites alike.
		private static string Describe(SpiritControl control)
		{
			return control.ForceMaximum + "/" + control.Force;
		}
	}
}
