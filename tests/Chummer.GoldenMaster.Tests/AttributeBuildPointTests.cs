using System;
using System.Collections.Generic;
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

		private static readonly string[] Primary = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL" };

		public static IEnumerable<object[]> PrimaryCases()
		{
			foreach (string attribute in Primary)
			{
				yield return new object[] { attribute, 380, 1, "" };
				yield return new object[] { attribute, 370, 0, "Attribute Rule" };
			}
		}

		// Each attribute stands below its maximum: one more point costs 10 BP, 190 fit into half of 380, not of 370.
		[Theory]
		[MemberData(nameof(PrimaryCases))]
		public void PrimaryAttributesTakeAtMostHalfTheBuildPoints(string attribute, int buildPoints, int raised, string dialog)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				int before = character.GetAttribute(attribute).Value;
				NumericUpDown control = FormHost.ControlField<NumericUpDown>(form, "nud" + attribute);
				control.Value = before + 1;

				Assert.Equal(before + raised, character.GetAttribute(attribute).Value);
				Assert.Equal(before + raised, control.Value);
			}, answer: shown => false, loaded: character => character.BuildPoints = buildPoints);

			Assert.Equal(dialog, string.Join(" | ", result.DialogTitles));
		}

		// - the Karma limit is half the Karma plus twice the metatype BP
		// - MAG and EDG count towards it unless SpecialAttributeKarmaLimit leaves them out
		[Theory]
		[InlineData("MAG", false, 0, "Attribute Rule")]
		[InlineData("MAG", true, 1, "")]
		[InlineData("EDG", false, 0, "Attribute Rule")]
		[InlineData("EDG", true, 1, "")]
		public void InKarmaSpecialAttributesCountTowardsTheLimit(string attribute, bool specialLimit, int raised, string dialog)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				int spent = Points(form, "lblAttributesBP") + Points(form, "lblSpecialAttributesBP");
				character.BuildKarma = 2 * (spent - character.MetatypeBP * 2);

				int before = character.GetAttribute(attribute).Value;
				FormHost.ControlField<NumericUpDown>(form, "nud" + attribute).Value = before + 1;

				Assert.Equal(before + raised, character.GetAttribute(attribute).Value);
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
		[MemberData(nameof(MaximumCases))]
		[InlineData("INT", "BOD", "Technocritters", "")]
		public void OnlyOneAttributeStandsAtItsMaximum(string raised, string atMaximum, string category, string dialog)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				NumericUpDown control = FormHost.ControlField<NumericUpDown>(form, "nud" + raised);
				int maximum = (int)control.Maximum;
				control.Value = maximum;

				Assert.Equal(dialog == "" ? maximum : maximum - 1, character.GetAttribute(raised).Value);
				Assert.Equal(category == "", FormHost.ControlField<NumericUpDown>(form, "nudBOD").Enabled);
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

		public static IEnumerable<object[]> MaximumCases()
		{
			foreach (string attribute in Primary)
			{
				yield return new object[] { attribute, attribute == "LOG" ? "BOD" : "LOG", "", "Attribute Rule" };
				yield return new object[] { attribute, "EDG", "", "" };
			}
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

		// - the controls follow the lock after a metatype change, not only at load
		// - a Sprite turned Human must get its attributes back: the rule counts them again
		[Fact]
		public void AMetatypeChangeUpdatesTheLockedControls()
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Mundane, (form, character) =>
			{
				Assert.Equal("BOD,AGI,REA,STR,WIL", Disabled(form));

				((frmCreate)form).ChangeMetatype();

				Assert.Equal("Human", character.Metatype);
				Assert.Equal("", Disabled(form));
			}, answer: dialog => FormHost.Confirm<frmMetatype>(dialog, () =>
			{
				FormHost.ControlField<ComboBox>(dialog, "cboCategory").SelectedValue = "Metahuman";
				FormHost.ControlField<ListBox>(dialog, "lstMetatypes").SelectedValue = "Human";
				FormHost.ControlField<ComboBox>(dialog, "cboMetavariant").SelectedValue = "None";
			}), loaded: character =>
			{
				// As saved by a Sprite: no physical attributes.
				character.Metatype = "Data Sprite";
				character.MetatypeCategory = "Sprites";
				foreach (string physical in new[] { "BOD", "AGI", "REA", "STR" })
				{
					character.GetAttribute(physical).MetatypeMinimum = 0;
					character.GetAttribute(physical).MetatypeMaximum = 0;
				}
			});

			Assert.Equal("Select a Metatype", string.Join(" | ", result.DialogTitles));
		}

		// - a free spirit's MAG is the maximum of every other attribute
		// - an elf keeps its own maxima, all above the lowered MAG
		[Theory]
		[InlineData(true)]
		[InlineData(false)]
		public void AFreeSpiritsMaximaFollowItsMag(bool freeSpirit)
		{
			string[] others = { "BOD", "AGI", "REA", "STR", "CHA", "INT", "LOG", "WIL", "EDG", "ESS" };
			FormHost.Shared.OpenChecked(Fixture, (form, character) =>
			{
				int[] before = Array.ConvertAll(others, name => character.GetAttribute(name).MetatypeMaximum);
				int magic = character.MAG.Value - 1;
				FormHost.ControlField<NumericUpDown>(form, "nudMAG").Value = magic;

				Assert.Equal(magic, character.MAG.Value);
				Assert.Equal(freeSpirit ? Array.ConvertAll(others, name => magic) : before,
					Array.ConvertAll(others, name => character.GetAttribute(name).MetatypeMaximum));
			}, loaded: character =>
			{
				if (freeSpirit)
					character.Metatype = "Free Spirit";
			});
		}

		private static string Disabled(Form form)
		{
			return string.Join(",", Array.FindAll(Primary, attribute => !FormHost.ControlField<NumericUpDown>(form, "nud" + attribute).Enabled));
		}

		private static int Points(Form form, string label)
		{
			return int.Parse(FormHost.ControlField<Label>(form, label).Text.Split(' ')[0]);
		}
	}
}
