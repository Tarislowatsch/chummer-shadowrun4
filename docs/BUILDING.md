# Building Chummer

## Requirements

For Linux and macOS (Mono, experimental) see [`LINUX-MACOS.md`](LINUX-MACOS.md).

- Windows
- MSBuild, from either Visual Studio (any edition, 2019 or newer) or the
  standalone [Build Tools for Visual Studio][buildtools]
- The .NET Framework 4.8 targeting pack (the "Developer Pack"), which the
  Visual Studio installer offers under *.NET desktop development*

```
msbuild ChummerCS.sln -restore /p:Configuration=Debug /p:Platform=x86
```

`-restore` is required since P0-12 even though there is not a single NuGet
dependency: an SDK-style project fails with `NETSDK1004` until a restore pass
has written `obj/project.assets.json`. Every assembly reference is a .NET
Framework assembly from the targeting pack, so the restore has nothing to
download — it just has to have happened once.

### Building with a minimal Build Tools install

A plain "Build Tools for Visual Studio" install — just the *MSBuild tools*
workload plus the 4.8 targeting pack, no full Visual Studio and no *.NET
Desktop Build Tools*/*NetCoreBuildTools* workload — can build old-style
projects but cannot resolve `Microsoft.NET.Sdk` on its own: it has no
`Microsoft.DotNet.MSBuildSdkResolver` and no bundled `MSBuild\Sdks` folder.
Installing a standalone [.NET SDK](https://dotnet.microsoft.com/download) and
pointing at its `Sdks` folder gets past that:

```
$env:MSBuildSDKsPath = "C:\Program Files\dotnet\sdk\<version>\Sdks"
```

That is enough to resolve `Microsoft.NET.Sdk` itself, but not the nested
`Microsoft.NET.SDK.WorkloadAutoImportPropsLocator` SDK that
`Microsoft.NET.Sdk.ImportWorkloads.props` references — that one is resolved
through the full VS workload-resolver mechanism, not plain directory probing,
so it still fails with `MSB4236` even with `MSBuildSDKsPath` set. It exists to
auto-import build logic for SDK-installed workloads (MAUI, Android, …), which
this desktop WinForms project has none of, so it can simply be turned off:

```
/p:MSBuildEnableWorkloadResolver=false
```

Together:

```
$env:MSBuildSDKsPath = "C:\Program Files\dotnet\sdk\<version>\Sdks"
msbuild ChummerCS.sln -restore /p:Configuration=Debug /p:Platform=x86 /p:MSBuildEnableWorkloadResolver=false
```

None of this is needed with a full Visual Studio install or the *.NET Desktop
Build Tools* workload (both carry the SDK resolver already), and it is not
needed in CI: `windows-latest` ships a complete installation.

### Why `dotnet build` still does not work

P0-12 converted the project to SDK-style, and the backlog expected that to make
`dotnet build` available. It does not, and the reason is worth writing down so
nobody spends the afternoon on it a second time.

`dotnet build` runs MSBuild on .NET, where the `GenerateResource` task cannot
serialise non-string resources. Ten of the 78 `.resx` files contain some — the
menu icons in `frmMain`, the window icons of the two character forms and a few
dialogs, and the 56 famfamfam PNGs in `Properties\Resources.resx` — so the
build stops with one pair of errors per affected file:

```
error MSB3823: Non-string resources require the property
               GenerateResourceUsePreserializedResources to be set to true.
error MSB3822: Non-string resources require the System.Resources.Extensions
               assembly at runtime, but it was not found in this project's
               references.
```

The errors name their own fix, and taking it would be a bad trade: it means a
`PackageReference` to `System.Resources.Extensions` — the first NuGet dependency
this repository would ever have — and it changes the format of the compiled
resources inside the shipped executable, which then need that assembly deployed
beside them to be readable at run time. Phase 0 does not change what the build
produces, so the project keeps the format full MSBuild writes, and full MSBuild
stays the only supported driver.

This is specific to the combination of a .NET Framework target with MSBuild
running on .NET. It is *not* an argument that would carry over to a `net8.0`
port: there, `System.Resources.Extensions` is part of the shared framework and
the SDK enables the preserialized format by default. The port stays out of
scope for the reasons the backlog gives, but this is not one of them.

[buildtools]: https://visualstudio.microsoft.com/downloads/#build-tools-for-visual-studio-2022

## Target framework

The project targets **.NET Framework 4.8** (`net48`). It previously targeted
`v4.0` with `<TargetFrameworkProfile>Client</TargetFrameworkProfile>`.

### Why the Client Profile had to go

The .NET Framework Client Profile was a reduced installation footprint aimed at
machines that would never host server workloads. Microsoft **discontinued it
with .NET Framework 4.5**; from 4.5 onward there is only the full framework, and
no current toolchain ships reference assemblies for the 4.0 Client Profile.

This was not a cosmetic problem. Building the repository failed outright with
two `MSB3644` errors ("the reference assemblies for
.NETFramework,Version=v4.0,Profile=Client were not found"), so nobody could
build it without installing a decade-old targeting pack.

Independently of that, the profile was already the wrong choice for this
codebase: it omits `System.Web` and parts of WCF, while the project references
`System.ServiceModel` for the Omae service proxies. Those references only
resolved because the full framework was installed on the original developer's
machine.

### Which Windows versions this supports

.NET Framework 4.8 runs on:

| Windows | Status |
| --- | --- |
| Windows 11, Windows 10 (1903 and newer) | Preinstalled |
| Windows 10 1607 – 1809 | Supported, installable |
| Windows 8.1 | Supported, installable |
| Windows 7 SP1 | Installable, but Windows 7 itself is out of support |
| Windows Server 2012 R2 / 2016 / 2019 / 2022 and newer | Supported |

### What compatibility this costs

Retargeting from 4.0 to 4.8 drops support for **Windows XP and Windows Vista**,
which .NET Framework 4.0 still supported and 4.5+ never did. Both have been out
of support since 2014 and 2017 respectively.

For every Windows version that is itself still supported, the change costs
nothing and mostly *gains* compatibility: 4.8 is preinstalled on Windows 10 1903
and later and on Windows 11, so the retargeted application needs no framework
install at all on any current machine, whereas the 4.0 Client Profile has to be
fetched and installed by hand.

.NET Framework 4.x is binary-backward-compatible, so the existing code and the
`.chum` save format are unaffected. Note that a 4.8 build will not run on a
machine that only has 4.0 installed — `app.config` declares the requirement so
such a machine gets a clear message instead of a load failure.

### Why not .NET 8/9

Deliberately out of scope; see the closing section of the backlog. In short:
`System.Windows.Forms.DataVisualization` (used for the two charts in
`frmCareer.cs`) was never ported by Microsoft, `XsltSettings.EnableScript`
throws on modern .NET, and roughly 90 `.resx` files would have to be
regenerated. Chummer5a evaluated the same migration and stayed on net48.

## The project file

`Chummer/Chummer.csproj` is SDK-style since P0-12. It went from 1,053 lines to
about 110, most of which are comments: roughly 230 `<Compile>` entries, 90
`<EmbeddedResource>` entries, 56 single-item `<ItemGroup>` blocks each holding
one icon PNG, a ClickOnce bootstrapper block and nine of the twelve assembly
references are now supplied by globs or by the SDK itself.

Four deliberate decisions are worth knowing about, and each is commented in the
project file itself:

- **The output stays in `bin\Debug` and `bin\Release`.** The SDK default would
  be `bin\x86\Debug\net48`. With exactly one target framework and one platform
  those levels carry no information while breaking every existing path.
- **`Properties\AssemblyInfo.cs` is still hand-maintained**
  (`GenerateAssemblyInfo=false`), because it holds the version that `frmAbout`
  displays and that `Character.Save` writes into every `.chum` file. The
  generated `TargetFrameworkAttribute` is kept, since the .NET Framework reads
  it to decide between 4.8 behaviour and 4.0 quirks mode.
- **Debug information is now portable PDBs**, the SDK default, instead of
  `full` for Debug and `pdbonly` for Release. This affects the debugger and
  nothing the application does.
- **`InheritedListView.cs` is explicitly excluded from compilation.** The file
  contains `class MyListView`, a `ListView` that drops focus when scrolled. It
  has a single commit — the 2013 import — was never listed in the old project
  file and is referenced nowhere, so it has never been compiled. The SDK's
  `**/*.cs` glob would have quietly started compiling it. Phase 0 does not
  change what the build produces, so it is excluded rather than adopted or
  deleted; whether it goes belongs to Phase 3, where dead code is the subject.
  Anyone who removes the `<Compile Remove>` line is adding an unused type to
  the assembly, not fixing an oversight.

The roughly 90 `.resx` files need no per-file entries, but only because
`EmbeddedResourceUseDependentUponConvention` is switched on in the `.csproj`.
With it, `frmX.resx` is named after the class in the `frmX.cs` next to it,
`Chummer.frmX.resources`, which is what `ComponentResourceManager` looks for.
The SDK switches it on by itself for .NET Core 3 and later, not for `net48`:
without the line, a form in a subfolder such as `UI\Main` gets a name built
from its folder, `Chummer.UI.Main.frmX.resources`, and throws when it opens.
`FormResourcesTests` fails if that happens. The one `.resx` without a
same-named source file, `Properties\Resources.resx`, falls back to root
namespace plus path — `Chummer.Properties.Resources`, exactly what
`Resources.Designer.cs` asks for.

## Platform configuration

The solution offers only `x86`. It previously also listed `Any CPU` and
`Mixed Platforms`, which were aliases pointing at `x86` — and the `Any CPU`
entries had an `ActiveCfg` line but no `Build.0` line, so selecting the platform
Visual Studio offers by default marked the project as *not to be built*. The IDE
then reported success while producing nothing and launching the previous
executable. P0-11 removed them.

A genuine `AnyCPU` configuration is not offered because the application hosts
the Internet Explorer ActiveX `WebBrowser` control and is 32-bit in practice.
That belongs with P6-13.

## Running the tests

There are two test projects under `tests/`:

| Project | What it checks | Build with |
| --- | --- | --- |
| `Chummer.Tests` | the data files, as plain XML, without referencing the application | `dotnet test` on its own |
| `Chummer.GoldenMaster.Tests` | loads and prints every fixture character through `Chummer.exe` and compares the print with its baseline | MSBuild first |

The golden master project references `Chummer.csproj`, and `dotnet build`
cannot compile that (see above). So build the solution with MSBuild, then run
the tests without rebuilding:

```
msbuild ChummerCS.sln -restore /p:Configuration=Debug /p:Platform=x86
dotnet test tests/Chummer.GoldenMaster.Tests/Chummer.GoldenMaster.Tests.csproj --no-build
```

Build the solution, not the project on its own. With `/p:Platform=x86`, a
project-only build writes to `bin\x86\…`, and `--no-build` then silently runs
the previous output from `bin\Debug\net48`.

The test process gets a sandbox, set up in `AppHost.cs`:

- `Application.StartupPath` is redirected to the test output directory, which
  holds the application's `data`, `lang` and `settings`. Otherwise it points into
  the dotnet SDK, where the test host lives.
- `HKEY_CURRENT_USER` is mapped to an empty volatile key, so your own Chummer
  settings, such as the language, do not reach the test. Each test output
  folder has its own key, `Software\Chummer.GoldenMaster.Sandbox.<hash of the
  folder>`. It stays in your real registry until you log off, and the next run
  from that folder empties and reuses it.

xUnit builds the sandbox once, before the first test of the `AppHost`
collection runs. Every test class in the project must carry
`[Collection(AppHost.Collection)]`. `EveryTestClassJoinsTheAppHostCollection`
fails for any test class without that attribute. Being one collection also
means the classes do not run in parallel, which the process-wide state
requires.

The collection does not cover theory data. xUnit evaluates `MemberData` and
`ClassData` during discovery, before any fixture exists, so a data source must
not touch a Chummer type. It may list fixture files, but it must not load a
character. No test catches a data source that does.

### Baselines

Each print is compared with its baseline in `tests/fixtures/prints/`:
`en-US/` holds one file per fixture that prints, `de-DE/` the German subset
(`Fixtures.GermanSubset`). A baseline is the print re-indented with tabs and LF.
A CR in a text becomes `&#xD;`.

