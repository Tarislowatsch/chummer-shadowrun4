using System;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - the Force limit of bound spirits: creation MAG, career 2 × MAG
	// - a mystic adept counts the magician's share, the house rule the total MAG
	// - each spirit reads as "maximum/force"
	[Collection(AppHost.Collection)]
	public class SpiritForceLimitTests
	{
		private const string Creation = @"examples\Combat Mage.chum";
		private const string Career = @"Horizon Adventures\Fistful of Credsticks\Bandril.chum";
		private const int NoShare = -1;

		// - Combat Mage has MAG 5
		// - no fixture in creation has a spirit: the test adds and saves one
		[Theory]
		[InlineData(false, NoShare, 3, "5/3")]
		[InlineData(false, 2, 2, "2/2")]
		[InlineData(false, 0, 3, "1/1")]
		[InlineData(true, 2, 5, "5/5")]
		public void CreationLoadsASavedSpirit(bool totalMagic, int magicianShare, int force, string expected)
		{
			string[] spirits = Reopen(Creation, (form, character) =>
			{
				SpiritForms.Add(form);
				MysticAdept(character, magicianShare);
				character.Spirits.Last().Force = force;
			}, totalMagic);

			Assert.Equal(new[] { expected }, spirits);
		}

		[Fact]
		public void CreationLoadThrowsOnAForceAboveTheLimit()
		{
			Exception error = ReopenError(Creation, (form, character) =>
			{
				SpiritForms.Add(form);
				MysticAdept(character, 2);
				character.Spirits.Last().Force = 4;
			});

			Assert.IsType<ArgumentOutOfRangeException>(error);
		}

		// Bandril has MAG 6 and two spirits of Force 5.
		[Theory]
		[InlineData(NoShare, 5, "12/5")]
		[InlineData(2, 4, "4/4")]
		[InlineData(0, 1, "2/0")]
		public void CareerLoadsASavedSpirit(int magicianShare, int force, string expected)
		{
			string[] spirits = Reopen(Career, (form, character) =>
			{
				MysticAdept(character, magicianShare);
				foreach (Spirit spirit in character.Spirits)
					spirit.Force = force;
			});

			Assert.Equal(new[] { expected, expected }, spirits);
		}

		[Fact]
		public void CareerLoadThrowsOnAForceAboveTheLimit()
		{
			Exception error = ReopenError(Career, (form, character) => character.Spirits.First().Force = 13);

			Assert.IsType<ArgumentOutOfRangeException>(error);
		}

		[Theory]
		[InlineData(false, NoShare, "12/6")]
		[InlineData(false, 2, "4/2")]
		[InlineData(false, 0, "2/1")]
		[InlineData(true, 2, "12/6")]
		public void CareerAddsASpiritAtMagic(bool totalMagic, int magicianShare, string expected)
		{
			string added = null;
			Open(Career, (form, character) =>
			{
				character.Options.SpiritForceBasedOnTotalMAG = totalMagic;
				MysticAdept(character, magicianShare);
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
			Open(Career, (form, character) =>
			{
				character.Options.SpiritForceBasedOnTotalMAG = totalMagic;
				MysticAdept(character, magicianShare);
				((frmCareer)form).UpdateCharacterInfo();
				spirits = Describe(form);
			});

			Assert.Equal(new[] { expected, expected }, spirits);
		}

		// NoShare leaves the character as it is.
		private static void MysticAdept(Character character, int magicianShare)
		{
			if (magicianShare == NoShare)
				return;
			character.AdeptEnabled = true;
			character.MAGMagician = magicianShare;
		}

		// - change runs on the fixture, then the save opens in a new form
		// - totalMagic is set as the save's settings file would set it
		private static string[] Reopen(string fixture, Action<Form, Character> change, bool totalMagic = false)
		{
			string[] spirits = null;
			FormHost.Result result = Resaved(fixture, change, totalMagic, form => spirits = Describe(form));
			Rethrow(result);
			return spirits;
		}

		private static Exception ReopenError(string fixture, Action<Form, Character> change)
		{
			FormHost.Result result = Resaved(fixture, change, false, form => { });
			Assert.NotNull(result.Error);
			return result.Error;
		}

		private static FormHost.Result Resaved(string fixture, Action<Form, Character> change, bool totalMagic,
			Action<Form> whileOpen)
		{
			string name = "SpiritForceLimit." + Guid.NewGuid().ToString("N") + ".chum";
			string saved = Path.Combine(Path.GetTempPath(), name);
			try
			{
				Open(fixture, (form, character) =>
				{
					change(form, character);
					character.FileName = saved;
					character.Save();
				});
				return FormHost.Shared.Open(saved, (form, character) =>
				{
					whileOpen(form);
					return null;
				}, loaded: character => character.Options.SpiritForceBasedOnTotalMAG = totalMagic);
			}
			finally
			{
				File.Delete(saved);
			}
		}

		private static void Open(string fixture, Action<Form, Character> whileOpen)
		{
			Rethrow(FormHost.Shared.Open(fixture, (form, character) =>
			{
				whileOpen(form, character);
				return null;
			}));
		}

		// Any dialog fails the test: it would be dismissed unseen.
		private static void Rethrow(FormHost.Result result)
		{
			if (result.Error != null)
				ExceptionDispatchInfo.Capture(result.Error).Throw();
			Assert.Empty(result.DialogTexts);
		}

		private static string[] Describe(Form form)
		{
			return SpiritForms.Controls(form).Select(Describe).ToArray();
		}

		private static string Describe(SpiritControl control)
		{
			return control.ForceMaximum + "/" + control.Force;
		}
	}
}
