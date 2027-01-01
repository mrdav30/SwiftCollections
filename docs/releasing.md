# Releasing SwiftCollections

## Choose the version and package family

Preview the lockstep version with the pinned SDK and GitVersion.Tool from the
repository root.

```powershell
dotnet-gitversion -output json -nofetch
./.assets/scripts/set-version-and-build.ps1
```

Use `MajorMinorPatch` for a stable release. `FullSemVer` can have a prerelease
suffix. [GitVersion.yml](../GitVersion.yml) defines how conventional commits and
`+semver:` directives influence the version. The local helper builds both
families by default. For a scoped build, pass the family and stable version
explicitly.

```powershell
./.assets/scripts/set-version-and-build.ps1 -PackageFamily SwiftCollections -Version 9.1.0
```

The helper writes eight ZIPs to `artifacts/releases` for a full build or four
for a single family. Each project has Standard and Lean archives for
`netstandard2.1` and `net10.0`. Use `-OutputDirectory` to keep a candidate
separate. Relative paths start at the repository root.

Only ZIPs survive staging cleanup. The helper leaves ordinary `bin` and `obj`
files untouched, so packages there may be from an earlier build. For local NuGet
inspection, follow the build and pack steps in the release workflow. Use a fresh
package output directory and check the selected family's version and
dependencies before publishing.

| GitHub release tag                           | Packages                         |
| -------------------------------------------- | -------------------------------- |
| `v<version>`                                 | All four packages at one version |
| `SwiftCollections/v<version>`                | Core Standard and Lean           |
| `SwiftCollections.FixedMathSharp/v<version>` | Companion Standard and Lean      |

The [release workflow](../.github/workflows/publish-nuget.yml) builds a lockstep
release with the core from the same checkout. For a scoped companion release it
builds and tests against the matching published core at
`SwiftCollectionsPackageVersion` in the
[companion project](../src/SwiftCollections.FixedMathSharp/SwiftCollections.FixedMathSharp.csproj).
Update the minimum when the companion requires a newer core and publish both
core profiles first. The v9.1.0 companion requires core 9.1.0 because the old
core calls a guard removed by Chronicler.Diagnostics 2.0.0.

The planar BVH wrappers now select their balancing policy through a protected
core constructor introduced after 9.1.0. Publish the core and companion together
for this change. Before the next scoped companion build, set the minimum for
both profiles to a published core that includes that constructor.

## Branch-specific CI dependencies

Develop pushes and PRs targeting `develop` use immutable sibling commits in the
[build-and-test workflow](../.github/workflows/build-and-test.yml). Other
branches and PRs to `main` use published packages. Update source pins to
reviewed upstream commits and keep source and package caches separate. The
workflow validates Release and ReleaseLean on Windows and Linux for the selected
dependency mode.

Source mode uses explicit references at library, test, and benchmark boundaries.
Pass `-p:DisableTransitiveProjectReferences=true` globally to restore, build,
and test. Build serially to avoid shared output races. Source builds use
`0.0.0-sc-local-lsf`, `0.0.0-chronicler-local-lsf`, and `0.0.0-fms-local-lsf`
for the respective package identities and `0.0.0.0` for assembly/file versions.
The ZIP helper explicitly selects published dependencies and the correct
MemoryPack profile for each build, even in a source-mode shell. It checks
assembly versions, XML documentation, dependency identities and the complete
archive set before copying ZIPs. It leaves the caller's environment unchanged.
For direct `dotnet` commands, select package mode explicitly and restore again.

## Validate the release candidate

- Validate both package graphs and target frameworks. Inspect restored assets
  for direct pins, downgrades, and Standard/Lean mixing. Test the companion's
  isolated package path against the required core if releasing it separately.
- Run the full raw coverage gate described in [Contributing](../CONTRIBUTING.md)
  for both profiles. Check the packed DLL/XML pairs, NuGet dependency groups,
  package README, license, icon, and symbol packages for every expected ID.
- When serialization changes, check target-framework interchange, Standard/Lean
  JSON interchange and old/new readers. Include direct, nested, and failed
  ref-existing loads, comparer registry binding, and owner continuation. Use the
  existing Unity smoke hosts with matching `netstandard2.1` plugins for adapter
  changes. Verify Mono and IL2CPP separately. Check the player backend,
  stripping level, exit result, and reflection-disabled JSON metadata setup. On
  Windows, IL2CPP needs the MSVC toolchain and Windows SDK required by the
  target Unity version.
- For release timing comparisons, build the caller once per optimized profile.
  Confirm the actual loaded dependency versions and assembly hashes after
  timing. Warm after setup GC, measure separately from diagnostics, and inspect
  every expected result and launch. Record evidence and limits in the
  [benchmark backlog](feature-work/benchmark-signal-hardening-backlog.md).
- Build DocFX from fresh `docs/site/obj/api` and `docs/site/obj/_site`
  directories. When changing the public reference, verify emitted XML for both
  frameworks and profiles, including generated and target-specific members.
  Check the assembled artifact with the
  [Pages workflow](../.github/workflows/coverage.yml). Compare existing routes
  and anchors when changing site layout.

## Publish and verify

Write release notes from the previous matching tag and record upgrade steps in
[Migration](MIGRATION.md). Tag the reviewed commit using the selected release
family and publish its GitHub release. The NuGet workflow validates the expected
package family and uses NuGet trusted publishing. If publication uploads only
part of a family, rerun the same workflow. It uses `--skip-duplicate` to retry
the missing packages.

The [Discord workflow](../.github/workflows/github-releases-to-discord.yml)
announces GitHub releases. A successful main push triggers
[Pages](../.github/workflows/coverage.yml) after build and test. Check the
[public site](https://mrdav30.github.io/SwiftCollections/), the release, and the
NuGet pages for the expected versions and files.
