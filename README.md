# SwiftCollections

![SwiftCollections icon](https://raw.githubusercontent.com/mrdav30/SwiftCollections/main/icon.png)

[![Build](https://github.com/mrdav30/SwiftCollections/actions/workflows/build-and-test.yml/badge.svg)](https://github.com/mrdav30/SwiftCollections/actions/workflows/build-and-test.yml)
[![Coverage](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fmrdav30.github.io%2FSwiftCollections%2Fcoverage%2FSummary.json&query=%24.summary.branchcoverage&suffix=%25&label=coverage&color=brightgreen)](https://mrdav30.github.io/SwiftCollections/coverage/)
[![NuGet](https://img.shields.io/nuget/v/SwiftCollections.svg)](https://www.nuget.org/packages/SwiftCollections)
[![License](https://img.shields.io/github/license/mrdav30/SwiftCollections.svg)](https://github.com/mrdav30/SwiftCollections/blob/main/LICENSE)
[![API](https://img.shields.io/badge/docs-API-f4511e)](https://mrdav30.github.io/SwiftCollections/)
[![Discord](https://img.shields.io/badge/discord-join%20community-5865F2?logo=discord&logoColor=white)](https://discord.gg/mhwK2QFNBA)

SwiftCollections is an engine-agnostic .NET library for games, simulations, and
tools that need control over storage, identity, and allocation. Use dense and
sparse collections for packed iteration, generation-checked tickets for live
objects, and pools to reuse storage across updates. Query 2D and 3D worlds with
BVHs, spatial hashes, quadtrees, and octrees using caller-owned result buffers.

## Install

**Core collections and System.Numerics queries**

- Standard  
  `dotnet add package SwiftCollections`
- Lean  
  `dotnet add package SwiftCollections.Lean`

**Fixed-point spatial queries**

- Standard  
  `dotnet add package SwiftCollections.FixedMathSharp`
- Lean  
  `dotnet add package SwiftCollections.FixedMathSharp.Lean`

Choose one profile per application. Standard includes MemoryPack. Lean keeps
JSON and explicit state support without the MemoryPack runtime. The fixed-point
companion brings in the matching core and FixedMathSharp packages. Both profiles
target .NET Standard 2.1 and .NET 10.

## Learn more

- [Getting started](https://mrdav30.github.io/SwiftCollections/guides/getting-started.html)
- [Guides](https://mrdav30.github.io/SwiftCollections/guides/OVERVIEW.html)
- [Core API reference](https://mrdav30.github.io/SwiftCollections/api/SwiftCollections.html)
- [Spatial query API reference](https://mrdav30.github.io/SwiftCollections/api/SwiftCollections.Query.html)
- [Migration guide](docs/MIGRATION.md)
- [SwiftCollections for Unity](https://github.com/mrdav30/SwiftCollections-Unity)
- [Contributing](CONTRIBUTING.md)
