# SwiftCollections Contributor Guide

## Purpose

SwiftCollections is a framework-agnostic .NET collection library for
performance-sensitive code: simulations, games, spatial queries, deterministic
runtimes, pooling-heavy systems, and tooling that needs predictable
data-structure behavior.

The standard .NET collections remain the right default for ordinary application
code. This repository exists for the places where hot-path cost, storage layout,
dense iteration, deterministic hashing, pooling, or specialized integer-ID
ownership justify a sharper collection.

Priorities:

1. Prefer optimized, low time-complexity implementations. No band-aid solutions.
2. Preserve public API behavior and exception contracts unless a breaking change
   is intentional.
3. Keep hot paths allocation-conscious and benchmarkable.
4. Keep the core library engine-agnostic; Unity-specific packaging belongs in
   the separate Unity repository.
5. Maintain high test coverage, especially for new public APIs, serialization
   state, and edge-case branches.
6. Keep standard and lean package variants aligned.

## Start Here

Read these before making non-trivial changes:

1. `README.md` for the public front door and package orientation.
2. `docs/site/guides/OVERVIEW.md` for the collection, spatial query,
   serialization, and diagnostics map.
3. `SwiftCollections.slnx` and the relevant `*.csproj` files. They are the
   source of truth for compiled projects, package shape, and target frameworks.
4. The source folder under `src/SwiftCollections` or
   `src/SwiftCollections.FixedMathSharp` that owns the change.
5. The matching tests under `tests/SwiftCollections.Tests` or
   `tests/SwiftCollections.FixedMathSharp.Tests`.
6. Benchmarks under `tests/SwiftCollections.Benchmarks` when a change touches
   hot-path behavior or a performance claim.
7. `docs/complexity-exceptions.md` before refactoring high-complexity methods or
   adding a new intentional exception.
8. [Feature work overview](docs/feature-work/feature-work-overview.md) for
   active, deferred and completed feature plans. Keep design and phase evidence
   in each owning plan; do not assign feature work bug-tracker IDs.
9. [Issue tracker](docs/feature-work/issue-tracker.md) for bugs, defect
   investigations, resolved root causes and required verification.
10. [Benchmark signal backlog](docs/feature-work/benchmark-signal-hardening-backlog.md)
    for measured performance, allocation, scaling and benchmark reliability
    concerns.

## Source Of Truth

When docs, workflows, and project files disagree, trust the project files and
source code first, then update the docs.

Compiled projects:

| Project                  | Path                                                                                       | Target Frameworks        |
| ------------------------ | ------------------------------------------------------------------------------------------ | ------------------------ |
| Core library             | `src/SwiftCollections/SwiftCollections.csproj`                                             | `netstandard2.1;net10.0` |
| FixedMathSharp companion | `src/SwiftCollections.FixedMathSharp/SwiftCollections.FixedMathSharp.csproj`               | `netstandard2.1;net10.0` |
| Core unit tests          | `tests/SwiftCollections.Tests/SwiftCollections.Tests.csproj`                               | `net10.0`                |
| FixedMathSharp tests     | `tests/SwiftCollections.FixedMathSharp.Tests/SwiftCollections.FixedMathSharp.Tests.csproj` | `net10.0`                |
| NativeAOT consumer       | `tests/Consumers/NativeAot/NativeAot.csproj`                                               | `net10.0`                |
| Benchmarks               | `tests/SwiftCollections.Benchmarks/SwiftCollections.Benchmarks.csproj`                     | `net10.0`                |

Keep these aligned whenever behavior, public API, package variants, or workflow
expectations change:

- `README.md`
- `docs/site/guides/OVERVIEW.md` and the DocFX source and configuration under
  `docs/site`
- `docs/complexity-exceptions.md`
- `docs/feature-work/feature-work-overview.md` for feature scope and plan status
- `docs/feature-work/issue-tracker.md` for bug intake and resolution evidence
- relevant tests and benchmarks
- `.github/workflows/build-and-test.yml`
- `.github/workflows/coverage.yml`
- `.github/workflows/publish-nuget.yml`

## Repository Map

