# Benchmark Signal Hardening Backlog

Track measured performance, allocation, scaling, and benchmark reliability in
SwiftCollections and its FixedMathSharp companion. Report correctness defects in
the [issue tracker](issue-tracker.md).

## Intake Rules

- Assign the next unused `SC-Benchmark-NNN` ID. Next is `SC-Benchmark-011`.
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

None.

## Resolved Signals

<a id="closed-signals"></a>

Measurements apply to the recorded workloads and revisions.

| Signal                                                                                                                                                                        | Closed     | Outcome and reopening                                                                                                                                              | Evidence                                                                                                                                       |
| ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------------ | ---------------------------------------------------------------------------------------------------------------------------------------------- |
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
