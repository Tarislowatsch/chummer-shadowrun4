using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Chummer.Tests.Kernel;
using Xunit;

namespace Chummer.Tests.Domain
{
	public class CatalogEntityTests
	{
		public static readonly Regex GuidField = Field("Guid", "_guiID");
		public static readonly Regex PageField = Field("string", "_strPage");
		private static readonly Regex DiscountField = Field("bool", "_blnDiscountCost");

		// - exact: a type with source and page is a catalog entity, or here on purpose
		// - MartialArt and Skill have no guid: their key stays the English name
		private static readonly IReadOnlyDictionary<string, int> PinnedPageOwners =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "CatalogEntity", 1 },
				{ "MartialArt", 1 },
				{ "Skill", 1 },
			};

		// - exact: a new entity with its own guid belongs on CatalogEntity, or here on purpose
		// - the others have no source and page: no catalog entities
		private static readonly IReadOnlyDictionary<string, int> PinnedGuidOwners =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "CatalogEntity", 1 },
				{ "CalendarWeek", 1 },
				{ "ExpenseLogEntry", 1 },
				{ "Focus", 1 },
				{ "InitiationGrade", 1 },
				{ "MartialArtAdvantage", 1 },
				{ "StackedFocus", 1 },
			};

		// - exact: equipment with a discount derives from this class
		private static readonly IReadOnlyDictionary<string, int> PinnedDiscountOwners =
			new Dictionary<string, int>(StringComparer.Ordinal)
			{
				{ "DiscountableEntity", 1 },
			};

		[Fact]
		public void OnlyThePinnedTypesDeclareTheirOwnDiscount()
		{
			PinReport.AssertEqual("Types declaring bool _blnDiscountCost",
				PinnedDiscountOwners, FieldOwners(DiscountField, SourceCorpus.Files));
		}

		[Fact]
		public void OnlyThePinnedTypesDeclareTheirOwnPage()
		{
			PinReport.AssertEqual("Types declaring string _strPage",
				PinnedPageOwners, FieldOwners(PageField, SourceCorpus.Files));
		}

		[Fact]
		public void OnlyThePinnedTypesDeclareTheirOwnGuid()
		{
			PinReport.AssertEqual(
				"Types declaring Guid _guiID", PinnedGuidOwners, FieldOwners(GuidField, SourceCorpus.Files));
		}

		private static Regex Field(string type, string name)
		{
			return new Regex(@"^\s*(?:(?:private|protected|public|internal|readonly)\s+)*"
				+ type + @"\s+" + name + @"\b", RegexOptions.Compiled);
		}

		// public so the detection tests can drive it with hand-built files
		public static IReadOnlyDictionary<string, int> FieldOwners(
			Regex field, IEnumerable<SourceCorpus.SourceFile> files)
		{
			return files
				.SelectMany(file =>
				{
					string[] types = SourceMembers.OutermostTypes(file.Source);
					return file.Source.Code.Select((line, i) => field.IsMatch(line) ? types[i] : null);
				})
				.Where(type => type != null)
				.GroupBy(type => type, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
		}
	}
}