When a print changes on purpose, write the new baselines and review them with git:

```
$env:CHUMMER_ACCEPT_PRINTS = "1"
dotnet test tests/Chummer.GoldenMaster.Tests/Chummer.GoldenMaster.Tests.csproj --no-build
Remove-Item Env:CHUMMER_ACCEPT_PRINTS
git diff tests/fixtures/prints
```

With the variable set, every baseline test writes its file and still fails, so
an accepting run is never green. Run once more without the variable before
committing. A new fixture gets its baseline the same way. A baseline without a
printing fixture fails `BaselinesExistForExactlyThePrintingFixtures`.

`tests/fixtures/print-schema.xml` pins which fields every kind of element has,
together with the schema version. The accept variable writes it too. When a
field changes there, raise `CharacterPrint.SchemaVersion` and add a row to
[`EXPORT-FORMAT.md`](EXPORT-FORMAT.md).

`SaveRoundTripTests` saves each fixture, loads the saved file again and
compares its print with the same baseline. It never writes a baseline.

### Getter baselines

`GetterBaselineTests` writes a second baseline per fixture into
`tests/fixtures/getters/en-US/`. It holds the getters that the forms read but
no print shows, such as capacities, essence, armor encumbrance and initiative.

- The list of getters and its rules live in `GetterBaseline.cs`.
- The accept variable above writes these files too. Review them with
  `git diff tests/fixtures/getters`.
