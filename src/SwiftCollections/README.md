# SwiftCollections

SwiftCollections provides specialized collections for .NET games, simulations,
and tools. Use packed and sparse storage for agent data, generation-checked
tickets for object identity, and pools when you need to reuse storage. The core
also provides 2D and 3D spatial indexes for System.Numerics.

## Install

**Standard**

```bash
dotnet add package SwiftCollections
```

**Lean**

```bash
dotnet add package SwiftCollections.Lean
```

Choose one profile. Standard includes MemoryPack. Lean keeps JSON and explicit
state support without the MemoryPack runtime. Both target .NET Standard 2.1 and
.NET 10. For deterministic fixed-point queries, use the matching FixedMathSharp
companion from the
[spatial queries guide](https://mrdav30.github.io/SwiftCollections/guides/spatial-queries.html).

## Learn more

- [Getting started](https://mrdav30.github.io/SwiftCollections/guides/getting-started.html)
- [Choose a collection](https://mrdav30.github.io/SwiftCollections/guides/collections.html)
- [API reference](https://mrdav30.github.io/SwiftCollections/api/SwiftCollections.html)
- [Migration guide](https://github.com/mrdav30/SwiftCollections/blob/main/docs/MIGRATION.md)
