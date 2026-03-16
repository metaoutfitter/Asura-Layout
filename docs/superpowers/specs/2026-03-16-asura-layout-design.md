# Asura.Layout — C# Port of Facebook Yoga

## Overview

A line-by-line C# port of Facebook's Yoga layout engine (v3.2.1), targeting .NET 8 (LTS). The internal engine mirrors Yoga's C++ structure for easy upstream tracking. The public API is idiomatic C# with properties, implicit conversions, and fluent patterns.

**Use case:** Game engine UI framework with built-in LLM chat interface.

**Name:** `Asura.Layout` (Asura = demonic yoga practitioners in Hindu mythology)

## Architecture

### Solution Structure

```
Asura.Layout/
├── Asura.Layout.sln
├── src/
│   ├── Asura.Layout.Core/          # Internal engine (mirrors Yoga C++ 1:1)
│   │   ├── Algorithm/              # ← yoga/algorithm/
│   │   │   ├── CalculateLayout.cs
│   │   │   ├── AbsoluteLayout.cs
│   │   │   ├── Baseline.cs
│   │   │   ├── FlexLine.cs
│   │   │   ├── Cache.cs
│   │   │   ├── PixelGrid.cs
│   │   │   ├── FlexDirection.cs
│   │   │   ├── BoundAxis.cs
│   │   │   ├── SizingMode.cs
│   │   │   ├── TrailingPosition.cs
│   │   │   └── Align.cs
│   │   ├── Node/                   # ← yoga/node/
│   │   │   ├── Node.cs
│   │   │   ├── LayoutResults.cs
│   │   │   ├── LayoutableChildren.cs
│   │   │   └── CachedMeasurement.cs
│   │   ├── Style/                  # ← yoga/style/
│   │   │   ├── Style.cs
│   │   │   ├── StyleLength.cs
│   │   │   ├── StyleSizeLength.cs
│   │   │   ├── StyleValueHandle.cs
│   │   │   ├── StyleValuePool.cs
│   │   │   ├── SmallValueBuffer.cs
│   │   │   ├── GridLine.cs
│   │   │   └── GridTrack.cs
│   │   ├── Config/                 # ← yoga/config/
│   │   │   └── Config.cs
│   │   ├── Enums/                  # ← yoga/enums/ (all 21 enum files)
│   │   ├── Debug/                  # ← yoga/debug/
│   │   ├── Event/                  # ← yoga/event/
│   │   └── Memory/                 # Arena allocator, pooling
│   │       ├── NodeArena.cs
│   │       └── NodePool.cs
│   └── Asura.Layout/               # Public idiomatic C# API
│       ├── AsuraNode.cs
│       ├── AsuraConfig.cs
│       ├── LayoutValue.cs
│       ├── LayoutResult.cs
│       ├── Enums/
│       └── Extensions/
└── tests/
    ├── Asura.Layout.Tests/          # Ported generated tests
    │   ├── Generated/
    │   └── Manual/
    └── Asura.Layout.GameTests/      # Game-specific scenarios + benchmarks
```

### Project Relationships

- `Asura.Layout.Core` — all types `internal`, has `InternalsVisibleTo` for `Asura.Layout` and test projects
- `Asura.Layout` — references Core, exposes public API
- Test projects reference both

## C++ to C# Translation Rules

| C++ Pattern | C# Translation |
|---|---|
| `YGNodeRef` (opaque pointer) | `internal class Node` |
| `float` throughout | `float` (same) |
| `YGUndefined` / `NaN` sentinel | `float.NaN` |
| C++ `enum class` | C# `enum` |
| `std::vector<Node*> children` | `List<Node> children` (pooled) |
| Pointer arithmetic in algorithm | Index-based access |
| `union` in StyleValueHandle | `[StructLayout(Explicit)]` with overlapping fields |
| `CompactValue` bit-packing | Same bit-packing with `Unsafe.BitCast<>` |
| `#define` / `constexpr` | `const` / `static readonly` |
| C++ templates (rare) | Generic methods |
| `std::array<float, 4>` (edges) | `Edges` value type or `fixed float[4]` in struct |
| `YGFloatOptional` | `float.NaN` sentinel (not `float?` — avoids nullable overhead in hot paths) |
| File-scoped `static` functions (anonymous namespaces) | `file`-scoped types (`file static class`) or `private static` methods |
| Large struct parameters (`Style`) | Passed by `in` / `ref` to avoid copies |
| `uint32_t` ↔ `float` reinterpret (`CompactValue`) | `Unsafe.BitCast<uint, float>()` (.NET 8+) |
| Circular references (Node ↔ Config) | Same pattern — class references, no special handling needed in GC'd language |

