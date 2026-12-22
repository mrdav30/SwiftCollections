# Issue Tracker

Track correctness defects and defect investigations in SwiftCollections and its
FixedMathSharp companion. Use the
[benchmark backlog](benchmark-signal-hardening-backlog.md) for measured
performance and the [feature overview](feature-work-overview.md) for design
work.

## Intake rules

<a id="tracker-rules"></a>

- Assign the next unused `SC-Issue-NNN` ID. Next is `SC-Issue-033`. Keep retired
  IDs reserved.
- Record priority, status, affected owner and version, expected and actual
  behavior, impact, reproduction, and the next action. Label reports that still
  need reproduction.
- Preserve unique inputs, commands, and observed results in tracked files. Link
  an existing plan, regression, or closeout for longer evidence.
- Close with the date, outcome, and verification or reopening trigger.
  Distinguish a verified fix from an investigation closed by decision.

## Reproducing active issues

The snippets are independent console programs. At the repository root, create a
console project outside the checkout, reference the core project, replace its
`Program.cs` with one snippet, and run it:

```bash
dotnet new console --framework net10.0 --output ../SwiftCollectionsRepro
dotnet add ../SwiftCollectionsRepro/SwiftCollectionsRepro.csproj reference src/SwiftCollections/SwiftCollections.csproj
dotnet run --project ../SwiftCollectionsRepro/SwiftCollectionsRepro.csproj -c Release -p:UseLocalLsfStack=false
```