- `AnEncumbranceOptionChangesThePenalty` covers the armor encumbrance options.

### Create baselines

`CreateBaselineTests` builds every record of the item lists, the metatypes and
the critters through its real `Create()` and writes one file per list into
`tests/fixtures/create/`. It holds the getters, the improvements and, for
metatypes and critters, what the selection adds to the character.

- The lists and their getters live in `CreateBaseline.cs`.
- Each record gets the lowest rating its selection dialog offers.
- A dialog that `Create()` opens is closed unanswered, and its title is
  written into the record. The values are those after the cancelled dialog.
- The accept variable above writes these files too. Review them with
  `git diff tests/fixtures/create`.

### Form net

`FormPrintTests` opens each printing fixture in `frmCreate` or `frmCareer`, as
the main window does, and prints it again. The form's own load code changes
the character for some fixtures, and the plain load never runs that code.

- The form opens on its own STA thread without a visible window. Any other
  window that appears, such as a dialog, is recorded and closed unanswered.
- Most fixtures must print exactly their baseline in `tests/fixtures/prints/`.
  The fixtures in `KnownFormDifferences` have a second baseline in
  `tests/fixtures/form-prints/`. `KnownDialogs` and `KnownOpenFailures` list the
  expected dialogs and errors. Every list is exact.
