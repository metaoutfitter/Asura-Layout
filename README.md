# Asura.Layout

A high-performance C# port of [Facebook Yoga](https://github.com/facebook/yoga) v3.2.1 — a cross-platform flexbox and CSS Grid layout engine.

Built for game engine UI frameworks with first-class support for LLM chat interfaces, streaming text reflow, and low-GC operation.

## Features

- **Full CSS Flexbox** — flex-direction, flex-wrap, flex-grow/shrink/basis, justify-content, align-items/self/content, gap, min/max dimensions, aspect-ratio, box-sizing, overflow
- **CSS Grid** — grid-template-rows/columns, grid-row/column placement, track sizing (fixed, fractional, auto)
- **100% Yoga parity** — 702 tests passing from Yoga's official test suite (46 skipped matching upstream)
- **Object pooling** — nodes are recycled via `NodePool`/`NodeArena`, reducing GC pressure
- **Zero-allocation relayout** — incremental layout after dirtying a single node allocates 0 bytes
- **Sub-microsecond relayout** — cache-based dirty tracking skips unchanged subtrees
- **.NET 8 LTS** — targets `net8.0`, compatible with .NET 9/10+

## Quick Start

```csharp
using Asura.Layout;
using Asura.Layout.Core.Enums;

using var config = new AsuraConfig();
var root = AsuraNode.Create(config);
root.FlexDirection = FlexDirection.Column;
root.Width = 400;
root.Height = 600;
root.Padding = Edges.All(16);

// Chat message list
var messageList = AsuraNode.Create(config);
messageList.FlexGrow = 1;
messageList.FlexDirection = FlexDirection.Column;
messageList.Gap = 8;
messageList.Overflow = Overflow.Scroll;
root.Add(messageList);

// Chat bubble
var bubble = AsuraNode.Create(config);
bubble.MaxWidth = LayoutValue.Percent(80);
bubble.AlignSelf = Align.FlexEnd;  // user message → right-aligned
bubble.SetMeasureFunc((node, w, wMode, h, hMode) =>
    new AsuraSize(MathF.Min(w, 250), 40));
messageList.Add(bubble);

// Input bar
var inputBar = AsuraNode.Create(config);
inputBar.Height = 50;
root.Add(inputBar);

// Calculate layout
root.CalculateLayout();

// Read results
var bubbleLayout = bubble.Layout;
Console.WriteLine($"Bubble: ({bubbleLayout.Left}, {bubbleLayout.Top}) {bubbleLayout.Width}x{bubbleLayout.Height}");

root.Dispose();
```

## API Reference

### AsuraNode

The main layout node. Create via `AsuraNode.Create(config)`.

**Style properties** (set input, read before layout):

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| `FlexDirection` | `FlexDirection` | `Column` | Main axis direction |
| `JustifyContent` | `Justify` | `FlexStart` | Main axis alignment |
| `AlignItems` | `Align` | `Stretch` | Cross axis alignment (children) |
| `AlignSelf` | `Align` | `Auto` | Cross axis alignment (self) |
| `AlignContent` | `Align` | `FlexStart` | Multi-line cross axis alignment |
| `FlexWrap` | `Wrap` | `NoWrap` | Line wrapping |
| `FlexGrow` | `float` | `0` | Grow factor |
| `FlexShrink` | `float` | `0` | Shrink factor |
| `FlexBasis` | `LayoutValue` | `Auto` | Base size before grow/shrink |
| `Width` / `Height` | `LayoutValue` | `Auto` | Dimensions |
| `MinWidth` / `MinHeight` | `LayoutValue` | `Undefined` | Minimum dimensions |
| `MaxWidth` / `MaxHeight` | `LayoutValue` | `Undefined` | Maximum dimensions |
| `Margin` | `Edges` | `0` | Outer spacing |
| `Padding` | `Edges` | `0` | Inner spacing |
| `Border` | `Edges` | `0` | Border widths |
| `Position` | `Edges` | `Undefined` | Inset positioning |
| `Gap` / `RowGap` / `ColumnGap` | `float` | `0` | Spacing between children |
| `Overflow` | `Overflow` | `Visible` | Overflow behavior |
| `Display` | `Display` | `Flex` | Display type (Flex/Grid/None/Contents) |
| `PositionType` | `PositionType` | `Relative` | Relative/Absolute/Static |
| `Direction` | `Direction` | `Inherit` | Text direction (LTR/RTL) |
| `BoxSizing` | `BoxSizing` | `BorderBox` | Box model |
| `AspectRatio` | `float` | `NaN` | Width/height ratio |

**LayoutValue** — used for dimension and edge properties:

```csharp
node.Width = 100;                    // points (implicit from float)
node.Width = LayoutValue.Percent(50); // percentage
node.Width = LayoutValue.Auto;        // auto
```

