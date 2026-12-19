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
			string path = Path.GetFullPath(Environment.GetEnvironmentVariable(ReportVariable));
			Write(path, FormPrintTests.OpenableFixtures().ToArray(), FormFixtures);
		}

		// - each worker appends its own section: an unload failure discards its return value
		// - a form hung in native code keeps its domain from unloading
		internal static void Write(string path, string[] fixtures, string[] forms)
		{
			File.WriteAllLines(path, new[] { "# Performance probe", "" }, Utf8);
			foreach (string language in Languages)
			{
				try
				{
					TranslatedLoad.InLanguage<Worker>(language,
						worker => worker.Append(path, language, fixtures, forms));
				}
				catch (CannotUnloadAppDomainException)
				{
					string[] note = { "The " + language + " domain did not unload.", "" };
					File.AppendAllLines(path, note, Utf8);
				}
			}
		}

		private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

		// A small report in the test domain: the probe must not rot unseen.
		[Fact]
		public void TheReportCoversEachPart()
		{
			string[] fixtures = { @"examples\Street Samurai.chum", @"examples\Combat Mage.chum" };
			string[] forms = { FormFixtures.Last() };

			string[] report = new Worker().Report("en-us", fixtures, forms);

			string[] headings =
				{ "## en-us", "### Load and print", "### Slowest eight", "### Open the form", "### Update the career form" };
			Assert.Equal(headings,
				report.Where(line => line.StartsWith("#", StringComparison.Ordinal)));
			Assert.All(fixtures, path => Assert.Single(report, line => IsRowOf(line, path)));
			Assert.Single(report, line => IsRowOf(line, forms[0]));
			Assert.Single(report, line => line.StartsWith("Cold start, not counted: " + forms[0] + " ",
				StringComparison.Ordinal));
			Assert.Contains(report, line =>
				line.EndsWith("Measured: 2 of 2.", StringComparison.Ordinal));
			Assert.Single(report, line => IsRowOf(line, "0"));
			Assert.Single(report, line => IsRowOf(line, "500"));
			Assert.DoesNotContain(report, line => line.Contains("failed"));
		}

		private static bool IsRowOf(string line, string path)
		{
			return line.StartsWith("| " + path + " | ", StringComparison.Ordinal);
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

			public string[] Append(string path, string language, string[] fixtures, string[] forms)
			{
				File.AppendAllLines(path, Report(language, fixtures, forms), Utf8);
				return new string[0];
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
				string firstPass = first.Error != null ? "failed: " + first.Error
					: "load " + Ms(first.Load) + ", print " + Ms(first.Print);
				lines.Add("First pass, cache cold: " + firstPass + " (" + first.Path + ")."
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

				// The first form of each kind opens once untimed: the cold start.
				string[] cold = forms.GroupBy(Fixtures.IsCreated)
					.Select(group => group.First()).ToArray();
				string coldTimes = string.Join(", ",
					cold.Select(path => path + " " + (Open(path, out double time, out _) ?? Ms(time))));
				lines.AddRange(forms.Select(OpenRow));
				lines.Add("");
				lines.Add("Cold start, not counted: " + coldTimes + ".");

				lines.AddRange(new[] { "", "### Update the career form", "" });
				lines.AddRange(new[] { "| Karma entries | UpdateCharacterInfo |", "|---|---|" });
				lines.AddRange(new[] { 0, 500 }.Select(UpdateRow));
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

			// The median of three.
			private string OpenRow(string path)
			{
				double[] times = new double[3];
				int dialogs = 0;
				for (int i = 0; i < times.Length; i++)
				{
					string failure = Open(path, out times[i], out dialogs);
					if (failure != null)
						return "| " + path + " | " + failure + " | " + dialogs + " |";
				}

				Array.Sort(times);
				return "| " + path + " | " + Ms(times[1]) + " | " + dialogs + " |";
			}

			// The median of five, with the window of the Karma list created as after a look at its tab.
			private string UpdateRow(int entries)
			{
				if (hung)
					return "| " + entries + " | not run: an earlier form hung |";

				double[] times = new double[5];
				FormHost.Result result = FormHost.Shared.Open(ExpenseListTests.Career, (form, character) =>
				{
					ExpenseListTests.VisibleList(form, "lstKarma");
					for (int i = 0; i < times.Length; i++)
					{
						Stopwatch watch = Stopwatch.StartNew();
						((frmCareer)form).UpdateCharacterInfo();
						times[i] = watch.Elapsed.TotalMilliseconds;
					}
					return null;
				}, loaded: character => ExpenseListTests.AddExpenses(character, entries));

				Array.Sort(times);
				return "| " + entries + " | " + (result.Error != null ? "failed: " + result.Error.GetType().Name : Ms(times[2])) + " |";
			}

			// - from the end of Character.Load to the opened form, Show and the form's Load included
			// - a dialog during Load counts: FormHost dismisses it at once
			// - null when the form opened, else why not
			private string Open(string path, out double opened, out int dialogs)
			{
				opened = 0;
				dialogs = 0;
				if (hung)
					return "not run: an earlier form hung";

				Stopwatch watch = new Stopwatch();
				double elapsed = 0;
				FormHost.Result result;
				try
				{
					result = FormHost.Shared.Open(path,
						(form, character) =>
						{
							elapsed = watch.Elapsed.TotalMilliseconds;
							return null;
						},
						loaded: character => watch.Start());
				}
				catch (TimeoutException)
				{
					// A hung form ends FormHost for this domain: the rest is reported, not thrown.
					hung = true;
					return "failed: hung";
				}

				opened = elapsed;
				dialogs = result.DialogTitles.Length;
				return result.Error != null ? "failed: " + result.Error.GetType().Name : null;
			}

			private bool hung;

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