- `FormSaveTests` also saves each opened fixture that has spirits. The saved
  spirit names must match the fixture's.
- `FormBuildPointTests` opens each fixture that opens in `frmCreate` again and
  reads the build point labels that `CalculateBP` fills. Its baselines are in
  `tests/fixtures/form-build-points/`, and the accept variable writes them too.
- The net takes about six minutes, so its tests carry the trait
  `Category=FormPrint`. To run everything else:

```
dotnet test tests/Chummer.GoldenMaster.Tests/Chummer.GoldenMaster.Tests.csproj --no-build --filter "Category!=FormPrint"
```

`CHUMMER_FORM_SHARD=index/count`, such as `0/3`, runs every third fixture.
CI uses it to split the net across parallel jobs.

### Golden master in parts

The tests of one collection run one after another, so
[`tools/ci/GoldenMaster.ps1`](../tools/ci/GoldenMaster.ps1) runs everything
outside the form net in eleven processes at once. CI spreads them over three jobs
per configuration:

```
.\tools\ci\GoldenMaster.ps1 -Configuration Debug
.\tools\ci\GoldenMaster.ps1 -Configuration Debug -Shard 0/3
```

- **Shards and parts.** The table in the script has one entry per shard, and
  in it one line per part with its test classes. Each part is one process.
  Without `-Shard` all parts run on one machine.
- **Shards help, more processes do not.** On 25.12.2026 six processes took
  837 s on a machine with 16 threads, and nine took 804 s. Most parts ran
  two to five times longer than before the split: they slow each other down.
- **Every test runs exactly once.** The part `rest` is defined as everything
  the others do not list, so a new test class lands there without a change to
  the script. A class listed twice stops the script.
