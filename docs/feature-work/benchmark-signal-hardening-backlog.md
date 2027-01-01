# Benchmark Signal Hardening Backlog

Track measured performance, allocation, scaling, and benchmark reliability in
SwiftCollections and its FixedMathSharp companion. Report correctness defects in
the [issue tracker](issue-tracker.md).

## Intake Rules

- Assign the next unused `SC-Benchmark-NNN` ID. Next is `SC-Benchmark-013`.
- Start from a measurement or repeatable harness failure. Record the source and
  dependency revisions, profile, runtime/SDK, host, exact command and inputs,
  and the baseline and observed values with units.
- Verify equivalent results and timed lifecycle. Inspect expected child
  processes, launches, and samples before comparing results. Keep incomplete
  runs out of comparisons and smoke runs out of performance claims.
- Record impact, limits and the next smallest experiment. Keep unique reproducer
  inputs and evidence in tracked text. On closure, link the evidence and retain
  the outcome plus a trigger for reopening.

## Active Signals

List highest impact first. Break ties by strength of evidence and then age.

No active signals.

## Resolved Signals

<a id="closed-signals"></a>

Measurements apply to the recorded workloads and revisions.

| Signal                                                                                                                                                                        | Closed     | Outcome and reopening                                                                                                                                              | Evidence                                                                                                                                       |
| ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------- |
| SC-Benchmark-012 · Ordered planar BVH insertion and traversal                                                                                                                 | 2027-01-01 | Retain planar balancing. Reopen on a measured bulk-load budget miss or renewed traversal cost.                                                                     | [Verification](#sc-benchmark-012)                                                                                                              |
| SC-Benchmark-011 · Sparse hash set clearing after large registrations                                                                                                         | 2026-12-22 | Bound ordinary clear by touched slots. Reopen on renewed capacity scaling or lookup regressions.                                                                   | [Verification](#sc-benchmark-011)                                                                                                              |
| <a id="sc-benchmark-010---ordered-slotmap-hole-skipping-in-movement-group-frames"></a>SC-Benchmark-010 · Ordered SlotMap hole-skipping in movement-group frames               | 2026-11-26 | Kept the existing SlotMap traversal after two bounded prefix-skipping prototypes. Reopen with a representative movement-group frame and an attributable saving.    | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-010---ordered-slotmap-hole-skipping-in-movement-group-frames)        |
| <a id="sc-benchmark-009---repeated-dense-slot-position-load-during-ticket-lookup"></a>SC-Benchmark-009 · Repeated dense slot-position load during ticket lookup               | 2026-11-25 | Kept the existing dense-ticket lookup after balanced measurements and a generation-first control. Reopen with a real consumer hit/miss mix and a reproducible win. | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-009---repeated-dense-slot-position-load-during-ticket-lookup)        |
| <a id="sc-benchmark-008---discarded-old-state-snapshots-during-ticket-owner-replacement"></a>SC-Benchmark-008 · Discarded old-state snapshots during ticket-owner replacement | 2026-11-23 | Removed old-state materialization during ticket-owner replacement. Reopen if allocations again vary with old-owner size or wire compatibility regresses.           | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-008---discarded-old-state-snapshots-during-ticket-owner-replacement) |
| <a id="sc-benchmark-007---value-key-spatial-hash-insertion-boxing"></a>SC-Benchmark-007 · Value-key spatial hash insertion boxing                                             | 2026-11-22 | Removed value-key boxing in four spatial hash facades. Typed unchanged-bounds upserts measured 0 B instead of 24 B per call in the reproduced tier.                | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-007---value-key-spatial-hash-insertion-boxing)                       |
| <a id="sc-benchmark-006---unattributed-native-exit-during-persistence-measurement"></a>SC-Benchmark-006 · Unattributed native exit during persistence measurement             | 2026-11-20 | Closed an unattributed native exit after a bounded reproduction attempt. Reopen with the failing input, payload, and diagnostics from a supported current run.     | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-006---unattributed-native-exit-during-persistence-measurement)       |
| <a id="sc-benchmark-005---comparer-persistence-hot-timing-acceptance"></a>SC-Benchmark-005 · Comparer-persistence hot timing acceptance                                       | 2026-11-20 | Accepted residual timing uncertainty after comparer-persistence isolation. Reopen for a reproducible workload regression above its practical budget.               | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-005---comparer-persistence-hot-timing-acceptance)                    |
| <a id="sc-benchmark-004---sorted-state-order-validation"></a>SC-Benchmark-004 · Sorted-state order validation                                                                 | 2026-11-19 | Kept the trusted sorted-state contract after measuring automatic validation and sorting. Reopen if the contract changes or valid-state continuation fails.         | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-004---sorted-state-order-validation)                                 |
| <a id="sc-benchmark-003---list-to-list-copy-capacity"></a>SC-Benchmark-003 · List-to-list copy capacity                                                                       | 2026-11-18 | Kept one-step list-copy growth and the fitting-buffer fast path. Reopen for a valid copy failure or repeatable allocation/cost regression.                         | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-003---list-to-list-copy-capacity)                                    |
| <a id="sc-benchmark-002---exact-int16-normalization"></a>SC-Benchmark-002 · Exact Int16 normalization                                                                         | 2026-11-18 | Retained exact Int32 normalization after local timing and correctness checks. Reopen for a repeatable representative-workload regression.                          | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-002---exact-int16-normalization)                                     |
| <a id="sc-benchmark-001---dimensional-resize-validation-code-generation"></a>SC-Benchmark-001 · Dimensional resize validation code generation                                 | 2026-11-18 | Moved dimensional resize validation off the hot path after a code-generation regression. Reopen for a repeatable nonempty regression on a supported JIT.           | [Closeout](done/benchmark-signal-closeouts-through-v9.0.1.md#sc-benchmark-001---dimensional-resize-validation-code-generation)                 |

### Detailed verification records

<a id="sc-benchmark-012"></a>

#### SC-Benchmark-012 — Ordered planar BVH insertion and traversal

**2026-12-31.** Gravitas melee targeting on `b8067cd0` exposed overlapping
subtrees after inserting two ordered fronts. Moving the balancing decision
after geometry selection on planar wrappers reduced traversal from 826,774
to 107,464 node visits for 1,024 projected circle requests. Retain 7,644
filtered candidates and 2,556 ordered hits. The generic and 3D policy stays
unchanged.

**Reproduce.** Compare core and fixed companion on `a2e6b27f` with the
planar balancing change, FixedMathSharp `d35a8113` and Chronicler `9cf9296f`.
Use Windows x64, i7-9700K, SDK 10.0.405, runtime 10.0.16, a disposable
net10.0 Release driver and four alternating process pairs. Replace the
entry point of a disposable Gravitas benchmark build with the probe
below and run `dotnet Gravitas.Benchmarks.dll`.
Use precomputed unit squares centered at (i % width, i / width), integer
division, width N / 4 for the front and √N for the grid. For each N of
1,024 and 4,096 use a `SwiftFixedBVH2D<int>` with 2N + 4 slots and a
`SwiftList<int>` with N + 2 slots. Clear before each of seven iterations.

1. Time inserting all keys in increasing order.
2. Time the first 1,024 center queries with half extents 13/8, clearing
   the list and accumulating each returned key plus one.
3. Time refitting all squares by (+½, +½). Record thread allocation across
   all three operations. Keep the last three iterations.

**Revision.** Walking all parents after insertion raised the default
JIT cost of 4,096 random inserts from 0.987 to 1.664 ms. The current
version expands each ancestor while descending. It records only the
branches where the chosen child already has two thirds of the leaves.
Repair those branches from the bottom up after adding the new leaf.
Keep child selection separate from the descent loop. In an isolated
screen this reduced random insertion from 1.248 to 0.990 ms. Simpler
cost comparisons alone did little. FixedMathSharp union and component
selection experiments yielded mixed additional gains and were discarded.

**Recheck.** With default JIT, repeat the entire sequence four times per
process. Report the median of four process medians on the last sequence.
Include a line (width N), random integer centers (seed 817 per case,
two calls to `Random.Next(256)` per square), and piles (grid coordinates
modulo 8). All query checksums matched and timed work allocated zero
managed bytes. Visits count a separate traversal after refitting.

| Input | Build ms | 1,024 queries ms | Refit ms | Post-move node visits |
| --- | ---: | ---: | ---: | ---: |
| 1,024 front | 0.169 → 0.175 | 3.535 → 0.484 | 0.037 → 0.037 | 874,084 → 74,138 |
| 1,024 grid | 0.176 → 0.191 | 4.216 → 0.601 | 0.064 → 0.046 | 584,744 → 94,296 |
| 1,024 line | 0.161 → 0.174 | 4.186 → 0.133 | 0.025 → 0.023 | 1,235,046 → 27,582 |
| 1,024 random | 0.197 → 0.201 | 0.798 → 0.369 | 0.086 → 0.090 | 101,860 → 49,686 |
| 1,024 piles | 0.193 → 0.190 | 5.255 → 2.619 | 0.071 → 0.049 | 798,720 → 466,528 |
| 4,096 front | 0.780 → 0.822 | 14.082 → 0.442 | 0.147 → 0.127 | 3,427,184 → 57,356 |
| 4,096 grid | 0.845 → 0.792 | 15.525 → 0.583 | 0.262 → 0.117 | 1,924,640 → 91,674 |
| 4,096 line | 0.767 → 0.772 | 15.561 → 0.149 | 0.108 → 0.095 | 3,852,946 → 31,698 |
| 4,096 random | 1.004 → 0.984 | 2.645 → 0.828 | 0.413 → 0.426 | 257,266 → 85,166 |
| 4,096 piles | 0.935 → 0.805 | 27.831 → 12.945 | 0.300 → 0.192 | 3,024,224 → 1,712,576 |

With tiering disabled for diagnosis, all ten construction medians
improved across four pairs using one sequence per process. The
4,096 front took 1.117 → 0.927 ms. The remaining default JIT cost
is small in the measured query-heavy use. Bulk loads followed by
few queries can still lose time.

**2027-01-01 · Closed for the measured workload.** Keep the planar policy
in `825ac4dd`. On the 1,024 front, construction cost 0.006 ms more while
1,024 queries saved 3.051 ms. On the 4,096 front the corresponding costs
were 0.042 ms more to build and 13.640 ms less to query. These results
cover query-heavy use. Reopen if a consumer with a known registration
budget shows repeatable pressure from bulk loading with few queries, or
if traversal regresses on the ordered fronts. Compare the actual mix
of inserts, removals, refits and queries, separating first use and reuse.

<a id="sc-benchmark-011"></a>

#### SC-Benchmark-011 — Sparse hash set clearing after large registrations

**2026-12-22 · Resolved locally.** Gravitas retained 8,192 slots in both its
coordinate set and GridForge's voxel set after tracing one floor. Each following
sphere typically needed just 13 keys. The old `SwiftHashSet<T>.Clear()` walked
through the highest occupied slot. Tracing small objects after a large object
repeatedly paid that cost.

The new clear chain covers every touched slot, including deleted slots, exactly
once. Reuse preserves the link. Growth, trim, comparer changes and trusted
restoration rebuild it. At or above one live key per eight slots, bulk clearing
bounds the sequential writes by eight slots per live key. Full reference release
still covers the array. Enumeration and persisted state retain their previous
ordering rules.

**Reproduce.** Run `set-clear --filter "*SetClearBenchmarks*"` with the Release
benchmark DLL. Compare `HashSet<int>` and `SwiftHashSet<int>` over the same 13
spread keys, including refill, after both tables have been populated. Capacities
are requests. The backing lengths can differ.

**Local control.** Windows x64, i7-9700K, SDK 10.0.405, .NET 10.0.16, tiering
off. The Gravitas source build pinned SwiftCollections `0f3a534` with the same
hash set sources as `6304b93`, Chronicler `0f0b7e4` and FixedMathSharp
`d261756`. In a separate paired probe, load baseline, patched and system
controls in the same process. Reverse order each sample. Use two warmups and 21
measured batches per launch, 500 cycles per batch at 8,192 slots. Three launch
medians for clear and refill of 13 keys ranged from 6,152.0 to 6,229.6 ns before
and 102.0 to 102.2 ns after, against 452.8 to 455.2 ns for the system set. All
three allocated zero during the measured loops. The matching 32-slot control
took 87.9–88.7 ns after versus 71.7–83.3 ns for the system set. Other suites
were active. Treat these as directional checks.

The first prototype encoded deletion in the link and slowed lookup. Using the
hash sign for occupancy retained all 31 bucket bits. Paired hit, miss and
remove/reinsert controls at 13/32, 1,024/2,048 and 4,096/8,192 keys/slots showed
no consistent slowdown in the final runs. Test zero, negative and colliding
hashes, removal to empty, sparse restore and reference release in
`SwiftHashSetTests`. Reopen if repeated small clears again scale with peak
capacity, or if a representative consumer shows a lookup or churn regression.

**2026-12-22 · Verification.** On SwiftCollections `6304b93`, all 2,465 core and
100 companion tests passed in Release, and 2,308 and 100 passed in ReleaseLean.
Both coverage gates passed. The new remove-to-empty regression first exposed a
high tombstone surviving a low-slot refill and clear. The maintained benchmark
completed all six dry cases. The paired timings above came from the separate
probe, using the fixture's key sequence and the middle sample by elapsed time.
See the [collection guide](../site/guides/collections.md) for the
retained-storage contract.

<a id="bounded-prefix-skipping-prototypes"></a>[Bounded prefix-skipping prototypes](done/benchmark-signal-closeouts-through-v9.0.1.md#bounded-prefix-skipping-prototypes)

<a id="retained-code-verification"></a>[Retained-code verification](done/benchmark-signal-closeouts-through-v9.0.1.md#retained-code-verification)

<a id="source-attribution-and-comparable-inputs"></a>[Source, attribution and comparable inputs](done/benchmark-signal-closeouts-through-v9.0.1.md#source-attribution-and-comparable-inputs)

<a id="position-first-balanced-benchmarkdotnet-results"></a>[Position-first balanced BenchmarkDotNet results](done/benchmark-signal-closeouts-through-v9.0.1.md#position-first-balanced-benchmarkdotnet-results)

<a id="generation-first-control-and-workstation-interruption"></a>[Generation-first control and workstation interruption](done/benchmark-signal-closeouts-through-v9.0.1.md#generation-first-control-and-workstation-interruption)

<a id="retained-change-and-verification"></a>[Retained change and verification](done/benchmark-signal-closeouts-through-v9.0.1.md#retained-change-and-verification)

<a id="allocation-and-bounded-timing-verification"></a>[Allocation and bounded timing verification](done/benchmark-signal-closeouts-through-v9.0.1.md#allocation-and-bounded-timing-verification)

<a id="compatibility-coverage-and-host-verification"></a>[Compatibility, coverage and host verification](done/benchmark-signal-closeouts-through-v9.0.1.md#compatibility-coverage-and-host-verification)

<a id="isolation-pass--2026-11-19"></a>[Isolation pass — 2026-11-19](done/benchmark-signal-closeouts-through-v9.0.1.md#isolation-pass--2026-11-19)

<a id="existing-evidence"></a>

## Baseline Commands

From the solution root, build with published dependencies:

```powershell
dotnet build tests/SwiftCollections.Benchmarks/SwiftCollections.Benchmarks.csproj -c Release -f net10.0 -p:UseLocalLsfStack=false -p:DisableTransitiveProjectReferences=false
```

List selections and inspect a focused set of cases before running it:

```powershell
dotnet tests/SwiftCollections.Benchmarks/bin/Release/net10.0/SwiftCollections.Benchmarks.dll list
dotnet tests/SwiftCollections.Benchmarks/bin/Release/net10.0/SwiftCollections.Benchmarks.dll dictionary-parity --list flat
dotnet tests/SwiftCollections.Benchmarks/bin/Release/net10.0/SwiftCollections.Benchmarks.dll ticket-map-overhead --list flat
```

For example, smoke the explicit retained-reference cleanup cases:

```powershell
dotnet tests/SwiftCollections.Benchmarks/bin/Release/net10.0/SwiftCollections.Benchmarks.dll retained-reference-clear --filter '*ExplicitFullStorageClear*' -j Short
```

For coordinated unreleased sources, follow
[CONTRIBUTING.md](../../CONTRIBUTING.md#set-up-build-and-test), carry
`UseLocalLsfStack=true` into child builds through the environment, and pass
`-p:DisableTransitiveProjectReferences=true` globally. Record the selected mode
and inspect the dependencies actually loaded by the benchmark child. Validate
ReleaseLean separately when the affected workload or package variant needs it.

## Entry Template

```markdown
### SC-Benchmark-NNN - Concise workload or evidence concern

- **Discovered / status / priority:** Date, current status, and impact
- **Owner:** Runtime source, benchmark fixture, and downstream consumer if relevant
- **Revisions / environment:** Source and dependency revisions, mode, profile, SDK/runtime, host
- **Workload / command:** Exact case, inputs, count/capacity, timed lifecycle, and command
- **Evidence:** Baseline/current values and units, allocation, complete child/launch counts
- **Correctness control:** Equivalent results and the independent behavior check
- **Interpretation / limits:** What the evidence establishes and what remains unknown
- **Next experiment:** The smallest discriminating measurement or inspection
- **Closure / revisit:** Verified outcome and the condition that would reopen it
```
