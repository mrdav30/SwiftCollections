# SwiftCollections for FixedMathSharp

Add deterministic fixed-point spatial queries to .NET games and simulations that
use FixedMathSharp. The companion provides 2D and 3D bounds, BVHs, spatial
hashes, quadtrees, and octrees for fixed-point coordinates.

## Install

**Standard**

```bash
dotnet add package SwiftCollections.FixedMathSharp
```

**Lean**

```bash
dotnet add package SwiftCollections.FixedMathSharp.Lean
```

NuGet brings in the matching SwiftCollections core and FixedMathSharp packages.
Choose one profile across all three packages. Lean keeps the query APIs without
the MemoryPack runtime. Both profiles target .NET Standard 2.1 and .NET 10.

## Learn more

- [Spatial queries guide](https://mrdav30.github.io/SwiftCollections/guides/spatial-queries.html)
- [Spatial query API reference](https://mrdav30.github.io/SwiftCollections/api/SwiftCollections.Query.html)
- [Migration guide](https://github.com/mrdav30/SwiftCollections/blob/main/docs/MIGRATION.md)