- **The split follows measured time**, not the number of tests. On 25.12.2026
  the slowest classes, with six processes running, took `NuyenPurchaseTests`
  265 s, `CreateBaselineTests` 215 s, `KarmaRaiseTests` 177 s and
  `KarmaTooltipTests` 134 s. They open a form per case or, for
  `CreateBaselineTests`, per critter. A class is never divided, so the slowest
  one is the lower limit for the whole run.
- **Compare several CI runs before moving a part.** The runners differ in
  speed: in two runs on 25.12.2026 the Release part `print` took 75 s and
  115 s, and `limits` took 304 s and 240 s. `limits`, a part of four classes,
  was the slowest one in both Debug runs.
- **When a part grows well past the others,** move classes to another part.
  On 30.12.2026 `rest` took 20 minutes of the 25 a job has, so the additions
  of gear, weapons and vehicles became parts of their own.
  `'--logger', 'trx'` added to the script's arguments records the time of each
  test in `net48-<part>-results`.
- **To change the number of shards,** change the table and the matrix of the
  `golden-master` job together. The script fails if the two differ, because a
  shard no job runs would go unnoticed.
- **One output folder per part.** Some tests write `custom_*.xml` or
  `override_*.xml` into `data/` for a moment. `XmlManager.Load` merges both
  into its cache, so a shared folder would let another process pick them up.
  Each part therefore runs from its own copy,
  `bin/<Configuration>/net48-<part>`, which also gives it its own registry
  sandbox. The copies stay until the next run replaces them.
- **`--settings tests/.runsettings` is passed explicitly.** A run against the
  DLL skips `Directory.Build.props`, and without the settings a filter that
  matches nothing passes.
- **`--blame`** writes the test sequence to `net48-<part>-results`. A test
  that runs longer than 5 minutes is taken as hung: its host is killed, the
  test named, and a memory dump of about 200 MB written next to the sequence.
  If a host crashes or hangs, CI uploads those files as an artifact.
- **After the last test of a process**, every document `XmlManager.Load`
  cached is compared with a fresh build. Callers share the cached document,
  so a write to it would last for the rest of the session. A difference
  fails the process as `Test Collection Cleanup Failure (AppHost)` with a
  `SharedDataDocumentWrittenException`, although every test passed. The
  console names only the type: add `--logger "console;verbosity=detailed"`
  to see the files.

### Performance probe

`PerformanceProbe.Measure` times the app for the performance tickets. It runs
only when `CHUMMER_PROBE` names a report file, and never in CI, because CI
machines vary too much to compare a before with an after.

```
$env:CHUMMER_PROBE = "$env:TEMP\probe.md"
dotnet test tests/Chummer.GoldenMaster.Tests/Chummer.GoldenMaster.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~PerformanceProbe.Measure"
Remove-Item Env:CHUMMER_PROBE
```

- It runs in en-us and de, each in its own AppDomain, and takes about five
  minutes. Build the solution in the same configuration first.
- **Load and print:** every printing fixture, with total, mean and the
  slowest eight. The first fixture runs once more beforehand to fill the
  cache, and its time is listed separately.
- **Open the form:** the German print subset plus `Quicksilver` and `Abel`,
  through `FormHost`. The time runs from the end of `Character.Load` to the
  opened form. The thread culture is en-US in both languages.
- Each form opens three times, and the median counts: a single opening
  varied by up to 25 % between runs. Beforehand the first form of each kind
  opens once more, because it pays for the JIT and the form's data files.
  Its time is listed as the cold start.
- **Update the career form:** `UpdateCharacterInfo` of `Quicksilver` with 0 and
  500 Karma entries, the median of five. It runs with every change the user
  makes. The list of entries has its window, as after a look at its tab.
- A form that hangs for 60 seconds is reported in its row, and the forms after
  it are marked as not run. Each language writes its section as soon as it is
  done, so the report survives even if the hung domain cannot be unloaded.
- Between two runs in a row, the sums differed by 1 to 2 %, and the forms by up
  to 6 %. Across sessions the sums drifted by about 5 %. Compare a before and
  an after measured back to back on the same machine.
- `TheReportCoversEachPart` runs a small report in every test run, so the
  probe cannot break unnoticed.

## Continuous integration

