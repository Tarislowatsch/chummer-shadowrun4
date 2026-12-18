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
		private static readonly Regex GuidField =
			new Regex(@"^\s*(?:(?:private|protected|public|internal|readonly)\s+)*Guid\s+_guiID\b",
				RegexOptions.Compiled);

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

		[Fact]
		public void OnlyThePinnedTypesDeclareTheirOwnGuid()
		{
			PinReport.AssertEqual(
				"Types declaring Guid _guiID", PinnedGuidOwners, GuidOwners(SourceCorpus.Files));
		}

		// - public so the detection tests can drive it with hand-built files
		public static IReadOnlyDictionary<string, int> GuidOwners(
			IEnumerable<SourceCorpus.SourceFile> files)
		{
			return files
				.SelectMany(file =>
				{
					string[] types = SourceMembers.OutermostTypes(file.Source);
					return file.Source.Code.Select((line, i) => GuidField.IsMatch(line) ? types[i] : null);
				})
				.Where(type => type != null)
				.GroupBy(type => type, StringComparer.Ordinal)
				.ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
		}
	}
}