| Path                                          | Purpose                                                | Notes                                                                                                                                                             |
| --------------------------------------------- | ------------------------------------------------------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `src/SwiftCollections/Collection`             | Core collection types grouped by owner                 | Each family keeps its main implementation, nested types, enumerators and persistence partials together; shared contracts and capacity policy live in `Support`.   |
| `src/SwiftCollections/Dimension`              | Flat 2D/3D arrays and typed array helpers              | Preserve index math and bounds behavior.                                                                                                                          |
| `src/SwiftCollections/Comparer`               | Equality and ordering comparer implementations         | Includes deterministic string comparers and the integer ordering comparer; persistence registration belongs in `Serialization/Comparers`.                         |
| `src/SwiftCollections/Observable`             | Observable collection variants                         | Prefer for tooling/host-facing notifications, not simulation hot paths without evidence.                                                                          |
| `src/SwiftCollections/Pool`                   | Object, array, and collection pools                    | Collection pools and their lifecycle helper live in `Collection`; independent array/object pools stay at the root.                                                |
| `src/SwiftCollections/Query`                  | Spatial indexes, bounds, and shared query machinery    | `BVH`, `SpatialHash`, `Quadtree` and `Octree` group index families; `Bounds` holds public volume contracts/backends, and `Shared` holds internal index machinery. |
| `src/SwiftCollections/Serialization`          | State structs and JSON/state converter support         | Build after changing state shape or serialization constructors.                                                                                                   |
| `src/SwiftCollections/Utility`                | Shared hashing and array-sorting algorithms            | Preserve helper exception contracts.                                                                                                                              |
| `src/SwiftCollections.FixedMathSharp`         | Fixed-point spatial query companion                    | Mirrors the core query family and `Bounds` folders; depends on FixedMathSharp or FixedMathSharp.Lean.                                                             |
| `tests/SwiftCollections.Tests`                | Core xUnit v3 tests                                    | References only the core runtime assembly and mirrors its source areas.                                                                                           |
| `tests/SwiftCollections.FixedMathSharp.Tests` | Companion xUnit v3 tests                               | References the FixedMathSharp companion and can validate it against a published core package.                                                                     |
| `tests/SwiftCollections.Benchmarks`           | BenchmarkDotNet benchmarks                             | Alias-based runner supports `list`, `dictionary`, `query`, `all`, and other selections.                                                                           |
| `docs/site`                                   | Branded DocFX landing page, conceptual guides, and API | Publishes both runtime assemblies; generated `obj` output is ignored.                                                                                             |
| `.assets/scripts`                             | PowerShell release/version helpers                     | Requires PowerShell and GitVersion.Tool.                                                                                                                          |

Ignore generated output when reviewing structure:

- `bin/`
- `obj/`
- `TestResults/`
- `artifacts/`
- `BenchmarkDotNet.Artifacts/`

## Package Variants And Serialization

The repo builds four NuGet package IDs:

- `SwiftCollections`
- `SwiftCollections.Lean`
- `SwiftCollections.FixedMathSharp`
- `SwiftCollections.FixedMathSharp.Lean`

`ReleaseLean` sets `SWIFTCOLLECTIONS_DISABLE_MEMORYPACK`. In lean builds,
MemoryPack-specific source is excluded or shimmed and package references switch
to lean dependencies where applicable.

Serialization guidance:

- Types marked `[MemoryPackable]` are partial and depend on source generators in
  standard builds, except authored `GenerateType.NoGenerate` implementations.
- SortedList, Dictionary, HashSet, BiDictionary and ObservableDictionary own
  strict comparer-aware JSON and MemoryPack envelopes. Reuse the shared registry
  lifecycle and wire metadata helpers; keep registry resolution at persistence
  boundaries and raw DTOs unchanged. Hash owners privately rebuild fresh tables
  without ordinary insertion, notifications or fresh collision entropy. Preserve
  all three BiDictionary roles and reject its projection through a Dictionary
  serializer contract. Follow the serialization guide for codecs and the
  version-one-only breaking format; do not add legacy readers or fallback.
- State-backed collections should preserve state constructors and state structs.
- SwiftDenseTicketMap and SwiftTicketStore keep their one-State MemoryPack
  Object envelope with authored owner readers and generated readonly state
  codecs. Reuse `SwiftStateMemoryPack` for header/omitted-state handling; only a
  zero-member owner reads prior State. Preserve null/failure behavior,
  owner-array registration and the existing target-specific formatter API shape.
- Comparer-aware JSON converters compile for `netstandard2.1` and `net10.0` in
  standard and Lean builds.
- Shared MemoryPack and interpolated-handler compatibility attributes come from
  Chronicler packages. Preserve existing package/target preprocessor patterns.
  The dictionary-specific internal nullability annotation stays with its
  existing namespace and owner.
- Build both standard and lean configurations after changing serialized fields,
  state structs, MemoryPack attributes, JSON converter behavior, or constructor
  signatures.
- Chronicler recording contracts remain in `Chronicler`; JSON converter types
  use `Chronicler.Serialization`. Preserve collection and state type identities.
