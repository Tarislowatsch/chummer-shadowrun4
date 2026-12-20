using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class NameRuleDetectionTests
	{
		[Theory]
		[InlineData("formfitting", "armor", "Form-Fitting Shirt", "<formfitting />", true)]
		[InlineData("formfitting", "armor", "Form-Fitting Shirt", "", false)]
		[InlineData("formfitting", "armor", "Vest", "", true)]
		[InlineData("formfitting", "armor", "Vest", "<formfitting />", false)]
		[InlineData("formfitting", "armor", "Form-Fitting Shirt", "<formfitting>no</formfitting>", false)]
		[InlineData("formfitting", "armor", "Form-Fitting Shirt", "<formfitting /><formfitting />", false)]
		[InlineData("formfitting", "mod", "Form-Fitting Lining", "", true)]
		[InlineData("formfitting", "mod", "Form-Fitting Lining", "<formfitting />", false)]
		public void AFieldMatchesOnlyWhatTheRuleSelects(string field, string tag, string name, string content, bool matches)
		{
			NameRules.Rule rule = NameRules.Rules.Single(candidate => candidate.Field == field);
			string entry = "<" + tag + "><name>" + name + "</name>" + content + "</" + tag + ">";

			Assert.Equal(matches ? 0 : 1,
				NameRules.MismatchesIn(rule, "test.xml", Xml.Parse("<chummer><items>" + entry + "</items></chummer>")).Count());
		}

		[Fact]
		public void AChangedOrAddedRuleLineMovesItsSite()
		{
			const string Line = "if (armor.Name.StartsWith(\"Form-Fitting\"))";

			string before = SitesOf(Line)["formfitting | Person.Rating"];

			Assert.StartsWith("1 ", before);
			Assert.NotEqual(before, SitesOf(Line.Replace("))", ") && armor.Equipped)"))["formfitting | Person.Rating"]);
			Assert.StartsWith("2 ", SitesOf(Line, Line)["formfitting | Person.Rating"]);
			Assert.Empty(SitesOf("// " + Line));
		}

		private static IReadOnlyDictionary<string, string> SitesOf(params string[] lines)
		{
			string[] source = new[] { "public class Person", "{", "public int Rating", "{" }.Concat(lines).Concat(new[] { "}", "}" }).ToArray();
			return NameRules.CodeSites(NameRules.Rules, new[] { SourceLines.Of(source) });
		}
	}
}