[`.github/workflows/ci.yml`](../.github/workflows/ci.yml) builds on
`windows-latest` for every push and pull request.

- **Both `Debug` and `Release`** are built, as a matrix. Release is not merely a
  different output directory: it enables optimisation and changes `DebugType`,
  and a codebase with 715 empty `catch` blocks (P6-10) is exactly the kind that
  can behave differently under optimisation. Building only Debug would leave the
  configuration that ships unverified.
- **MSBuild, not `dotnet build`**, for the reason given above. A `dotnet build`
  job was added with P0-12 and removed again in the same pull request, once it
  turned out that the resources — not the project format — are what rules that
  driver out.
- **`Platform` is passed explicitly**, so the build does not depend on how a
  given MSBuild version resolves a default.
- **The golden master runs in its own jobs**, three shards for each
  configuration, see "Golden master in parts". Each job builds for itself: that
  takes about 40 seconds and saves handing the output from job to job.
- **The package does not wait for the golden master.** A release still does:
  `release.yml` takes the newest candidate run in which every job passed.
- **The form net runs in its own job**, `form net`, split into three shards that
  run in parallel. It builds Debug only: Release runs the same form code.
- **What crashed a test host** is reported in every job that runs
  tests, except the mutation tests. When such a job fails, CI
  runs [`tools/ci/TestHostCrashes.ps1`](../tools/ci/TestHostCrashes.ps1), which
  prints the event log entries about the test host: the faulting module and
  exception code of a native crash, or the stack of an unhandled managed
  exception. The blame sequence only names the test that was running.
- **The golden master logs unhandled exceptions with their stack.** `CrashLog`
  listens in the test host's default domain and appends to
  `unhandled-exceptions.log` in the output folder. `TestHostCrashes.ps1` prints
  every such log. Why the event log is not enough: `CrashLog.cs`.
- **Required checks are job names.** Branch protection on `main` requires
  `build (Debug)`, `build (Release)`, `golden master` and `form net (0)` to
  `form net (2)`. The job `golden master` only passes if all its shards did, so
  their number can change without touching branch protection. The form net has
  no such job: a change to its shard count must update branch protection in the
  same step. A new shard is not required on its own, and a removed one blocks
  every pull request.
- **Diff coverage and mutation tests are reported, not required.** See below.

### Diff coverage

Changed production code needs 95 % line and 80 % branch coverage. Only the
executable lines a pull request adds or modifies in `Chummer/*.cs` count.
For now the `diff coverage` job only reports: a miss is a warning, and the
job is not a required check.

- **Where the numbers come from.** In a pull request, the Debug shards of
  the golden master run `GoldenMaster.ps1 -Coverage`. Each `form net` shard adds
  `--collect "Code Coverage;Format=cobertura"`, using the built-in collector
  of `Microsoft.CodeCoverage`. Each run uploads its Cobertura report. Locally
  the collector costs no measurable time. Its cost in CI is still open.
- **How they are combined.**
  [`tools/ci/DiffCoverage.ps1`](../tools/ci/DiffCoverage.ps1) reads all
  reports and keeps, per method and line, the best one. Cobertura only counts
  a line's branches and does not say which ran, so two reports covering
  different halves of one line count as one half. Measured against a single
  run of all tests: same lines, 2 of 26,074 branches fewer.
  `dotnet-coverage merge` is no alternative: its `.coverage` format holds no
  branches, and merging Cobertura drops the branches of such a line entirely.
- **What a branch is.** The collector counts compiler branches: both outcomes
  of every operand of `&&` and `||`, entering a `foreach` or not, each `case`.
  `if (a && b)` has four.
- **What the job shows.** Per file the line and branch rate, the lines that
  never ran and the lines with a missed branch, in the run's summary.
- **Which files.** Every `.cs` file under `Chummer/`, subfolders included.
  The job runs on Linux, where `pwsh` expands a wildcard argument itself
  before a native command sees it. That is why the script hands git no
  pathspec and filters the file names itself.
  [`tools/ci/Test-ChangedLines.ps1`](../tools/ci/Test-ChangedLines.ps1)
  checks this on a scratch repository before every report.
- **Known limit: lambdas.** A lambda shares its line with the enclosing
  method. If the method ran but the lambda never did, the line still counts as
  run. For lines the result can therefore be too high. So far this occurs
  only in test code.