- `UseLocalLsfStack=true` selects sibling Chronicler and FixedMathSharp
  projects, including the Lean shim. See `CONTRIBUTING.md` for coordinated
  source validation; local assembly identities are build fixtures, not release
  decisions.

## Collection Design Rules

Use the right container for the ownership model:

| Use case                                                             | Preferred container                              |
| -------------------------------------------------------------------- | ------------------------------------------------ |
| General key/value lookup with arbitrary keys                         | `SwiftDictionary<TKey, TValue>`                  |
| General unique values                                                | `SwiftHashSet<T>`                                |
| Stable integer slots owned by the container                          | `SwiftSlotMap<T>`                                |
| Stable handles with stale-reference protection                       | `SwiftTicketMap<T>`                              |
| Owned generation-checked handles with packed live-value iteration    | `SwiftDenseTicketMap<T>`                         |
| Packed values keyed by another owner's index/generation tickets      | `SwiftTicketStore<T>`                            |
| Membership for compact externally owned non-negative integer IDs     | `SwiftSparseSet`                                 |
| Values attached to compact externally owned non-negative integer IDs | `SwiftSparseMap<T>`                              |
| Dense unique-value iteration with hash-backed membership             | `SwiftPackedSet<T>`                              |
| Arbitrary, huge, or widely sparse integer IDs                        | `SwiftHashSet<int>` or `SwiftDictionary<int, T>` |

Keep the [collection-selection guide](docs/site/guides/collections.md) as the
canonical explanation of these choices. A ticket's meaning belongs to its
issuer: SwiftTicketMap permits matching default tokens and finite generation
wrap, while SwiftDenseTicketMap rejects default tokens and retires exhausted
slots. Passing only ticket.Index to a sparse collection drops generation
validation. Stable identity never promises stable borrowed storage.

SwiftTicketStore owns local entries, not issuer lifetime. It accepts generation
zero, rejects any occupied-index attachment and never advances generations.
Validate tickets with the issuer and coordinate attachment/teardown externally.
SwiftDenseTicketMap and SwiftTicketStore share the bounded cold growth policy in
`SwiftDenseCapacity`; keep issuer history and store membership separate.

Sparse containers allocate lookup storage based on the highest stored ID. Do not
use them for arbitrary large IDs unless a benchmark and memory budget justify
it.

Keep hot-path collection code direct and auditable:

- Avoid LINQ, iterator allocations, delegates, closures, and boxing in hot
  loops.
- Prefer contiguous storage and simple loops when they preserve semantics.
- Preserve swap-back, tombstone, probing, freelist, and generation invariants.
- Derived dictionaries must override the virtual indexer when assignment owns
  extra invariants or notifications; base and dictionary-interface assignments
  must reach the same mutation contract.
- Do not split high-complexity probe or mutation methods merely to lower a
  metric if the split adds indirection or obscures invariants.
- When complexity remains intentionally high, update
  `docs/complexity-exceptions.md` with coverage and rationale. That register
  records complexity exceptions only; it cannot waive coverage requirements.

## Pool Lifecycle Rules

- `SwiftCollectionPool<TCollection, TItem>` and `SwiftSparseMapPool<T>` share
  `SwiftPoolLifecycle<T>`; keep it in a mutable, non-readonly field. Copies or
  defensive copies would separate disposal and backing-pool replacement.
- Keep factory/reset delegates static and cached. A backing pool must not retain
  its wrapper through a callback; existing finalizer tests retain backing pools.
- Guard backing-pool access before lazy initialization. `Flush` is reusable,
  `Dispose` is terminal, and unused cleanup must not initialize a backing pool.
- Preserve generic-base null rejection, typed null-return no-ops, and disposal
  checks before null handling. Retain thin `Release` overrides where parameter
  names are part of the existing named-argument API.

## Spatial Query Rules

The query structures are runtime indexes, not passive data bags:

- `SwiftBVH<TKey, TVolume>`: best for heterogeneous broad-phase queries and
  mixed object sizes.
- `SwiftSpatialHash<TKey, TVolume>`: best for high-churn, mostly uniform object
  sizes and sparse query windows.
- `SwiftOctree<TKey, TVolume>` and `SwiftQuadtree<TKey, TVolume>`: best for
  uneven density and repeated regional queries inside fixed world bounds.

Preserve these expectations:

- Keep query result behavior deterministic and duplicate-safe.
- XY and XYZ spatial hashes share the embedded mutable `SpatialHashCore`; keep
  dimensional stepping in their grid adapters. Bind key-map callbacks to the
  wrapper instance so they read the current core after growth or clear, never a
  captured struct copy. Reuse the fixed-cell floor/clamp helper in both
  wrappers.
