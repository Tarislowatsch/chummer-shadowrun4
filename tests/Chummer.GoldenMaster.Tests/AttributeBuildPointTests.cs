using System;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Attribute rules of the creation form that no fixture reaches: every fixture opens within them.
	[Collection(AppHost.Collection)]
	public class AttributeBuildPointTests
	{
		// Elf, 180 BP in primary attributes, MAG 5 enabled, RES disabled.
		private const string Fixture = @"examples\Combat Mage.chum";

		// Mundane with an essence penalty of 3.
		private const string Mundane = @"Contacts and Adventures\Bodyguard (Human).chum";

		// - one line per attribute, a disabled one leaves its line empty
		// - essence loss of a disabled MAG or RES costs nothing
		[Theory]
		[InlineData(Fixture, "BOD\t20\nAGI\t20\nREA\t30\nSTR\t20\nCHA\t10\nINT\t20\nLOG\t30\nWIL\t30", "EDG\t10\nMAG\t40\n")]
		[InlineData(Mundane, "BOD\t30\nAGI\t20\nREA\t20\nSTR\t20\nCHA\t10\nINT\t20\nLOG\t10\nWIL\t30", "EDG\t10\n\n")]
		public void TheTooltipsListTheCostOfEachAttribute(string fixture, string primary, string special)
		{
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				ToolTip tooltip = FormHost.ControlField<ToolTip>(form, "tipTooltip");
				Assert.Equal(primary, tooltip.GetToolTip(FormHost.ControlField<Label>(form, "lblAttributesBP")));
				Assert.Equal(special, tooltip.GetToolTip(FormHost.ControlField<Label>(form, "lblSpecialAttributesBP")));
			});
		}

		// BOD 3 → 4 costs 10 BP: 190 BP fit into half of 380, not of 370.
		[Theory]
		[InlineData(380, 4, "")]
		[InlineData(370, 3, "Attribute Rule")]
		public void PrimaryAttributesTakeAtMostHalfTheBuildPoints(int buildPoints, int body, string dialog)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				FormHost.ControlField<NumericUpDown>(form, "nudBOD").Value = 4;

				Assert.Equal(body, character.BOD.Value);
				Assert.Equal(body, FormHost.ControlField<NumericUpDown>(form, "nudBOD").Value);
			}, answer: shown => false, loaded: character => character.BuildPoints = buildPoints);

			Assert.Equal(dialog, string.Join(" | ", result.DialogTitles));
		}

		// - the Karma limit is half the Karma plus twice the metatype BP
		// - MAG counts towards it unless SpecialAttributeKarmaLimit leaves special attributes out
		[Theory]
		[InlineData(false, 5, "Attribute Rule")]
		[InlineData(true, 6, "")]
		public void InKarmaSpecialAttributesCountTowardsTheLimit(bool specialLimit, int magic, string dialog)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				int spent = Points(form, "lblAttributesBP") + Points(form, "lblSpecialAttributesBP");
				character.BuildKarma = 2 * (spent - character.MetatypeBP * 2);

				FormHost.ControlField<NumericUpDown>(form, "nudMAG").Value = 6;

				Assert.Equal(magic, character.MAG.Value);
			}, answer: shown => false, loaded: character =>
			{
				character.BuildMethod = CharacterBuildMethod.Karma;
				character.BuildKarma = 1000;
				character.Options.SpecialAttributeKarmaLimit = specialLimit;
			});

			Assert.Equal(dialog, string.Join(" | ", result.DialogTitles));
		}

		// - only one primary attribute may stand at its maximum
		// - a disabled attribute does not count: Technocritters have no physical attributes to buy
		[Theory]
		[InlineData("LOG", "", 5, "Attribute Rule")]
		[InlineData("BOD", "", 5, "Attribute Rule")]
		[InlineData("BOD", "Technocritters", 6, "")]
		[InlineData("EDG", "", 6, "")]
		public void OnlyOneAttributeStandsAtItsMaximum(string atMaximum, string category, int intuition, string dialog)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				FormHost.ControlField<NumericUpDown>(form, "nudINT").Value = 6;

				Assert.Equal(intuition, character.INT.Value);
			}, answer: shown => false, loaded: character =>
			{
				character.Options.AllowExceedAttributeBP = true;
				if (category != "")
					character.MetatypeCategory = category;
				Attribute attribute = character.GetAttribute(atMaximum);
				attribute.Value = attribute.MetatypeMaximum;
			});

			Assert.Equal(dialog, string.Join(" | ", result.DialogTitles));
		}

		[Theory]
		[InlineData("Data Sprite", "Sprites", "BOD,AGI,REA,STR,WIL")]
		[InlineData("Metasapient A.I.", "A.I.s", "BOD,AGI,REA,STR")]
		[InlineData("Flipper", "Technocritters", "BOD,AGI,REA,STR")]
		[InlineData("Daemon", "Protosapients", "BOD,AGI,REA,STR")]
		[InlineData("Elf", "Metahuman", "")]
		public void SpritesAndAIsBuyNoPhysicalAttributes(string metatype, string category, string locked)
		{
			Character character = new Character { Metatype = metatype, MetatypeCategory = category };
			string[] all = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL", "EDG", "MAG", "RES" };

			Assert.Equal(locked, string.Join(",", Array.FindAll(all, character.IsAttributeLocked)));
		}

		private static int Points(Form form, string label)
		{
			return int.Parse(FormHost.ControlField<Label>(form, label).Text.Split(' ')[0]);
		}
	}
}