To measure locally, commit first: the script diffs `main` against `HEAD`,
while the tests run the working tree. Remove the old results, because each run
adds a new folder and a report from an older state with shifted line numbers
would count lines as run. Then run the affected tests with the collector:

```
Remove-Item coverage -Recurse -ErrorAction Ignore
dotnet test tests/Chummer.GoldenMaster.Tests/Chummer.GoldenMaster.Tests.csproj --no-build --filter <tests> --collect "Code Coverage;Format=cobertura" --results-directory coverage
.\tools\ci\DiffCoverage.ps1 -Report (Get-ChildItem coverage -Recurse -Filter *.cobertura.xml).FullName -Base main
```

### Mutation tests

Coverage says a changed line ran, not that a test checks what it does. The
`mutation tests` job asks the second question for every pull request with the
label `mutation-tests`: it changes the added or modified lines in
`Chummer/*.cs` one mutant at a time and runs the test classes the pull
request adds or changes in
`tests/Chummer.GoldenMaster.Tests`. A mutant that no test notices survives.
Like diff coverage, the job only reports: survivors are a warning, and the
job is not a required check.

- **When it runs.** Setting the label starts the run, next to the CI run, and
  every later push repeats it. The jobs are in
  [`mutation.yml`](../.github/workflows/mutation.yml), not in `ci.yml`: a label
  event there would restart the whole CI. Removing the label does not stop a
  running one.
- **Tool.** [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/)
  4.16, pinned in [`.config/dotnet-tools.json`](../.config/dotnet-tools.json).
  Version 5 does not run with the .NET 8 SDK.
- **Which lines.** [`tools/ci/Mutation.ps1`](../tools/ci/Mutation.ps1) turns
  the diff into Stryker `mutate` spans. Stryker counts character positions in
  the file without its BOM, not lines, so a span runs from the first character
  of a changed line to the line break of the last one. Stryker places a mutant
  only if it lies wholly inside a span: when only the body of an `if` changed,
  the `if` itself is not mutated.
- **Which tests.** Only the changed test classes, by file name. A nested
  test class (`Outer+Inner` in the test name) is not selected. Whoever
  changes a line pins it with a test of their own, so a survivor is not run
  against the full suite a second time. A change to `Chummer/*.cs` without a
  changed test class is reported as having no tests.
- **Parts.** Every mutant runs all the changed test classes, so a change next
  to a large class once outran the job's time limit. Eight `mutants` jobs
  share the changed lines, and `mutation tests` turns their reports into one
  summary. The matrix in `mutation.yml` is the only source of the count. A run
  of changed lines is cut only after the closing brace of a member: a mutant that
  crosses a span would be lost. The cut goes by indentation, so in
  `SplitButton.cs`, which has no namespace, it can fall inside a member. One
  long member stays in one part.
- **Time limit.** Each part may run for 85 minutes. A surviving mutant costs a
  full run of the changed test classes, so many tests and many survivors can
  exceed that. The part then fails, but keeps what it tested: with
  `-KeepPartial`, Stryker writes its HTML report, which holds every mutant with
  file and line, before the first test run, and the script logs each result in
  `tested.txt`. The summary joins the two, says how many mutants were reached,
  and counts the rest as other. Such a part cannot tell a timeout from a
  survivor. If a part ends before that HTML exists, the summary lists its lines
  as not tested. The switch uses Stryker's `--open-report`, which also opens a
  browser, so only CI sets it.
- **One mutant at a time.** Tests write `custom_*.xml` and `override_*.xml`
  into the output's `data` folder. Two test runs in parallel kill each other's
  mutants.
- **No coverage analysis.** Stryker's per-test coverage measures every test of
  the project first, about 19 minutes for the golden master, however few the
  mutants.
- **Worker domains.** Stryker switches the active mutant through a static
  field in the test's AppDomain. `LanguageWorker.Enter` copies it into the
  worker domains of `TranslatedLoad.InLanguage`, see `ActiveMutant.cs`.
  Without that, every mutant would be switched off in those tests.