Include these imports before each snippet:

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using SwiftCollections;
using SwiftCollections.Dimensions;
using SwiftCollections.Utility;
```

Each entry records the revision and environment of its observed result. Use that
revision when reproducing historical behavior; a passing run after a fix must be
distinguished from the original failure. Reproducer inputs, output, diagnosis,
decisions and reopening criteria stay with their owning issue.

## Active Issues

List highest impact first. Break ties by reproducibility and then age.

No active issues.

## Resolved Issues

Dates describe the original closure. Evidence records the tested revisions and
any remaining limits.

| Issue                                                                                                 | Closed     | Outcome                                                                                                                                                             | Evidence                                                                                                                                                                                                       |
| ----------------------------------------------------------------------------------------------------- | ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| [SC-Issue-031](#sc-issue-031---lazy-finalization-can-terminate-the-process)                           | 2026-12-22 | Removed automatic disposal of managed lazy values during finalization.                                                                                              | [Reproduction and verification](#sc-issue-031---lazy-finalization-can-terminate-the-process)                                                                                                                   |
| [SC-Issue-032](#sc-issue-032---a-live-lease-can-lose-its-owner)                                       | 2026-12-22 | Collection and sparse-map leases keep the owner alive through the return attempt.                                                                                   | [Reproduction and verification](#sc-issue-032---a-live-lease-can-lose-its-owner)                                                                                                                               |
| [SC-Issue-030](#sc-issue-030---rejected-array-pool-capacity-can-terminate-the-process)                | 2026-12-22 | Rejected array pool construction could crash during finalization. Removed the managed-only finalizer.                                                               | [Reproduction and verification](#sc-issue-030---rejected-array-pool-capacity-can-terminate-the-process)                                                                                                        |
| [SC-Issue-029](#sc-issue-029---scoped-standard-archives-can-contain-lean-dependencies)                | 2026-12-15 | A scoped Standard ZIP could contain Lean dependencies. Each isolated build now selects and verifies its own profile and package graph.                              | [Reproduction and verification](#sc-issue-029---scoped-standard-archives-can-contain-lean-dependencies), [Release helper](../../.assets/scripts/set-version-and-build.ps1)                                     |
| <a id="sc-issue-028---pool-clear-stalls-when-destroy-callback-refills"></a>SC-Issue-028               | 2026-12-04 | Destroy callback refill stalled Clear. The regression timed out after 2 s on `73a0f5e`. Clear now stops at the starting inactive count.                             | [Reproducer and regressions](../../tests/SwiftCollections.Tests/Pool/SwiftObjectPool.Tests.cs), [Clear contract](../site/guides/pools-and-observables.md#scope-a-rental)                                       |
| <a id="sc-issue-027---benchmark-launcher-returns-success-for-rejected-arguments"></a>SC-Issue-027     | 2026-11-25 | The benchmark launcher returns a nonzero exit for rejected arguments or failed runs. Regression checks covered failed children and successful information commands. | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-027---benchmark-launcher-returns-success-for-rejected-arguments)                                                                                    |
| <a id="sc-issue-026---release-helper-accepts-inherited-source-mode-identities"></a>SC-Issue-026       | 2026-11-24 | The release helper rejects inherited source mode before building. The uppercase environment-value check caught the original failure route.                          | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-026---release-helper-accepts-inherited-source-mode-identities)                                                                                      |
| <a id="sc-issue-025---companion-package-minimum-omits-required-2d-core-apis"></a>SC-Issue-025         | 2026-11-24 | Raised the companion's then-current core minimum to 9.0.0 for 2D query APIs. Scoped packs and tests verified both profiles and frameworks.                          | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-025---companion-package-minimum-omits-required-2d-core-apis)                                                                                        |
| <a id="sc-issue-023---list-object-adapters-misclassify-callback-invalid-casts"></a>SC-Issue-023       | 2026-11-21 | Five list object adapters preserve exceptions from user callbacks. Reopen if valid conversions again mask callback failures.                                        | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-023---list-object-adapters-misclassify-callback-invalid-casts)                                                                                      |
| <a id="sc-issue-022---object-dictionary-adapters-misclassify-callback-invalid-casts"></a>SC-Issue-022 | 2026-11-21 | Dictionary object adapters preserve exceptions from comparers, overrides, and subscribers. Conversion and callback regressions passed.                              | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-022---object-dictionary-adapters-misclassify-callback-invalid-casts)                                                                                |
| <a id="sc-issue-020---numerics-octree-subdivision-overflows-finite-midpoints"></a>SC-Issue-020        | 2026-11-21 | Numerics octree subdivision uses widened midpoints and verifies rounded child spans. Extreme finite-coordinate regressions passed.                                  | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-020---numerics-octree-subdivision-overflows-finite-midpoints)                                                                                       |
| <a id="sc-issue-019---bvh-duplicate-and-null-key-policy-differs-from-peer-indexes"></a>SC-Issue-019   | 2026-11-21 | BVH upserts equal keys and rejects null keys before mutation. Generic, Numerics, and fixed-point regressions verified one leaf per key.                             | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-019---bvh-duplicate-and-null-key-policy-differs-from-peer-indexes)                                                                                  |
| <a id="sc-issue-018---duplicate-dictionary-add-emits-a-false-change-notification"></a>SC-Issue-018    | 2026-11-21 | Observable dictionary Add only notifies after successful insertion. Duplicate-add regressions covered all six dispatch forms.                                       | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-018---duplicate-dictionary-add-emits-a-false-change-notification)                                                                                   |
| <a id="sc-issue-017---disposed-collection-wrappers-still-rent-through-get"></a>SC-Issue-017           | 2026-11-21 | Disposed collection pools reject backing access through the shared lifecycle. Flush reuse and named Release arguments were verified.                                | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-017---disposed-collection-wrappers-still-rent-through-get)                                                                                          |
| <a id="sc-issue-016---pool-clear-loses-outstanding-rental-counts"></a>SC-Issue-016                    | 2026-11-21 | Object-pool Clear preserves outstanding rentals and counts correctly if destruction fails. Shared lifecycle regressions passed.                                     | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-016---pool-clear-loses-outstanding-rental-counts)                                                                                                   |
| <a id="sc-issue-015---slot-reinsertion-leaves-an-allocated-slot-on-the-free-stack"></a>SC-Issue-015   | 2026-11-21 | Slot reinsertion maintains free ownership and reuse order in O(1). Regression tests and the accepted small-value storage tradeoff are recorded.                     | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-015---slot-reinsertion-leaves-an-allocated-slot-on-the-free-stack)                                                                                  |
| <a id="sc-issue-014---packed-set-duplicate-state-breaks-membership-invariants"></a>SC-Issue-014       | 2026-11-21 | Packed-set restore rejects duplicates before publishing state. Failed replacement, count, order, and serialization regressions passed.                              | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-014---packed-set-duplicate-state-breaks-membership-invariants)                                                                                      |
| <a id="sc-issue-013---base-indexer-writes-bypass-bidirectional-bookkeeping"></a>SC-Issue-013          | 2026-11-21 | Base and interface indexer writes honor bidirectional and observable bookkeeping. Reopen for a dispatch route that bypasses either contract.                        | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-013---base-indexer-writes-bypass-bidirectional-bookkeeping)                                                                                         |
| <a id="sc-issue-012---dictionary-views-retain-detached-entry-arrays"></a>SC-Issue-012                 | 2026-11-20 | Retained dictionary views follow the owner's current arrays after growth, trim, and restore. The ten-case regression group passed.                                  | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-012---dictionary-views-retain-detached-entry-arrays)                                                                                                |
| <a id="sc-issue-011---power-of-two-recognition-accepts-a-negative-input"></a>SC-Issue-011             | 2026-11-20 | IsPowerOfTwo rejects negative inputs including int.MinValue. The focused theory verified the boundary and preserved the capacity sentinel.                          | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-011---power-of-two-recognition-accepts-a-negative-input)                                                                                            |
| <a id="sc-issue-010---sorted-list-restore-loses-its-ordering-invariant"></a>SC-Issue-010              | 2026-11-19 | Trusted sorted-state restore retains its caller-owned ordering contract. Reopen for failed valid-state continuation or an agreed policy change.                     | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-010---sorted-list-restore-loses-its-ordering-invariant)                                                                                             |
| <a id="sc-issue-009---list-to-list-copy-grows-the-destination-only-once"></a>SC-Issue-009             | 2026-11-18 | List-to-list CopyTo grows once for the source count and reuses fitting storage. Exact-fit, self-copy, and large-copy regressions passed.                            | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-009---list-to-list-copy-grows-the-destination-only-once)                                                                                            |
| <a id="sc-issue-008---exactly-full-queue-state-restores-an-invalid-tail"></a>SC-Issue-008             | 2026-11-18 | Restoring a full queue computes the tail with the new mask. FIFO refill, reuse, and serialization regressions passed.                                               | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-008---exactly-full-queue-state-restores-an-invalid-tail)                                                                                            |
| <a id="sc-issue-007---int16-normalization-fails-on-constant-input"></a>SC-Issue-007                   | 2026-11-18 | Int16 normalization handles constant input and exact rational interpolation. Full-domain sweeps verified the replacement.                                           | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-007---int16-normalization-fails-on-constant-input)                                                                                                  |
| <a id="sc-issue-006---dimensional-arrays-accept-inconsistent-shapes"></a>SC-Issue-006                 | 2026-11-18 | Dimensional arrays validate exact shape and product before mutation. Construction, resize, and restore regressions passed.                                          | [Closeout](done/issue-closeouts-through-v9.0.1.md#sc-issue-006---dimensional-arrays-accept-inconsistent-shapes)                                                                                                |
| <a id="sc-issue-005---cold-value-key-lookup-boxes-a-default-key"></a>SC-Issue-005                     | 2026-10-30 | Cold integer and enum lookups no longer box the default key. Allocation regressions verify the original 24-byte case.                                               | [Cold lookup and removal regressions](../../tests/SwiftCollections.Tests/Collection/SwiftFirstLookupAllocation.Tests.cs)                                                                                       |
| <a id="sc-issue-004---non-generic-list-enumeration-rejects-the-final-item"></a>SC-Issue-004           | 2026-10-28 | Non-generic enumerators handle the final item and invalid positions correctly. The closeout links the affected collections and regressions.                         | [Closeout and regressions](done/2026-10-28-enumerator-contract-closeout.md)                                                                                                                                    |
| <a id="sc-issue-003---hash-set-lookup-boxes-value-keys-in-unoptimized-builds"></a>SC-Issue-003        | 2026-10-26 | Hash-set lookups avoid value-key boxing in Debug. Warmed allocation and null/error regressions passed.                                                              | [Closeout](https://github.com/mrdav30/SwiftCollections/blob/2b4894f87980147934b1eb74603029e04fb84ec8/docs/feature-work/issue-tracker.md#sc-issue-003---hash-set-lookup-boxes-value-keys-in-unoptimized-builds) |
| <a id="sc-issue-002---collision-probes-stop-before-reaching-stored-entries"></a>SC-Issue-002          | 2026-10-07 | Dictionary and set probes traverse the full collision period. Wrapped-chain and trimmed-table regressions passed.                                                   | [Closeout](https://github.com/mrdav30/SwiftCollections/blob/5e0c4e0830342508c3fb87c2fe43cf7c30167522/docs/feature-work/issue-tracker.md#sc-issue-002---collision-probes-stop-before-reaching-stored-entries)   |
| <a id="sc-issue-001---pool-finalizer-coverage-depends-on-incidental-gc"></a>SC-Issue-001              | 2026-10-07 | Pool finalizer coverage uses isolated real-GC tests. Mutation checks verified detection of missing cleanup.                                                         | [Closeout](https://github.com/mrdav30/SwiftCollections/blob/5e0c4e0830342508c3fb87c2fe43cf7c30167522/docs/feature-work/issue-tracker.md#sc-issue-001---pool-finalizer-coverage-depends-on-incidental-gc)       |

### SC-Issue-031 - Lazy finalization can terminate the process

**High · Resolved 2026-12-22.** On Windows x64 with SDK 10.0.405, both profiles
at `f92929a` crashed after catching the expected argument exception for a null
factory or invalid mode. The finalizer read an incompletely constructed
`Lazy<T>`. Abandoning an initialized wrapper could also run arbitrary disposal
code and terminate the process if it threw.

Run the [consumer](../../tests/Consumers/NativeAot/Program.cs) with `pools` in a
separate process. The test drops the wrappers in a separate frame, forces
collection and waits for finalizers. All three cases now survive. The retained
value stays untouched.
[Explicit disposal](../../tests/SwiftCollections.Tests/Utility/SwiftLazyDisposable.Tests.cs)
still propagates failures without retry and leaves unused values uninitialized.
Reopen if garbage collection invokes the managed value's disposal again.

### SC-Issue-032 - A live lease can lose its owner

**High · Resolved 2026-12-22.** In both profiles at `f92929a`, return a lease
from a temporary `SwiftListPool<int>` or `SwiftSparseMapPool<int>` in a
non-inlined method. Collect and wait for finalizers. Disposing the lease threw
`ObjectDisposedException` because the wrapper had closed its backing pool.

The
[lifecycle tests](../../tests/SwiftCollections.Tests/Pool/SwiftPoolLifecycle.Tests.cs)
verify that `Get(out value)` keeps the owner alive through the return attempt,
including a throwing reset. A retained, disposed lease still permits finalizer
cleanup. Reopen if a return fails after collection, a lease switches pools
across a flush, or disposal keeps the wrapper alive.

### SC-Issue-030 - Rejected array pool capacity can terminate the process

**High · Confirmed on `9800d8d` · Ubuntu 24.04, .NET 10.0.7 Release, local
sources.** Catching the constructor's argument exception should be sufficient.
Instead, the finalizer calls `Dispose()` on a partially constructed
[SwiftArrayPool](../../src/SwiftCollections/Pool/SwiftArrayPool.cs). The guard
runs before `_sizePools` is initialized. Enumerating its values throws an
unhandled `NullReferenceException` on the finalizer thread (exit 134).

Run in a separate process with the console setup above and
`UseLocalLsfStack=true`. Keep the failed construction in a separate frame. A
top-level local can keep the object alive through collection and mask the
failure.

```csharp
RejectCapacity();
GC.Collect();
GC.WaitForPendingFinalizers();
Console.WriteLine("Survived");