- Quadtrees and octrees share the embedded mutable `SubdivisionTreeCore` and
  wrapper-bound key-map callbacks. Keep four/eight-child behavior at the
  partitioner boundary and reuse fixed midpoint/span arithmetic. Preserve
  parent-first traversal, straddlers, merge order and the empty-tree `Clear`
  no-op, which can retain subdivided topology.
- Keep mutable query structures single-owner unless the caller synchronizes
  access externally.
- Keep all-hit query APIs writing into caller-owned collections.
- Avoid hidden allocations in query traversal, candidate gathering, and
  duplicate filtering.
- For deterministic fixed-point consumers, prefer the
  `SwiftCollections.FixedMathSharp` wrappers over `System.Numerics` query
  helpers.

## Code Style And Conventions

C# 14 is the default language version; runtime projects override it to C# 11 for
`netstandard2.1`. Tests and benchmarks use C# 14.

- Library and tests use file-scoped namespaces.
- `ImplicitUsings` is disabled. Add explicit `using` directives.
- Nullable settings differ by project:
  - `src/SwiftCollections` and the NativeAOT consumer have nullable enabled.
  - `src/SwiftCollections.FixedMathSharp`, unit tests, and benchmarks have
    nullable disabled.
  - Do not introduce broad nullable churn outside the touched area.
- Every authored public/protected API needs a concise XML summary and applicable
  parameter, type-parameter, return and property-value contracts. Document
  ownership, invalidation, ordering, failure mutation and relevant exceptions.
  Use shared inherited comments only after checking the rendered reference.
- Larger collection types often use `#region` blocks; preserve local style.
- Avoid unrelated namespace or style changes. Keep cleanup explicit through the
  commands in `CONTRIBUTING.md`, excluding generated output.
- Group source files by owner or responsibility. Keep all partial files for an
  owner together, retain shared state DTOs under `Serialization/State`, and
  preserve namespace/type identities when reorganizing folders.
- Every internal type under `src` needs a concise XML summary describing its
  purpose. Keep internal member documentation selective.
- Give each namespace-level type or delegate its own file. Public/internal
  nested types use companion files while preserving generic constraints and CLR
  identities; private nested helpers may stay with their owner.
- Authored C# files under `src` carry the current filename/MIT license header.
  Test and benchmark files under `tests` do not carry license headers.
- Keep conceptual documentation under `docs/site/guides`; preserve the existing
  `guides/OVERVIEW.html` entry route. Do not hand-edit generated
  `docs/site/obj`.
- DocFX consumes both standard `Release/net10.0` DLLs and adjacent XML files.
  Check emitted XML for both frameworks and Release/ReleaseLean separately;
  account for generated serializer APIs, synthesized members and hidden explicit
  interface implementations. Start inventory checks from clean generated
  metadata/site directories; stale local files can survive a DocFX rebuild. See
  `CONTRIBUTING.md` for the documentation workflow.
- Leave work unstaged and uncommitted unless the user explicitly requests a
  commit.
- Minimize XML/project-file formatting churn. Existing XML files mix tabs and
  spaces.
- Keep comments useful and sparse. Explain invariants, not obvious assignments.

## Testing And Coverage

Full coverage is an explicit repo priority.

- If you change behavior in `src/SwiftCollections/Collection`, update matching
  tests under `tests/SwiftCollections.Tests/Collection`.
- If you change `Dimension`, `Observable`, `Pool`, `Query`, `Serialization`,
  `Utility`, or diagnostics behavior, update the corresponding test area.
- If you change `src/SwiftCollections.FixedMathSharp`, update
  `tests/SwiftCollections.FixedMathSharp.Tests`.
- New public APIs should have focused behavior, edge-case, serialization/state,
  and invalid-input tests where applicable.
- Require 100% reported line, branch and executable-method coverage for both
  runtime assemblies in standard and Lean builds. Prove and remove unreachable
  branches rather than retaining uncovered guards or adding coverage exclusions.
- Use each test project's `coverlet.runsettings` so core and companion coverage
  are collected independently; generated MemoryPack files stay excluded.
- Run `.assets/scripts/assert-full-coverage.ps1` against fresh results
  containing both test projects. The same check runs in every build/test CI lane
  and before Pages publication; a green test run alone does not establish full
  coverage.

## Validation Commands

Use the solution root as the working directory.