- **Fixed cost.** Two to five minutes per part before the first mutant: Stryker
  builds the solution, runs the selected tests once and generates every mutant
  of `Chummer.exe`, then filters them. Methods whose mutants do not compile
  (`CS0165`) are taken out whole by Stryker's safe mode.
- **Progress.** Each part logs one line per tested mutant: the count, the
  minutes since the first mutant, an estimate of the minutes left, the mutant,
  and whether a test failed. A run that timed out reads "no test failed"; its
  status is in the report. The lines come from Stryker's debug log, filtered in
  [`StrykerProgress.psm1`](../tools/ci/StrykerProgress.psm1). GitHub shows
  them live on the page of the running job. If Stryker aborts, the last 50
  unfiltered lines follow. The summary lists how long each part took.
- **Reading survivors.** A survivor is not always a missing test: `break` in a
  search loop that finds at most one match changes nothing. Check each one by
  hand. The report lists them with line, mutator and replacement, and the
  run's `mutation-report-<part>-of-<total>` artifacts hold Stryker's HTML
  reports.
- **Lines without a mutant.** Stryker 4.16 does not mutate a plain assignment
  or a `return` of a value, so "all killed" says nothing about such a line.
  The report lists every changed line on which no killed, surviving or timed
  out mutant starts. A block mutant covers a whole body, so only its first
  line counts. Left out are lines with nothing to mutate: blank lines, lines
  starting a comment, preprocessor lines, lone attributes, lines of only
  braces and punctuation, and `else`, `try`, `catch`, `finally`, `do`. The
  filter reads one line at a time: method signatures, the inner lines of a
  `/* */` comment and of a verbatim string still show up. That noise is
  accepted, a hidden code line would not be. Check the listed lines by hand.
  Stryker leaves out generated files such as `*.Designer.cs`; read from
  `-FromReport`, such a file shows up as "not in the report".

To run it locally, commit first: the script diffs against the base, Stryker
builds the working tree. With a minimal Build Tools install, set
`MSBuildSDKsPath` and `MSBuildEnableWorkloadResolver=false` as environment
variables as in "Building with a minimal Build Tools install": Stryker starts
MSBuild itself.

```
.\tools\ci\Mutation.ps1 -Base main -MSBuildPath <path to MSBuild.exe>
```

To read a CI run's reports without running Stryker, download its artifacts and
use the same setup as the job: it runs on the pull request's merge commit
with `-Base HEAD^1`. A branch checkout with `-Base main` shifts the lines once
`main` has moved. The script stops if a file with mutants in
the report differs from its source there.

```
gh run download <run id> -p "mutation-report-*" -D <folder>
git fetch origin pull/<number>/merge
git checkout FETCH_HEAD
.\tools\ci\Mutation.ps1 -Base HEAD^1 -FromReport <folder>
```

After the merge the merge ref may no longer exist. The squash commit holds the
same lines: check it out and use `-Base HEAD^1` as well, as long as no
other change to those files came between.

### The runtime content check

The last step verifies that the build output actually contains the files the
application needs at startup — game data, bundled custom content, translations,
character sheets including the localised ones, export templates, the default
settings profile, `changelog.txt`, and `Chummer.exe.config` — without which the
runtime declaration from P0-10 never reaches the user and the application falls
back to 4.0 semantics with no build diagnostic anywhere.

Any missing entry **fails the build**. This is not redundant with the compiler:
every one of these is read from `Application.StartupPath` at run time, so a
build can succeed and still produce an application that dies on startup. That
was the state of this repository before P0-13 — the csproj declared no `Content`
items at all, and the game data only reached the output directory because it had
been committed there by hand.

The check warned instead of failing between P0-15 and P0-13, while there was
nothing yet to find; P0-13 turned it into a hard failure in the same commit that
added the `CopyToOutputDirectory` entries.

## Fresh-clone verification (P0-14)

CI proves clone, build, and output completeness on every push, but not the one
thing a contributor actually does with the result: start it, create a
character, save it, and print it. That walk-through was run by hand against a
clean clone of `main` (built with the minimal-Build-Tools workaround above) —
start, create a character, save to a `.chum` file, open the character sheet.
No crashes, no missing content.

This is a manual gate, not a repeatable one — driving the WinForms UI is out of
scope for CI. Repeat it by hand after any change that touches startup,
`Character.Save`, or `frmViewer`.
