# Cyclomatic Complexity Exception Register

Record methods above cyclomatic complexity 10 when keeping the decisions
together makes an invariant easier to audit or preserves measured hot-path,
allocation, or deterministic behavior. Typical cases include probe state
machines, fixed-shape partitioning, and bounded persistence validation. Prefer
splitting responsibilities when the result makes the contract clearer.

## Policy

- Count control-flow decisions, including loops, catches, short-circuit
  conditions, and conditional expressions.
- Require exact 100% reported lines, branches, and executable methods in both
  runtime assemblies in Release and ReleaseLean. Verify raw Cobertura data with
  the [coverage gate](../CONTRIBUTING.md#check-coverage).
- A CRAP score above 30 requires immediate test hardening or refactoring. Apply
  that risk threshold to all methods, including methods below the complexity
  review threshold.
- Revisit an entry when its behavior or coverage changes or its specific trigger
  occurs. Rerun coverage and CRAP analysis after editing a registered method.
  Remove the entry when complexity falls to 10 or below.

## Exception Register

### Collection operations and spatial partitioning

- **`SwiftDictionary<TKey, TValue>.InsertIfNotExist(TKey, TValue)` (26).**
  Dictionary insert mirrors the hash-set probe invariant while also storing
  key/value payloads. The branch count comes from collision, tombstone, resize,
  and comparer-escalation paths. Revisit if hash probing is centralized with no
  delegate cost, or collision behavior changes.

- **`SwiftHashSet<T>.InsertIfNotExists(T)` (26).** Core quadratic-probing insert
  path with tombstone reuse, resize retry, and randomized-comparer escalation.
  Keeping the probe state local preserves the hot O(1)-expected path. Revisit if
  collision fixtures cover the randomized-comparer branch, insertion policy
  changes, or a benchmarked helper split is neutral.

- **`SwiftDictionary<TKey, TValue>.Remove(TKey)` (18).** Type-aware null
  rejection avoids Debug value-key boxing. The hot tombstone-removal path
  follows the same quadratic probe sequence as lookup and insertion; keeping
  delete, count, and last-index updates together makes the invariant auditable.
  Revisit if null-key or deletion semantics change, tombstone cleanup is
  introduced, or probing is safely shared.

- **`SwiftSlotMap<T>.IndexOf(T)` (18).** Sparse slot-map lookup scans allocated
  slots directly and avoids iterator allocation or dense side structures.
  Revisit if the slot map gains a dense live-index view, or branch coverage
  reveals a reachable equality edge case.

- **`SwiftDictionary<TKey, TValue>.FindEntry(TKey)` (16).** Type-aware null
  rejection avoids Debug value-key boxing. Direct dictionary lookup keeps hash,
  tombstone, and quadratic-probe state in a compact hot path. Revisit if
  null-key behavior changes, or probing is unified with insert/remove without
  measurable overhead.

- **`SwiftHashSet<T>.FindEntry(T)` (16).** Type-aware null rejection avoids
  Debug value-key boxing. The hot lookup path terminates on match, live miss,
  tombstone continuation, or full probe exhaustion; splitting would obscure
  probe termination rules. Revisit if null-key behavior changes, additional
  collision tests expose uncovered reachable branches, or lookup probing is
  centralized.

- **`SwiftHashSet<T>.Remove(T)` (14).** Hot tombstone-removal path keeps match
  detection, tombstone marking, and count/last-index updates together. Revisit
  if tombstone cleanup changes or probing is safely shared with dictionary
  removal.

- **`SwiftSparseMap<T>.TrimExcess()` (14).** Compacts sparse and dense storage
  while preserving key-to-dense-index invariants without allocating an
  intermediate map. Revisit if sparse/dense storage layout changes or trim logic
  is shared with resize.

- **`SwiftSparseMap<T>.set_State(SwiftSparseMapState<T>)` (14).** State restore
  validates sparse/dense shape and reconstructs indexing invariants. Keeping the
  validation sequence local makes malformed state handling clear. Revisit if
  state format changes or validation helpers become shared with another sparse
  type.

- **`BoundVolumeOctreePartitioner.CreateChildBounds(BoundVolume, int)` (12).**
  Fixed 3-axis octant bounds construction uses explicit component selection to
  avoid temporary arrays or delegates. Revisit if generated or shared octant
  code becomes available without allocations.

- **`BoundVolumeOctreePartitioner.TryGetContainingChildIndex(BoundVolume, BoundVolume, out int)`
  (12).** Axis-by-axis containment classification has clear early exits for
  bounds that straddle an octant plane. Revisit if additional bound shapes are
  added or a shared allocation-free axis classifier is introduced.

- **`FixedBoundVolumeOctreePartitioner.CreateChildBounds(FixedBoundVolume, int)`
  (12).** Fixed-point octant bounds construction mirrors the numerics path while
  preserving deterministic arithmetic and avoiding temporaries. Revisit if
  generated or shared octant code becomes available without allocations.

- **`FixedBoundVolumeOctreePartitioner.TryGetContainingChildIndex(FixedBoundVolume, FixedBoundVolume, out int)`
  (12).** Fixed-point axis classification is deterministic, explicit, and
  branchy by shape; extraction would not reduce the underlying decision count.
  Revisit if fixed and numerics partitioners gain a shared zero-allocation
  classifier.

- **`SwiftDictionary<TKey, TValue>.TrimExcess()` (12).** Rehashes live entries
  into a smaller power-of-two table while preserving quadratic-probe placement
  and adaptive resize state. Revisit if resize and trim can share a
  zero-overhead rehash helper.

- **`SwiftHashSet<T>.TrimExcess()` (12).** Rehashes live entries into a smaller
  power-of-two table while retaining quadratic-probe placement and adaptive
  resize state. Revisit if resize and trim can share a zero-overhead rehash
  helper.

### Comparer persistence boundaries

- **`SwiftComparerRegistry.ValidateReverseEquality<T>` (19).** Admit identical
  reverse descriptors or recognized equality-preserving Swift hash fallback
  pairs; reject contradictory custom/default policies before population. Revisit
  if reverse-map fallback or equality semantics change.

- **`SwiftComparerRegistry.RestoreBuiltInEquality<T>` (18).** Validate exact
  type, version and configuration length before reconstructing the fixed set of
  equality/hash policies without fresh entropy. Revisit if another built-in
  policy is supported or the frozen configuration schema changes.

- **`SwiftComparerRegistry.RestoreCustom<TComparer>` (15).** Ordering and
  equality share typed resolution, isolated factory input,
  singleton/configuration checks and weak binding publication. Callbacks stay
  outside the association lock. Revisit if weak-binding semantics change or a
  real consumer needs another comparer contract.

- **`SwiftComparerRegistry.DefaultOrdering<T>.IsEligible` (12).** Classify a
  declared default once, including nullable enums and comparable interfaces,
  without reflective generic activation. Revisit if default eligibility or
  supported AOT profiles change.

- **`SwiftComparerJsonMetadata.ReadId` (11).** Bound escaped/segmented text
  before allocation, then validate ASCII before materializing the identifier.
  Revisit if the alphabet/bounds change or a shared bounded decoder reduces
  work.

- **`SwiftComparerJsonMetadata.ReadNonEmptyConfiguration` (11).** Bound and
  decode nonempty configuration, enforcing exact base64 length and canonical
  unused bits before invoking an application factory. The separate empty path
  avoids reserving maximum scratch storage. Revisit if configuration limits or
  encoding change.

- **`SwiftComparerRegistry.TryCaptureBuiltInEquality<T>` (11).** Recognize
  canonical public instances and exact Swift algorithms, including contravariant
  object comparers, without private inspection or application Equals calls.
  Revisit if built-in algorithms or declared-type eligibility change.

- **`SwiftComparerRegistry.ValidateId` (11).** Validate the fixed ASCII
  identifier alphabet and length before registration; preserve argument-specific
  failures. Revisit if the wire alphabet or identifier bounds change.
