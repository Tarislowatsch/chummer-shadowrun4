using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Presentation
{
	public class UiCouplingTests
	{
		[Fact]
		public void DomainNamesOnlyTheKnownUiTypes()
		{
			PinReport.AssertEqual("UI types named in Domain", UiCoupling.KnownInDomain, UiCoupling.CountsIn("Domain"));
		}

		[Fact]
		public void InfrastructureNamesOnlyTheKnownUiTypes()
		{
			PinReport.AssertEqual("UI types named in Infrastructure",
				UiCoupling.KnownInInfrastructure, UiCoupling.CountsIn("Infrastructure"));
		}

		// Without it every bonus that asks for a selection throws, and no test runs Main.
		[Fact]
		public void TheAppAnswersPromptsWithItsForms()
		{
			Assert.Contains("ImprovementManager.DefaultPrompt = new FormSelectionPrompt();",
				SourceCorpus.Declaring("Program").Source.JoinedCode);
		}

		[Theory]
		[InlineData("Domain")]
		[InlineData("Infrastructure")]
		public void NoFileKeepsAnIdleFormsUsing(string folder)
		{
			FailureReport.AssertNoneInFull("Files with a WinForms using and no WinForms type",
				UiCoupling.FilesIn(folder)
					.Where(file => UiCoupling.HasIdleUsing(file.Source))
					.Select(file => file.Name)
					.ToArray());
		}
	}
}