Install the SDK selected by `global.json` and the runtimes targeted by the test
and benchmark projects. The CI setup lists the supported versions.

Build everything:

```bash
dotnet build SwiftCollections.slnx -c Debug
```

Run both unit-test projects:

```bash
dotnet test SwiftCollections.slnx -c Debug --no-build
```

Run coverage for both runtime assemblies:

```bash
dotnet test tests/SwiftCollections.Tests/SwiftCollections.Tests.csproj -c Debug --no-build --collect:"XPlat Code Coverage" --settings tests/SwiftCollections.Tests/coverlet.runsettings
dotnet test tests/SwiftCollections.FixedMathSharp.Tests/SwiftCollections.FixedMathSharp.Tests.csproj -c Debug --no-build --collect:"XPlat Code Coverage" --settings tests/SwiftCollections.FixedMathSharp.Tests/coverlet.runsettings
```

Run benchmark selections:

```bash
dotnet run --project tests/SwiftCollections.Benchmarks/SwiftCollections.Benchmarks.csproj -c Release -f net10.0 -- list
dotnet run --project tests/SwiftCollections.Benchmarks/SwiftCollections.Benchmarks.csproj -c Release -f net10.0 -- dictionary
dotnet run --project tests/SwiftCollections.Benchmarks/SwiftCollections.Benchmarks.csproj -c Release -f net10.0 -- query --list flat
dotnet run --project tests/SwiftCollections.Benchmarks/SwiftCollections.Benchmarks.csproj -c Release -f net10.0 -- all --list flat
```

For release-sensitive or package-variant changes, also verify `Release` and
`ReleaseLean`:

```bash
dotnet build SwiftCollections.slnx -c Release
dotnet test SwiftCollections.slnx -c Release --no-build
dotnet build SwiftCollections.slnx -c ReleaseLean
dotnet test SwiftCollections.slnx -c ReleaseLean --no-build
```

Build CI selects pinned sibling sources on develop pushes and PRs targeting
develop; main and other branches validate released packages. A develop -> main
PR uses package mode. Preserve explicit `UseLocalLsfStack` selection through
restore/build/test, serial source builds, source/package cache separation and
GitVersion's owning checkout path. Pass
`-p:DisableTransitiveProjectReferences=true` globally on every source-mode
restore/build/test command so inferred sibling references cannot lose explicit
assembly identities; CI sets it to false in package mode. See
[branch-specific CI dependencies](docs/releasing.md#branch-specific-ci-dependencies).

## CI And Release Notes

- `build-and-test.yml` runs `Release` and `ReleaseLean` on Ubuntu and Windows,
  collecting and enforcing full coverage for both runtime assemblies in each
  lane. Run the [NativeAOT checks](CONTRIBUTING.md#check-nativeaot) in both
  profiles for persistence, pool, spatial query or dependency changes. Keep the
  companion reference scoped to native publishing so the managed core tests can
  still run independently.
- `coverage.yml` publishes one GitHub Pages site after a successful `main` push:
  DocFX at the root, both runtime assemblies under `/api`, and the runtime
  coverage report under `/coverage`.
- `publish-nuget.yml` runs on GitHub releases, resolves legacy or package-family
  tags, tests `Release` and `ReleaseLean`, packs and validates only the selected
  package family, and publishes those `.nupkg` artifacts to NuGet. Scoped
  companion releases run their tests against the configured published core
  package version.
- Package metadata lives in the project files. Packaging includes the package
  family's `README.md` and `LICENSE`, `NOTICE`, `COPYRIGHT`, and `icon.png` from
  the repo root.
- Generated build, test, coverage, package, and benchmark output must not be
  committed.

## Quick Checklist

- Confirm the file being edited is part of the compiled project.
- Preserve compatibility for `netstandard2.1` and `net10.0`.
- Preserve standard and lean package behavior.
- Preserve public API and exception contracts unless a breaking change is
  intentional.
- Add or update targeted tests for behavior changes.
- Run relevant build/tests before finishing.
- Run benchmarks when changing a measured hot path or making a performance
  claim.
- Update README, `docs/site/guides/OVERVIEW.md`, package metadata, or complexity
  exceptions when the public API, package shape, workflow, or performance story
  changes.

## Shared Diagnostics Ownership

Use the independent `Chronicler.Diagnostics` package for diagnostic channels,
lazy logging handlers, and `ChronicleGuard` guards. It does not depend on
`Chronicler.Core`. Keep library-specific channels, formatters, and logger
facades in their owning library. `UseLocalLsfStack=true` selects the sibling
diagnostics project; standard and Lean builds use the same diagnostics package.