**Edges** — used for margin, padding, border, position:

```csharp
node.Padding = Edges.All(16);
node.Margin = Edges.Symmetric(horizontal: 20, vertical: 10);
node.Margin = Edges.Create(left: 10, top: 20);

// For per-edge control with logical edges (Start/End for RTL support):
node.Internal.Style.SetMargin(Edge.Start, StyleLength.Points(10));
```

**Tree operations:**

```csharp
root.Add(child);                // append child
root.Insert(0, child);          // insert at index
root.Remove(child);             // remove child
var child = root[0];            // access by index
int count = root.ChildCount;    // child count
```

**Measure functions** — for leaf nodes with custom content (text, images):

```csharp
node.SetMeasureFunc((node, width, widthMode, height, heightMode) =>
{
    // Measure your content given the constraints
    var textSize = MeasureText(text, width);
    return new AsuraSize(textSize.Width, textSize.Height);
});
```

**Layout:**

```csharp
root.CalculateLayout();                                    // default: auto size, LTR
root.CalculateLayout(400, 600);                            // constrained size
root.CalculateLayout(400, 600, Direction.RTL);             // RTL direction

var result = node.Layout;
float x = result.Left;
float y = result.Top;
float w = result.Width;
float h = result.Height;
```

**Incremental relayout** — change a property and recalculate:

```csharp
// Only the dirty subtree is recalculated
node.Height = 60;
root.CalculateLayout();  // fast — skips unchanged nodes
```

**Cleanup:**

```csharp
root.Dispose();  // recursively disposes children, returns nodes to pool
```

### AsuraConfig

Global configuration shared across nodes.

```csharp
using var config = new AsuraConfig();
config.PointScaleFactor = 2f;       // pixel grid rounding (default: 1)
config.UseWebDefaults = true;       // use web CSS defaults
```

## Performance

### Optimizations

Asura.Layout is tuned for game engine use where consistent frame times and low GC pressure matter:

**Layout caching** — each node caches its last layout result. When `CalculateLayout()` is called again, unchanged subtrees are skipped entirely. A single dirty node in a 100-node tree relayouts in **0.14 µs** with **zero heap allocations**. This is critical for streaming LLM text where only the active message changes each frame.

**Object pooling** — `AsuraNode` instances are recycled through an internal `NodePool` (backed by `ConcurrentBag<Node>`). When you call `Dispose()`, nodes return to the pool instead of becoming garbage. The next `AsuraNode.Create()` reuses them. Share an `AsuraConfig` across create/dispose cycles to benefit from pooling (~17% allocation reduction).

**Lazy initialization** — children lists, grid track lists, and other collections are only allocated when first used. Leaf nodes (the majority in most UIs) avoid ~432 bytes of unnecessary heap allocations.

**Inline storage** — `CachedMeasurement[8]` uses `[InlineArray]` instead of a heap array. `processedDimensions` uses two fields instead of an array. Style values use 16-bit packed handles with inline small-integer storage.

**AggressiveInlining** — hot-path methods called millions of times during layout (`IsRow`, `IsDefined`, `Unwrap`, `FlexStartEdge`, `InexactEquals`) are marked `[MethodImpl(AggressiveInlining)]` to eliminate call overhead.

**FlexLine list pooling** — the `List<Node>` used to collect children per flex line is rented from a pool and returned after use, avoiding transient list allocations during layout.

**Measure function caching** — the internal delegate wrapper for measure functions is created once and reused, avoiding closure allocations on every layout pass.

### Benchmarks

Benchmarks on .NET 8, Release build:

### Throughput

| Scenario | Time | Ops/sec |
|----------|------|---------|
| 100-node flat list | 211 µs | 4,750 |
| 1,000-node flat list | 1.7 ms | 573 |
| 5,000-node flat list | 12 ms | 84 |
| 50-level deep tree | 182 µs | 5,496 |
| Chat UI (200 messages) | 494 µs | 2,027 |
| **Relayout (dirty 1 of 100)** | **0.14 µs** | **7M** |

### GC Pressure

| Scenario | Bytes/layout |
|----------|-------------|
| 100-node flat list | 240 KB |
| Chat UI (50 messages) | 134 KB |
| **Relayout (dirty 1 of 100)** | **0 bytes** |

### Object Pool

Reusing an `AsuraConfig` across create/dispose cycles reduces per-node allocations by ~17% compared to fresh allocation, as nodes are recycled from the internal pool.

### Comparison with Yoga C++ (v3.2.1)

Using Yoga's official benchmark suite (`YGBenchmark.c`), compiled with `clang++ -O2`, run on the same machine:

