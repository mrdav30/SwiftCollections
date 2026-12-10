---
title: SwiftCollections
description: API reference and guides for specialized, low-allocation .NET collections and spatial query structures.
---

<div class="sc-hero">
  <p class="sc-kicker">SPECIALIZED COLLECTIONS FOR .NET HOT PATHS</p>
  <h1>Put your data where the work is.</h1>
  <p>SwiftCollections gives simulations, games, spatial systems, and
  allocation-sensitive tools tighter control over storage, dense iteration,
  handles, pooling, and broad-phase queries.</p>
  <div class="sc-actions">
    <a href="xref:SwiftCollections">Browse the API</a>
    <a href="guides/OVERVIEW.md">Choose a collection</a>
  </div>
</div>

## Start with the workload

<div class="sc-card-grid">
  <div class="sc-card">
    <h3><a href="xref:SwiftCollections.SwiftSparseSet">Compact integer IDs</a></h3>
    <p>Use sparse sets and maps for constant-time lookup plus dense iteration
    when your system already owns small non-negative IDs.</p>
  </div>
  <div class="sc-card">
    <h3><a href="xref:SwiftCollections.SwiftTicketMap`1">Stable handles</a></h3>
    <p>Use slot maps for reusable slots, or ticket maps when stale
    references must stop resolving after a slot is reused.</p>
  </div>
  <div class="sc-card">
    <h3><a href="xref:SwiftCollections.Query.SwiftBVH`1">Spatial queries</a></h3>
    <p>Choose BVH, spatial hash, or octree structures for broad-phase searches
    over floating-point or FixedMathSharp-backed bounds.</p>
  </div>
</div>

## Pick a package family

All four packages target .NET Standard 2.1 and .NET 10. Choose Standard for
MemoryPack support or Lean for JSON and explicit state without the MemoryPack
runtime. Match the companion to your core profile.

<div class="sc-package-table">

| Packages                                                                                                                                                                                                                        | Use them for                                                     |
| ------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ---------------------------------------------------------------- |
| [SwiftCollections](https://www.nuget.org/packages/SwiftCollections)<br>[SwiftCollections<wbr>.Lean](https://www.nuget.org/packages/SwiftCollections.Lean)                                                                       | Core collections, pooling, and `System.Numerics` spatial queries |
| [SwiftCollections<wbr>.FixedMathSharp](https://www.nuget.org/packages/SwiftCollections.FixedMathSharp)<br>[SwiftCollections<wbr>.FixedMathSharp<wbr>.Lean](https://www.nuget.org/packages/SwiftCollections.FixedMathSharp.Lean) | Deterministic fixed-point spatial queries                        |

</div>

For Unity authoring adapters, `Bounds` conversion, pooling, and samples, see
[SwiftCollections-Unity](https://github.com/mrdav30/SwiftCollections-Unity).

## Join the community

Ask questions, share what you’re building, and talk with other LSF developers.

<div class="sc-actions mb-4">
  <a href="https://discord.gg/mhwK2QFNBA"><i class="bi bi-discord me-2" aria-hidden="true"></i>Join us on Discord</a>
</div>

## Guides

- [Get started](guides/getting-started.md) with packages and a first container.
- [Choose collections and clearing policies](guides/collections.md) for the
  ownership model.
- [Query spatial bounds](guides/spatial-queries.md), including fixed-point
  volumes.
- [Manage rentals and notifications](guides/pools-and-observables.md) at host
  boundaries.
- [Serialize state and configure diagnostics](guides/serialization-and-diagnostics.md).

## Part of the LSF ecosystem

SwiftCollections provides specialized collections and spatial indexes for
libraries, games, simulations, and tools throughout the Lockstep Simulation
Framework ecosystem:

- [Chronicler](https://github.com/mrdav30/Chronicler)
- [FixedMathSharp](https://github.com/mrdav30/FixedMathSharp)
- [GridForge](https://github.com/mrdav30/GridForge)
- [Gravitas](https://github.com/mrdav30/Gravitas)
- [Trailblazer](https://github.com/mrdav30/Trailblazer)

## Resources

- [Library overview and container guide](guides/OVERVIEW.md)
- [Source, issues, and releases](https://github.com/mrdav30/SwiftCollections)
- [Unity packages](https://github.com/mrdav30/SwiftCollections-Unity)
- [Test coverage](https://mrdav30.github.io/SwiftCollections/coverage/)

The API reference is generated from the source XML documentation. The overview
explains tradeoffs, ID density constraints, serialization state, spatial query
semantics, and the development workflow.
