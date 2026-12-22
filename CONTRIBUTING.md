# Contributing to SwiftCollections

Bug fixes, tests, documentation, and focused proposals are welcome. Check the
[issue tracker](docs/feature-work/issue-tracker.md) and
[GitHub issues](https://github.com/mrdav30/SwiftCollections/issues) first.
Include the package version and profile, expected and actual behavior, and a
minimal reproduction. Discuss substantial API, serialization, or performance
changes before implementation. Follow the [Code of Conduct](CODE_OF_CONDUCT.md),
use [Support](.github/SUPPORT.md) for usage questions, and see
[Security](SECURITY.md) for private vulnerability reports.

## Set up, build, and test

Use the .NET SDK selected by [global.json](global.json). Run these commands from
the repository root. The default dependency mode restores published
dependencies.

```bash
dotnet build SwiftCollections.slnx -c Release
dotnet test SwiftCollections.slnx -c Release --no-build
dotnet build SwiftCollections.slnx -c ReleaseLean
dotnet test SwiftCollections.slnx -c ReleaseLean --no-build
```

<a id="coordinated-source-development"></a>

When working on coordinated changes, place Chronicler and FixedMathSharp
checkouts beside SwiftCollections and set `UseLocalLsfStack=true` in the
environment. Pass `-p:DisableTransitiveProjectReferences=true` to restore,
build, and test, and use `-m:1` for builds. Restore again after switching modes.
See [Releasing](docs/releasing.md#branch-specific-ci-dependencies) for the
pinned source and published-package checks.

Add a regression test for each bug and relevant edge cases for new behavior.
Follow [AGENTS.md](AGENTS.md) for source layout and ownership. Use the
[benchmark backlog](docs/feature-work/benchmark-signal-hardening-backlog.md) for
performance investigations and the
[feature work overview](docs/feature-work/feature-work-overview.md) for
multi-stage plans.

<a id="local-validation"></a>

## Check coverage

CI requires 100% of reported lines, branches, and executable methods in each
runtime assembly in both configurations. Use fresh results directories and each
project's runsettings. Repeat these commands with `ReleaseLean` in the
configuration and output paths.

```powershell
dotnet test tests/SwiftCollections.Tests/SwiftCollections.Tests.csproj -c Release --no-build --collect:"XPlat Code Coverage" --settings tests/SwiftCollections.Tests/coverlet.runsettings --results-directory artifacts/coverage/Release/core
dotnet test tests/SwiftCollections.FixedMathSharp.Tests/SwiftCollections.FixedMathSharp.Tests.csproj -c Release --no-build --collect:"XPlat Code Coverage" --settings tests/SwiftCollections.FixedMathSharp.Tests/coverlet.runsettings --results-directory artifacts/coverage/Release/fixedmathsharp
./.assets/scripts/assert-full-coverage.ps1 -CoverageDirectory artifacts/coverage/Release
```

Add focused tests for uncovered reachable paths and remove proven unreachable
branches. See the [complexity register](docs/complexity-exceptions.md) for
methods that merit a separate complexity review.

## Check NativeAOT

The core suite starts the [managed consumer](tests/Consumers/NativeAot) with
dynamic code and JSON reflection disabled. Publishing with a runtime identifier
adds the FixedMathSharp companion. Both native profiles check JSON bytes,
comparer behavior, ticket reuse, lazy pools and repeated 2D and 3D queries using
the restored key order. The `pools` operation also forces garbage collection
after the array pool rejects zero and negative capacities. The core suite runs
this check in a separate process to isolate finalizer failures.

Run each operation in its own process so a save cannot prime a load. On Windows
with published dependencies, use the following commands.

```powershell
dotnet publish tests/Consumers/NativeAot/NativeAot.csproj -c Release -r win-x64 -p:GeneratePackageOnBuild=false -o artifacts/native
if ($LASTEXITCODE) { throw "NativeAOT publish failed" }
foreach ($operation in 'save', 'load', 'pools', 'binary-load', 'binary-save', 'record-load', 'record-save') {
    ./artifacts/native/NativeAot.exe $operation
    if ($LASTEXITCODE) { throw "NativeAOT $operation failed" }
}
```

Repeat with `ReleaseLean` and only `save`, `load` and `pools`. Standard uses
[closed MemoryPack registrations](docs/site/guides/serialization-and-diagnostics.md#bootstrap-a-closed-list-on-nativeaot)
to check frozen collection bytes directly and through Chronicler records. On
Linux use `linux-x64` and `./artifacts/native/NativeAot`. For sibling sources
use the same build properties as the
[build workflow](.github/workflows/build-and-test.yml). It rejects trimming and
NativeAOT warnings from either SwiftCollections assembly.

<a id="documentation-and-cleanup"></a>

## Check formatting and documentation

Use the pinned SDK and Node.js/npm to check formatting.

```powershell
dotnet format whitespace SwiftCollections.slnx --verify-no-changes
npx --yes prettier@3.9.5 --check .
```

Before applying semantic formatter suggestions, check both runtime targets. For
example, imports used by a `netstandard2.1` serialization branch can be reported
as unused when the formatter checks only `net10.0`.

Build the reference site from the Standard Release assemblies. DocFX reads the
DLLs and adjacent XML files from `bin/Release/net10.0` and resolves dependencies
in the same output directory.

```bash
dotnet build SwiftCollections.slnx -c Release -p:CopyLocalLockFileAssemblies=true
dotnet tool restore
dotnet tool run docfx docs/site/docfx.json --warningsAsErrors
```

Open `docs/site/obj/_site/index.html` and check the rendered changes. Edit
guides under [docs/site/guides](docs/site/guides), API contracts in source XML
comments, and version-specific instructions in [Migration](docs/MIGRATION.md).
Use the [Pages workflow](.github/workflows/coverage.yml) to reproduce coverage
report assembly and local link and anchor checks.

## Submit a focused pull request

Use the [pull request template](.github/PULL_REQUEST_TEMPLATE.md). Explain the
behavior, link the relevant issue, and report the checks you ran and their
results. Include benchmark evidence for hot-path changes and migration steps for
changed public or saved-data contracts. Keep generated outputs out of the PR.
See [Releasing](docs/releasing.md) for maintainer procedures.