## Error Handling

**Tree operation errors:**
- `Add(child)` on a node that already has a parent: automatically remove from previous parent (matches Yoga behavior)
- `SetMeasureFunc` on a node with children: throws `InvalidOperationException`
- `CalculateLayout` on a tree with cycles: not checked (same as Yoga — undefined behavior, caller's responsibility)

**Lifetime errors:**
- Double `Dispose()`: no-op (standard IDisposable pattern)
- Use-after-dispose: node fields are cleared on return to pool; accessing a disposed node returns zeroed/default values rather than throwing (avoids branch in hot path). `Debug.Assert` guards in DEBUG builds only.

**Exception policy:**
- Public API throws `InvalidOperationException` for misuse (measure func + children, etc.)
- Internal engine uses `Debug.Assert` — no exceptions in release builds
- No custom exception types

## Thread Safety

- `AsuraNode` and the layout algorithm are **not thread-safe**. A single layout tree must be accessed from one thread at a time.
- Separate layout trees (with separate `AsuraConfig` instances) can be used concurrently from different threads.
- `NodePool` uses `ConcurrentBag<Node>` internally — safe for multi-threaded rent/return (e.g., building trees on a worker thread, disposing on main thread).
- Callers must synchronize if reading layout results from a different thread than the one calling `CalculateLayout()`.

## Memory & Performance Strategy

**Object pooling with arena-style bulk return:**

- `Node` is a class (reference type) rented from `NodePool` — a simple `ConcurrentBag<Node>` object pool
- On return to pool, `Node.Clear()` resets all fields to defaults (style zeroed, children cleared, delegates nulled)
- `Style`, `LayoutResults`, `CachedMeasurement` are **structs** stored inline on `Node` — no extra heap allocations. `Style` is ~200 bytes; always passed by `in`/`ref`.
- Child lists (`List<Node>`) are also pooled via `ObjectPool<List<Node>>` to avoid list allocations
- `StyleValuePool` uses the same compact bit-packing as Yoga's C++ to minimize style memory
- `NodeArena` tracks all nodes created for a layout tree — `Dispose()` returns them all to `NodePool` in bulk
- Layout algorithm uses `stackalloc` for small temporary arrays (flex lines, etc.)

**Performance targets:**

- 1000+ node tree layout under 1ms
- Zero allocations during layout calculation (after initial tree setup)
- Minimal GC pressure from node churn (chat messages appearing/disappearing)

## Public API Design

### Key Types

| Type | Kind | Purpose |
|---|---|---|
| `AsuraNode` | class (IDisposable) | Main node — wraps internal Node, style properties, tree ops |
| `AsuraConfig` | class (IDisposable) | Wraps internal Config |
| `LayoutValue` | readonly struct | float implicit, plus .Percent(), .Auto, .Undefined |
| `LayoutResult` | readonly struct | Computed left/top/width/height/margin/border/padding |
| `Edges` | readonly struct | 9 edge types (left/top/right/bottom/start/end/horizontal/vertical/all) with .All(), .Symmetric() factories. Supports RTL via logical edges. |
| `MeasureFunc` | delegate | (AsuraNode, float, MeasureMode, float, MeasureMode) → Size |
| `BaselineFunc` | delegate | (AsuraNode, float, float) → float |

### Usage Example

```csharp
using var config = new AsuraConfig { PointScaleFactor = 2f };
var root = AsuraNode.Create(config);

root.FlexDirection = FlexDirection.Column;
root.Width = 400;
root.Height = LayoutValue.Percent(100);
root.Padding = Edges.All(16);

var messageList = AsuraNode.Create(config);
messageList.FlexGrow = 1;
messageList.FlexDirection = FlexDirection.Column;
messageList.Gap = 8;
messageList.Overflow = Overflow.Scroll;

var bubble = AsuraNode.Create(config);
bubble.Padding = Edges.Symmetric(horizontal: 12, vertical: 8);
bubble.MaxWidth = LayoutValue.Percent(80);
bubble.AlignSelf = Align.FlexEnd;
bubble.SetMeasureFunc((node, w, wMode, h, hMode) =>
    MeasureText("Hello!", w));
messageList.Add(bubble);

root.Add(messageList);
root.CalculateLayout();

var result = bubble.Layout;
// result.Left, result.Top, result.Width, result.Height

root.Dispose(); // Returns all nodes to pool
```

### API Conventions

- `AsuraNode.Add(child)` / `Remove(child)` / `Insert(index, child)` for tree ops
- Indexer `node[i]` to access children
- Implicit conversion from `float` to `LayoutValue` (write `node.Width = 400`)
- `Dispose()` on root recursively returns all nodes to the pool
- All enums in `Asura.Layout.Enums` namespace

## Layout Features

### Flexbox (Full Support)

All CSS Flexbox properties supported by Yoga v3.2.1:
- flex-direction, flex-wrap, flex-grow, flex-shrink, flex-basis
- justify-content, align-items, align-self, align-content
- width, height, min/max dimensions
- margin, padding, border
- position (relative, absolute), insets
- gap (row-gap, column-gap)
- aspect-ratio, overflow, display
- box-sizing

### CSS Grid (Full Support)

All CSS Grid properties supported by Yoga v3.2.1:
- grid-template-rows, grid-template-columns
- grid-row, grid-column (start/end)
- grid track sizing (fixed, fractional, auto)

## Testing Strategy

### Ported Generated Tests (~3000+ tests)

- Translate Yoga's `tests/generated/` C++ fixtures to xUnit tests
- Each test builds a node tree, calculates layout, asserts exact float values
- Organized by category: FlexTests, AlignTests, PaddingTests, GridTests, etc.

**Test generation approach:**
- Input: Yoga's generated C++ test files in `tests/generated/` (each file contains C functions that build node trees and assert layout values)
- Transformation: A C# script/tool (in `tools/GenTests/`) parses the C++ test functions and emits equivalent C# xUnit `[Fact]` methods. Maps `YGNodeStyleSet*` calls → `AsuraNode` property setters, `YGNodeCalculateLayout` → `node.CalculateLayout()`, and `YGNodeLayoutGet*` → `node.Layout.*` assertions.
- Output: C# test files in `tests/Asura.Layout.Tests/Generated/`, one file per Yoga source test file
- Re-run when upgrading to a new Yoga version to pick up new/changed tests

### Game-Specific Tests

- Chat message list layout (variable-height bubbles, max-width constraints)
- Streaming text reflow (measure func returns changing sizes)
- Scroll container children exceeding parent bounds
- Rapid node add/remove (pool recycling correctness)
- Large tree performance benchmarks (1000+ nodes under 1ms)

## Build & Packaging

- Target framework: `net8.0` (LTS — consumers on .NET 9/10+ can use it without issues)
- `AllowUnsafeBlocks`: enabled in `Asura.Layout.Core` (for `stackalloc`, `Unsafe.BitCast`, `fixed` buffers)
- Ships as a single NuGet package `Asura.Layout` — Core is ILMerged or included as a project reference (internals not visible to consumers)
- Native AOT compatible

## Event & Debug Systems

- **Event system** (`Event/`): Ported from Yoga's event hooks. Provides layout performance instrumentation callbacks (layout start/end, node visit count). Useful for profiling in the game engine.
- **Debug system** (`Debug/`): Ported from Yoga's debug module. Provides node-tree printing for diagnostics. Only active in DEBUG builds; compiled out in release.

## Source Yoga Version

- Yoga v3.2.1 (December 13, 2024)
- Source: https://github.com/facebook/yoga
- Core engine: ~18 .cpp files, ~45 .h files, ~8,000-12,000 lines of C/C++
- License: MIT
