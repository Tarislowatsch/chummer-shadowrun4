using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Expressions
{
	// - deliberately no allowlist: every ess value parses today
	public class EssExpressionTests
	{
		[Theory]
		[MemberData(nameof(ExpressionChecks.RuleIds), "ess", MemberType = typeof(ExpressionChecks))]
		public void EveryEssParsesInItsCalculator(string id)
		{
			ExpressionChecks.AssertNoFailures(ExpressionChecks.CheckFor(id), "CalculatedESS throws on");
		}

		[Theory]
		[MemberData(nameof(ExpressionChecks.PackRuleIds), "ess", MemberType = typeof(ExpressionChecks))]
		public void EveryPackEssParsesInItsCalculator(RepoFile packFile, string id)
		{
			ExpressionChecks.AssertNoFailures(ExpressionChecks.PackCheckFor(packFile.FullPath, id),
				"CalculatedESS throws on");
		}
	}
}
