using System.Linq;
using System.Windows.Forms;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// Raising the initiation or submersion grade in the creation form, then lowering it again.
	[Collection(AppHost.Collection)]
	public class CreationGradeTests
	{
		// - Biowire is the only entry in the data that grants its rating
		// - from grade 0: the way back must leave no grade bonus at all
		[Theory]
		[InlineData(Fixtures.MagicianInCreation, 0)]
		[InlineData(Fixtures.MagicianInCreation, 1)]
		[InlineData(Fixtures.TechnomancerInCreation, 0)]
		[InlineData(Fixtures.TechnomancerInCreation, 1)]
		public void ALoweredGradeTakesBackWhatTheRaiseGranted(string fixture, int grade)
		{
			Metamagic follower = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string[] before = ProbeObjects.ImprovementLines(character);
				int maximum = GradeBonuses.Maximum(character);
				Assert.Equal(grade == 0 ? 0 : 1, character.Improvements.Count(GradeBonuses.IsGradeBonus));

				FormHost.Click(form, "cmdImproveInitiation_Click");

				Assert.Equal(grade + 1, GradeBonuses.Grade(character));
				Assert.Equal(maximum + 1, GradeBonuses.Maximum(character));
				Assert.Equal((grade + 1).ToString(), FormHost.ControlField<Label>(form, "lblInitiateGrade").Text);
				GradeBonuses.AssertFollows(character, follower);

				FormHost.Click(form, "cmdReduceInitiation_Click");

				Assert.Equal(grade, GradeBonuses.Grade(character));
				Assert.Equal(before, ProbeObjects.ImprovementLines(character));
			}, loaded: character =>
			{
				bool magic = character.MAGEnabled;
				character.InitiationEnabled = true;
				character.InitiationGrades.Clear();
				character.Improvements.RemoveAll(entry => GradeBonuses.IsGradeBonus(entry));
				character.InitiateGrade = magic ? grade : 0;
				character.SubmersionGrade = magic ? 0 : grade;
				ImprovementManager manager = new ImprovementManager(character);
				manager.SetGradeBonus(magic, grade);

				follower = new Metamagic(character);
				follower.Create(ProbeObjects.Data("echoes.xml", "/chummer/echoes/echo", "Biowire"), character,
					magic ? Improvement.ImprovementSource.Metamagic : Improvement.ImprovementSource.Echo);
				character.Metamagics.Clear();
				character.Metamagics.Add(follower);
				character.Metamagics.Add(LearnedItems.WithoutBonus(character));
				GradeBonuses.Follow(character, follower);
			});
		}

		// Attunement asks for a text: only a bonus that follows the grade may be granted anew.
		[Fact]
		public void AChosenBonusIsNotAskedForAgain()
		{
			FormHost.Result result = FormHost.Shared.OpenChecked(Fixtures.MagicianInCreation, (form, character) =>
			{
				FormHost.Click(form, "cmdImproveInitiation_Click");
				Assert.Contains(character.Improvements, entry => entry.ImprovedName == "Wolf");
			}, loaded: character =>
			{
				character.InitiationEnabled = true;
				Metamagic attunement = new Metamagic(character)
				{
					Bonus = ProbeObjects.Data("metamagic.xml", "/chummer/metamagics/metamagic", "Attunement (Animal)")["bonus"],
				};
				character.Metamagics.Add(attunement);
				character.Improvements.Add(new Improvement
				{
					ImproveSource = Improvement.ImprovementSource.Metamagic, SourceName = attunement.InternalId,
					ImproveType = Improvement.ImprovementType.Text, ImprovedName = "Wolf",
				});
			});
			Assert.Empty(result.DialogTitles);
		}
	}
}
