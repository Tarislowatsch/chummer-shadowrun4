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
		[InlineData(DeleteButtonTests.MagicianInCreation, 0)]
		[InlineData(DeleteButtonTests.MagicianInCreation, 1)]
		[InlineData(DeleteButtonTests.TechnomancerInCreation, 0)]
		[InlineData(DeleteButtonTests.TechnomancerInCreation, 1)]
		public void ALoweredGradeTakesBackWhatTheRaiseGranted(string fixture, int grade)
		{
			Metamagic follower = null;
			FormHost.Shared.OpenChecked(fixture, (form, character) =>
			{
				string[] before = KarmaUndoTests.Improvements(character);
				int maximum = KarmaUndoTests.Maximum(character);
				Assert.Equal(grade == 0 ? 0 : 1, character.Improvements.Count(KarmaUndoTests.IsGradeBonus));

				FormHost.Click(form, "cmdImproveInitiation_Click");

				Assert.Equal(grade + 1, KarmaUndoTests.Grade(character));
				Assert.Equal(maximum + 1, KarmaUndoTests.Maximum(character));
				Assert.Equal((grade + 1).ToString(), FormHost.ControlField<Label>(form, "lblInitiateGrade").Text);
				Improvement[] granted = character.Improvements
					.Where(entry => entry.SourceName == follower.InternalId).ToArray();
				Assert.NotEmpty(granted);
				Assert.All(granted, entry => Assert.Equal(follower.SourceType, entry.ImproveSource));
				Assert.NotEqual(before, KarmaUndoTests.Improvements(character));

				FormHost.Click(form, "cmdReduceInitiation_Click");

				Assert.Equal(grade, KarmaUndoTests.Grade(character));
				Assert.Equal(before, KarmaUndoTests.Improvements(character));
			}, loaded: character =>
			{
				bool magic = character.MAGEnabled;
				character.InitiationEnabled = true;
				character.InitiationGrades.Clear();
				character.Improvements.RemoveAll(entry => KarmaUndoTests.IsGradeBonus(entry));
				character.InitiateGrade = magic ? grade : 0;
				character.SubmersionGrade = magic ? 0 : grade;
				ImprovementManager manager = new ImprovementManager(character);
				manager.SetGradeBonus(magic, grade);

				follower = new Metamagic(character);
				follower.Create(KarmaUndoTests.Data("echoes.xml", "/chummer/echoes/echo", "Biowire"), character,
					new TreeNode(), magic ? Improvement.ImprovementSource.Metamagic : Improvement.ImprovementSource.Echo);
				character.Metamagics.Clear();
				character.Metamagics.Add(follower);
				KarmaUndoTests.Follow(character, follower);
			});
		}
	}
}