[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
static void RejectCapacity()
{
    try { _ = new SwiftCollections.Pool.SwiftArrayPool<int>(poolMaxCapacity: 0); }
    catch (ArgumentOutOfRangeException) { Console.WriteLine("Rejected"); }
}
```

**Resolved 2026-12-22.** The pool owns only managed buckets. Removing its
finalizer and redundant finalization suppression leaves validation first and
keeps explicit disposal idempotent. Disposal drops cached arrays without
invoking the destroy callback.

On Windows x64 with SDK 10.0.405 at `3b57c60`, separate processes for zero and
negative capacity in Release and ReleaseLean printed `Rejected` and failed in
`SwiftArrayPool<T>.Finalize`. All four printed `Survived` after the fix. The
[pool tests](../../tests/SwiftCollections.Tests/Pool/SwiftArrayPool.Tests.cs)
run the [consumer](../../tests/Consumers/NativeAot/Program.cs) in a child
process so a finalizer failure cannot terminate the test runner. Reopen if
rejection causes a later failure or explicit disposal retains cached arrays.

### SC-Issue-029 - Scoped Standard archives can contain Lean dependencies

**Resolved 2026-12-15, high priority.** On Windows with SDK 10.0.405 at
`4f07acb`, run the following in a disposable checkout and a fresh PowerShell
process. The version below identifies the probe.

```powershell
$env:UseLocalLsfStack = 'false'
$env:DisableMemoryPack = 'true'
./.assets/scripts/set-version-and-build.ps1 -PackageFamily SwiftCollections.FixedMathSharp -Version 9.2.0
```

The old helper reported success. Both Standard ZIPs contained a
`SwiftCollections.FixedMathSharp.deps.json` referencing `FixedMathSharp.Lean`
9.1.2 and `SwiftCollections.Lean` 9.1.0. The source-mode guard from SC-Issue-026
did not cover an inherited MemoryPack setting. The helper accepted any populated
framework directory and left GitVersion variables in the caller's process.

The helper now passes explicit build properties and isolates restore and
compilation per profile. Verification covered both frameworks across the full
and two scoped builds (8 + 4 + 4 ZIPs) with conflicting source, core, version
and MemoryPack settings. The companion used the matching FixedMathSharp 9.2.0
package and either the checkout core or published core 9.1.0. Suppressing the
Lean dependency manifest in a disposable copy failed validation and preserved
all four prior scoped ZIP hashes. Reopen if a profile, dependency or version
mismatch survives validation or a failed build replaces release files.

## Historical Links

<a id="sc-issue-021"></a>
<a id="sc-issue-021---persist-collection-comparers-across-serializers"></a>

The former SC-Issue-021 feature record moved to the
[completed comparer plan](done/2026-11-20-comparer-persistence-plan.md#historical-feature-tracking-closeout).
These anchors preserve incoming links only; feature status belongs in the
[feature work overview](feature-work-overview.md#comparer-persistence).

## Issue Template

```markdown
### SC-Issue-NNN - Concise title

- **Status / priority:** Needs reproduction | Confirmed | Planned | Deferred
- **Discovered:** Date and source revision
- **Affected owners / impact:** Source owner and observable risk
- **Evidence / reproduction:** Focused failing case or portable command
- **Next action:** Focused investigation or fix and required verification
```
