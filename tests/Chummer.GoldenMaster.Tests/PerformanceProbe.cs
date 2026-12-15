using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Chummer.GoldenMaster.Tests
{
	// - times load, print and opening the form, per language: docs/BUILDING.md, "Performance probe"
	// - local only, never in CI
	[Collection(AppHost.Collection)]
	public class PerformanceProbe
	{
		// The report goes to this file, Markdown.
		public const string ReportVariable = "CHUMMER_PROBE";

		private static readonly string[] Languages = { "en-us", "de" };

		// The German print subset, plus two careers.
		internal static readonly string[] FormFixtures = Fixtures.GermanSubset.Concat(new[]
		{
			@"10 Mercs\New Assets\Quicksilver.chum",
			@"Horizon Adventures\Fistful of Credsticks\Abel.chum",
		}).ToArray();

		public sealed class ProbeFactAttribute : FactAttribute
		{
			public ProbeFactAttribute()
			{
				if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(ReportVariable)))
					Skip = ReportVariable + " is not set.";
			}
		}

		[ProbeFact]
		public void Measure()
		{
			string[] fixtures = PrintableFixtures().ToArray();
			List<string> report = new List<string> { "# Performance probe", "" };
			foreach (string language in Languages)
				report.AddRange(TranslatedLoad.InLanguage<Worker>(language,
					worker => worker.Report(language, fixtures, FormFixtures)));

			string path = Path.GetFullPath(Environment.GetEnvironmentVariable(ReportVariable));
			File.WriteAllLines(path, report, new UTF8Encoding(false));
		}

		// A small report in the test domain: the probe must not rot unseen.
		[Fact]
		public void TheReportCoversEachPart()
		{
			string[] fixtures = { @"examples\Street Samurai.chum", @"examples\Combat Mage.chum" };
			string[] forms = { FormFixtures.Last() };

			string[] report = new Worker().Report("en-us", fixtures, forms);

			string[] headings =
				{ "## en-us", "### Load and print", "### Slowest eight", "### Open the form" };
			Assert.Equal(headings,
				report.Where(line => line.StartsWith("#", StringComparison.Ordinal)));
			Assert.All(fixtures, path => Assert.Single(report, line => IsRowOf(line, path)));
			Assert.Single(report, line => IsRowOf(line, forms[0]));
			Assert.Contains(report, line =>
				line.EndsWith("Measured: 2 of 2.", StringComparison.Ordinal));
			Assert.DoesNotContain(report, line => line.Contains("failed"));
		}

		private static bool IsRowOf(string line, string path)
		{
			return line.StartsWith("| " + path + " | ", StringComparison.Ordinal);
		}

		internal static IEnumerable<string> PrintableFixtures()
		{
			return Fixtures.RelativePaths()
				.Where(path => !PrintTests.KnownPrintFailures.ContainsKey(path));
		}

		// Report returns plain strings: they cross the domain boundary by value.
		public sealed class Worker : LanguageWorker
		{
			private sealed class Timing
			{
				public string Path;
				public double Load;
				public double Print;
				public string Error;
			}

			public string[] Report(string language, string[] fixtures, string[] forms)
			{
				CultureInfo culture = language == "de" ? Fixtures.German : Fixtures.Baseline;

				// The first fixture fills XmlManager's cache: it would skew every mean.
				Timing first = Time(fixtures[0], culture);
				Timing[] timings = fixtures.Select(path => Time(path, culture)).ToArray();
				Timing[] measured = timings.Where(timing => timing.Error == null).ToArray();

				List<string> lines = new List<string> { "## " + language, "", "### Load and print", "" };
				lines.Add("| | Total | Mean per character |");
				lines.Add("|---|---|---|");
				lines.Add(Row("Load", measured.Sum(timing => timing.Load), measured.Length));
				lines.Add(Row("Print", measured.Sum(timing => timing.Print), measured.Length));
				lines.Add("");
				lines.Add("First pass, cache cold: load " + Ms(first.Load) + ", print " + Ms(first.Print)
					+ " (" + first.Path + ")."
					+ " Measured: " + measured.Length + " of " + fixtures.Length + ".");
				lines.AddRange(timings.Where(timing => timing.Error != null)
					.Select(timing => "- " + timing.Path + " failed: " + timing.Error));

				lines.AddRange(new[] { "", "### Slowest eight", "" });
				lines.AddRange(new[] { "| Fixture | Load | Print |", "|---|---|---|" });
				lines.AddRange(measured.OrderByDescending(timing => timing.Load + timing.Print).Take(8)
					.Select(timing => "| " + timing.Path + " | " + Ms(timing.Load)
						+ " | " + Ms(timing.Print) + " |"));

				lines.AddRange(new[] { "", "### Open the form", "" });
				lines.AddRange(new[] { "| Fixture | Open | Dialogs |", "|---|---|---|" });
				lines.AddRange(forms.Select(OpenRow));
				lines.Add("");
				return lines.ToArray();
			}

			private static Timing Time(string path, CultureInfo culture)
			{
				Timing timing = new Timing { Path = path };
				try
				{
					Fixtures.InCulture(culture, () =>
					{
						Stopwatch watch = Stopwatch.StartNew();
						Character character = Fixtures.Load(path, new RecordingMugshotStore());
						timing.Load = watch.Elapsed.TotalMilliseconds;
						watch.Restart();
						Fixtures.PrintLoaded(character);
						timing.Print = watch.Elapsed.TotalMilliseconds;
						return 0;
					});
				}
				catch (Exception e)
				{
					timing.Error = e.GetType().Name + ": " + e.Message;
				}
				return timing;
			}

			// - from the end of Character.Load to the opened form, Show and the form's Load included
			// - a dialog during Load counts: FormHost dismisses it at once
			// - culture en-US in every language: FormHost sets it on its thread
			private static string OpenRow(string path)
			{
				Stopwatch watch = new Stopwatch();
				double opened = 0;
				FormHost.Result result = FormHost.Shared.Open(path,
					(form, character) =>
					{
						opened = watch.Elapsed.TotalMilliseconds;
						return null;
					},
					loaded: character => watch.Start());

				string time = result.Error != null
					? "failed: " + result.Error.GetType().Name
					: Ms(opened);
				return "| " + path + " | " + time + " | " + result.DialogTitles.Length + " |";
			}

			private static string Row(string label, double total, int count)
			{
				double mean = count == 0 ? 0 : total / count;
				return "| " + label + " | " + Ms(total) + " | " + Ms(mean, "0.0") + " |";
			}

			private static string Ms(double milliseconds, string format = "0")
			{
				return milliseconds.ToString(format, CultureInfo.InvariantCulture) + " ms";
			}
		}
	}
}
