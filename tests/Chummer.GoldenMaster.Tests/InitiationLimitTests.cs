using Xunit;

// probe
namespace Chummer.GoldenMaster.Tests
{
	// A character has at most MAG or RES + grade metamagics or echoes, in creation and in its career.
	[Collection(AppHost.Collection)]
	public class InitiationLimitTests
	{
		// - only a metamagic bought in creation is marked as paid
		// - grade 2 and an attribute of 2: the fifth is one too many
		[Theory]
		[InlineData(KarmaRaiseTests.Magician, 1, 0, "Select a Metamagic")]
		[InlineData(KarmaRaiseTests.Magician, 1, 2, "Select a Metamagic")]
		[InlineData(KarmaRaiseTests.Magician, 2, 1, "Add Metamagic, Select a Metamagic")]
		[InlineData(KarmaRaiseTests.Magician, 3, 0, "Add Metamagic, Select a Metamagic")]
		[InlineData(KarmaRaiseTests.Magician, 4, 0, "Add Metamagic")]
		[InlineData(KarmaRaiseTests.Magician, 2, 2, "Add Metamagic")]
		[InlineData(KarmaRaiseTests.Technomancer, 1, 0, "Select an Echo")]
		[InlineData(KarmaRaiseTests.Technomancer, 2, 1, "Add Echo, Select an Echo")]
		[InlineData(KarmaRaiseTests.Technomancer, 4, 0, "Cannot Select Echo")]
		[InlineData(KarmaRaiseTests.Technomancer, 2, 2, "Cannot Select Echo")]
		public void AddingAMetamagicInTheCareer(string fixture, int unmarked, int paid, string dialogs)
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(fixture,
				(form, character) => FormHost.Click(form, "cmdAddMetamagic_Click"), dialog => false, character =>
				{
					bool magic = character.MAGEnabled;
					character.Improvements.Clear();
					Attribute attribute = character.GetAttribute(magic ? "MAG" : "RES");
					attribute.MetatypeMinimum = 1;
					attribute.MetatypeMaximum = 6;
					attribute.Value = 2;
					character.InitiationEnabled = true;
					character.InitiateGrade = magic ? 2 : 0;
					character.SubmersionGrade = magic ? 0 : 2;
					character.Karma = 100;
					// Their force depends on RES, which would be reported on opening.
					character.Spirits.Clear();
					character.Metamagics.Clear();
					for (int i = 0; i < unmarked + paid; i++)
						character.Metamagics.Add(new Metamagic(character) { PaidWithKarma = i >= unmarked });
				}, new[] { FormHost.IDYES, FormHost.IDCANCEL, FormHost.IDOK });

			Assert.Equal(dialogs, string.Join(", ", result.DialogTitles));
		}
	}
}
