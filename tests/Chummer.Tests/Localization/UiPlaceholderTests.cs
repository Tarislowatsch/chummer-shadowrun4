using System;
using System.Collections.Generic;
using System.Linq;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Localization
{
	public class UiPlaceholderTests
	{
		// - frmCreate shows all of these unfilled too, frmCareer Tip_CommonContacts: {0} would appear
		// - they keep the default price as fixed text until every caller fills it
		private static readonly IReadOnlyDictionary<string, string> TipsWithAFixedPrice =
			new Dictionary<string, string>(StringComparer.Ordinal)
			{
				{ "Tip_CommonContacts", "{0} / " },
				{ "Tip_CommonNuyen", "{0} / " },
				{ "Tip_SkillsActiveSkills", "{0} {1} / " },
				{ "Tip_SkillsKnowledgeSkills", "{0} / " },
				{ "Tip_SkillsSkillGroups", "{0} / " },
				{ "Tip_SpellsSelectedSpells", "{0} / " },
				{ "Tip_SpellsSpirits", "{0} / " },
				{ "Tip_TechnomancerComplexForms", "{0} / " },
				{ "Tip_TechnomancerSprites", "{0} / " },
			};

		private static readonly IReadOnlyDictionary<string, string> None = new Dictionary<string, string>();

		public static TheoryData<string> Languages()
		{
			return new TheoryData<string>(UiStringKeys.TranslationLanguages);
		}

		[Theory]
		[MemberData(nameof(Languages))]
		public void TranslationsCarryTheEnglishPlaceholders(string language)
		{
			PinReport.AssertEqual("Placeholders in " + language + ".xml (English / translated)",
				language == "jp" ? None : TipsWithAFixedPrice,
				UiPlaceholders.Differences(EnglishStrings.TextByKey, UiStringKeys.TranslationEntries(language)));
		}

		// - a pattern that finds nothing would leave the comparison green
		// - bumping the number is only correct for a deliberate change to en-us.xml
		[Fact]
		public void EnglishTextsWithPlaceholdersAreFound()
		{
			Assert.Equal(80, EnglishStrings.TextByKey.Values.Count(text => UiPlaceholders.In(text).Length > 0));
		}
	}
}