| Benchmark | Yoga C++ | Asura.Layout C# | Ratio |
|-----------|----------|-----------------|-------|
| Stack with flex (10 nodes) | 0.012 ms | 0.093 ms | ~8x |
| Align stretch (10 nodes) | 0.011 ms | 0.079 ms | ~7x |
| Nested flex (110 nodes) | 0.218 ms | 0.383 ms | ~1.8x |
| Huge nested (11,110 nodes) | 13.3 ms | 41.8 ms | ~3x |

**Why the gap exists:**

- **Memory layout** — C++ stores `Node`, `Style`, and `LayoutResults` as one contiguous block in memory. C# uses separate heap-allocated class instances with pointer indirection between them, causing CPU cache misses when traversing node properties.
- **Allocation overhead** — C++ `YGNodeNew()` is a single `malloc`. C# `AsuraNode.Create()` involves multiple GC-tracked heap objects (Node + Style + LayoutResults + wrapper), each with a 16-byte object header.
- **Small-tree penalty** — The 8x gap on 10-node trees is dominated by allocation cost, not layout computation. As trees grow larger, the algorithm cost dominates and the gap narrows to ~3x, which is typical for C# vs C++ compute-equivalent ports.

**Why it doesn't matter for games:**

The absolute times are what matter for frame budgets. A 200-message chat UI layouts in 0.5 ms — 3% of a 16 ms frame at 60fps. Incremental relayout (the common case for streaming LLM text) is 0.14 µs with zero allocations. The managed language overhead is invisible at game-relevant workloads.

To reproduce:
```bash
# C# benchmark
dotnet run --project bench -c Release

# C++ benchmark (requires clang++)
cd yoga-upstream
clang++ -std=c++20 -O2 -I. -o yogabench.exe benchmark/YGBenchHires.cpp yoga/**/*.cpp yoga/*.cpp
./yogabench.exe
```

## Project Structure

```
src/
  Asura.Layout.Core/          # Internal engine (mirrors Yoga C++ 1:1)
    Algorithm/                 # Layout algorithm (CalculateLayout, FlexLine, etc.)
    Config/                    # Configuration
    Debug/                     # Debug assertions, logging, node printing
    Enums/                     # All layout enums
    Event/                     # Layout event hooks
    Memory/                    # NodePool, NodeArena
    Node/                      # Node, LayoutResults, CachedMeasurement
    Numeric/                   # FloatOptional, Comparison
    Style/                     # Style, StyleLength, StyleValuePool, GridTrack
  Asura.Layout/                # Public API
    AsuraNode.cs               # Main public node type
    AsuraConfig.cs             # Configuration wrapper
    LayoutValue.cs             # Points/Percent/Auto value type
    LayoutResult.cs            # Computed layout result
    Edges.cs                   # Edge values for margin/padding/border
    Delegates.cs               # MeasureFunction, BaselineFunction, AsuraSize
tests/
  Asura.Layout.Tests/
    Generated/                 # 526 tests auto-generated from Yoga's C++ suite
    Manual/                    # Hand-written unit tests
  Asura.Layout.GameTests/      # Game engine scenarios (chat, streaming, benchmarks)
tools/
  GenTests/                    # C++ to C# test translator
bench/                         # Performance benchmarks
```

## Architecture

Two-layer design for maintainability:

- **Asura.Layout.Core** — internal engine that mirrors Yoga's C++ file-by-file. All types are `internal`. This makes it easy to track upstream Yoga changes: diff the C++ and apply to C#.
- **Asura.Layout** — public API with idiomatic C# (properties, implicit conversions, `IDisposable`). Consumers never touch Core directly.

## Testing

```bash
# Run all tests
dotnet test Asura.Layout.sln

# Run only hand-written tests
dotnet test tests/Asura.Layout.Tests --filter "FullyQualifiedName!~Generated"

# Run only generated Yoga compatibility tests
dotnet test tests/Asura.Layout.Tests --filter "FullyQualifiedName~Generated"

# Run game-specific tests
dotnet test tests/Asura.Layout.GameTests

# Run benchmarks
dotnet run --project bench -c Release
```

### Regenerating tests from Yoga upstream

```bash
git clone --depth 1 https://github.com/facebook/yoga.git yoga-upstream
dotnet run --project tools/GenTests -- yoga-upstream/tests/generated tests/Asura.Layout.Tests/Generated
```

## Yoga Compatibility

Ported from [Yoga v3.2.1](https://github.com/facebook/yoga/releases/tag/v3.2.1) (December 2024).

- **702 / 748 tests passing** (100% of non-skipped tests)
- **46 tests skipped** — these are also skipped in Yoga's own C++ suite (`GTEST_SKIP`), testing features Yoga hasn't finalized (intrinsic sizing keywords, some edge cases)
- The internal engine mirrors Yoga's C++ structure for easy upstream tracking

## License

MIT — same as Facebook Yoga.
