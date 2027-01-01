using System.Collections.Generic;
using System.Linq;
using System.Xml;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Consumption.Fields
{
	public class NameRuleDetectionTests
	{
		private const string Ammunition = "<category>Ammunition</category>";

		private const string MissileLaunchers = "<ammofor><category>Missile Launchers</category></ammofor>";

		[Theory]
		[InlineData("formfitting", "armor", "Form-Fitting Shirt", "<formfitting />", true)]
		[InlineData("formfitting", "armor", "Form-Fitting Shirt", "", false)]
		[InlineData("formfitting", "armor", "Vest", "", true)]
		[InlineData("formfitting", "armor", "Vest", "<formfitting />", false)]
		[InlineData("formfitting", "armor", "Form-Fitting Shirt", "<formfitting>no</formfitting>", false)]
		[InlineData("formfitting", "armor", "Form-Fitting Shirt", "<formfitting /><formfitting />", false)]
		[InlineData("formfitting", "mod", "Form-Fitting Lining", "", true)]
		[InlineData("formfitting", "mod", "Form-Fitting Lining", "<formfitting />", false)]
		[InlineData("ammofor", "gear", "Ammo: Ball", Ammunition + "<ammofor select=\"weaponcategory\" />", true)]
		[InlineData("ammofor", "gear", "Ammo: Ball", Ammunition + "<ammofor />", false)]
		[InlineData("ammofor", "gear", "Ammo: Ball", "<category>Arrowheads</category>", true)]
		[InlineData("ammofor", "gear", "Minigrenade: Gas", Ammunition, false)]
		[InlineData("ammofor", "gear", "Missile: SAM", Ammunition, false)]
		[InlineData("ammofor", "gear", "Mortar Round: Gas", Ammunition, false)]
		[InlineData("ammofor", "gear", "Rocket: Zuni", Ammunition + MissileLaunchers, true)]
		[InlineData("ammofor", "gear", "Mortar Round: Gas", Ammunition + MissileLaunchers, false)]
		[InlineData("ammofor", "gear", "Gyrojet Rocket: Dart", Ammunition, false)]
		[InlineData("ammofor", "gear", "Cruise Missile: Dart", Ammunition, true)]
		[InlineData("ammocontainer", "gear", "Spare Clip (Uzi)", Ammunition + "<ammocontainer />", true)]
		[InlineData("ammocontainer", "gear", "Spare Clip (Uzi)", Ammunition, false)]
		[InlineData("ammocontainer", "gear", "Ammo Drum/Box", Ammunition, false)]
		[InlineData("ammocontainer", "gear", "Ammo Drum/Box", Ammunition + "<ammocontainer />", false)]
		[InlineData("ammocontainer", "gear", "Ammo Belt", Ammunition, true)]
		[InlineData("ammocontainer", "mod", "Spare Clip (Uzi)", "", true)]
		[InlineData("smartlink", "accessory", "Smartgun System, Internal", "<smartlink />", true)]
		[InlineData("smartlink", "accessory", "Smartgun System, Internal", "", false)]
		[InlineData("smartlink", "mod", "Smartgun System", "", false)]
		[InlineData("smartlink", "weapon", "Smartgun System Pistol", "", true)]
		public void AFieldMatchesOnlyWhatTheRuleSelects(string field, string tag, string name, string content, bool matches)
		{
			NameRules.Rule rule = NameRules.Rules.Single(candidate => candidate.Field == field);
			XmlDocument document = Xml.Parse("<chummer><items><" + tag + "><name>" + name + "</name>"
				+ content + "</" + tag + "></items></chummer>");

			Assert.Equal(matches ? 0 : 1, NameRules.MismatchesIn(rule, "test.xml", document).Count());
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
			string[] source = new[] { "public class Person", "{", "public int Rating", "{" }
				.Concat(lines).Concat(new[] { "}", "}" }).ToArray();
			return NameRules.CodeSites(NameRules.Rules, new[] { SourceLines.Of(source) });
		}
	}
}
