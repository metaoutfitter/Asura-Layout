# Asura.Layout Implementation Plan

> **For agentic workers:** REQUIRED: Use superpowers:subagent-driven-development (if subagents available) or superpowers:executing-plans to implement this plan. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Port Facebook Yoga v3.2.1 layout engine to idiomatic C# as `Asura.Layout`, with arena-pooled memory for game engine use.

**Architecture:** Two-layer design — `Asura.Layout.Core` mirrors Yoga's C++ file-by-file (all internal), `Asura.Layout` wraps it with a clean public API using properties and implicit conversions. Object pooling via `ConcurrentBag<Node>` with arena-style bulk return.

**Tech Stack:** .NET 8 LTS, C# 12, xUnit, BenchmarkDotNet

**Spec:** `docs/superpowers/specs/2026-03-16-asura-layout-design.md`

---

## Chunk 1: Project Scaffolding, Enums, and Value Types

### Task 1: Solution and Project Scaffolding

**Files:**
- Create: `Asura.Layout.sln`
- Create: `src/Asura.Layout.Core/Asura.Layout.Core.csproj`
- Create: `src/Asura.Layout/Asura.Layout.csproj`
- Create: `tests/Asura.Layout.Tests/Asura.Layout.Tests.csproj`
- Create: `tests/Asura.Layout.GameTests/Asura.Layout.GameTests.csproj`

- [ ] **Step 1: Create solution and projects**

```bash
dotnet new sln -n Asura.Layout -o .
mkdir -p src/Asura.Layout.Core src/Asura.Layout tests/Asura.Layout.Tests tests/Asura.Layout.GameTests
dotnet new classlib -n Asura.Layout.Core -o src/Asura.Layout.Core -f net8.0
dotnet new classlib -n Asura.Layout -o src/Asura.Layout -f net8.0
dotnet new xunit -n Asura.Layout.Tests -o tests/Asura.Layout.Tests -f net8.0
dotnet new xunit -n Asura.Layout.GameTests -o tests/Asura.Layout.GameTests -f net8.0
dotnet sln add src/Asura.Layout.Core src/Asura.Layout tests/Asura.Layout.Tests tests/Asura.Layout.GameTests
```

- [ ] **Step 2: Configure project references and InternalsVisibleTo**

`src/Asura.Layout.Core/Asura.Layout.Core.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <LangVersion>12</LangVersion>
  </PropertyGroup>
  <ItemGroup>
    <InternalsVisibleTo Include="Asura.Layout" />
    <InternalsVisibleTo Include="Asura.Layout.Tests" />
    <InternalsVisibleTo Include="Asura.Layout.GameTests" />
  </ItemGroup>
</Project>
```

`src/Asura.Layout/Asura.Layout.csproj`:
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <LangVersion>12</LangVersion>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\Asura.Layout.Core\Asura.Layout.Core.csproj" />
  </ItemGroup>
</Project>
```

Test `.csproj` files (both test projects use this pattern):
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <LangVersion>12</LangVersion>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\Asura.Layout.Core\Asura.Layout.Core.csproj" />
    <ProjectReference Include="..\..\src\Asura.Layout\Asura.Layout.csproj" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.*" />
    <PackageReference Include="xunit" Version="2.*" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.*" />
  </ItemGroup>
</Project>
```

- [ ] **Step 3: Create .gitignore**

```
bin/
obj/
*.user
.vs/
yoga-upstream/
```

- [ ] **Step 4: Delete auto-generated Class1.cs files, create directory structure**

```bash
rm src/Asura.Layout.Core/Class1.cs src/Asura.Layout/Class1.cs
mkdir -p src/Asura.Layout.Core/{Algorithm,Node,Style,Config,Enums,Debug,Event,Memory,Numeric}
mkdir -p src/Asura.Layout/{Enums,Extensions}
mkdir -p tests/Asura.Layout.Tests/{Generated,Manual}
```

- [ ] **Step 5: Verify build**

```bash
dotnet build Asura.Layout.sln
```
Expected: Build succeeded.

- [ ] **Step 6: Commit**

```bash
git init && git add -A && git commit -m "chore: scaffold Asura.Layout solution structure"
```

---

### Task 2: Port All Enums

Port all 22 enums. Each C++ `enum class` becomes a C# `enum` in `Asura.Layout.Core.Enums`. Public-facing enums are re-exported from `Asura.Layout.Enums`.

**Files:**
- Create: `src/Asura.Layout.Core/Enums/Align.cs`
- Create: `src/Asura.Layout.Core/Enums/BoxSizing.cs`
- Create: `src/Asura.Layout.Core/Enums/Dimension.cs`
- Create: `src/Asura.Layout.Core/Enums/Direction.cs`
- Create: `src/Asura.Layout.Core/Enums/Display.cs`
- Create: `src/Asura.Layout.Core/Enums/Edge.cs`
- Create: `src/Asura.Layout.Core/Enums/Errata.cs`
- Create: `src/Asura.Layout.Core/Enums/ExperimentalFeature.cs`
- Create: `src/Asura.Layout.Core/Enums/FlexDirection.cs`
- Create: `src/Asura.Layout.Core/Enums/GridTrackType.cs`
- Create: `src/Asura.Layout.Core/Enums/Gutter.cs`
- Create: `src/Asura.Layout.Core/Enums/Justify.cs`
- Create: `src/Asura.Layout.Core/Enums/LogLevel.cs`
- Create: `src/Asura.Layout.Core/Enums/MeasureMode.cs`
- Create: `src/Asura.Layout.Core/Enums/NodeType.cs`
- Create: `src/Asura.Layout.Core/Enums/Overflow.cs`
- Create: `src/Asura.Layout.Core/Enums/PhysicalEdge.cs`
- Create: `src/Asura.Layout.Core/Enums/PositionType.cs`
- Create: `src/Asura.Layout.Core/Enums/SizingMode.cs`
- Create: `src/Asura.Layout.Core/Enums/Unit.cs`
- Create: `src/Asura.Layout.Core/Enums/Wrap.cs`
- Create: `src/Asura.Layout.Core/Enums/LayoutPassReason.cs`
- Create: `src/Asura.Layout/Enums/PublicEnums.cs` (re-exports for public API)
- Test: `tests/Asura.Layout.Tests/Manual/EnumTests.cs`

- [ ] **Step 1: Create all enum files**

Each enum mirrors the C++ definition exactly. Example for `Align.cs`:
```csharp
namespace Asura.Layout.Core.Enums;

internal enum Align
{
    Auto,
    FlexStart,
    Center,
    FlexEnd,
    Stretch,
    Baseline,
    SpaceBetween,
    SpaceAround,
    SpaceEvenly,
    Start,
    End,
}
```

Key enums with specific values:

`Edge.cs` (9 values): Left, Top, Right, Bottom, Start, End, Horizontal, Vertical, All

`Errata.cs` (flags):
```csharp
[Flags]
internal enum Errata
{
    None = 0,
    StretchFlexBasis = 1,
    AbsolutePositionWithoutInsetsExcludesPadding = 2,
    AbsolutePercentAgainstInnerSize = 4,
    All = int.MaxValue,
    Classic = StretchFlexBasis | AbsolutePositionWithoutInsetsExcludesPadding | AbsolutePercentAgainstInnerSize,
}
```

`Unit.cs` (7 values): Undefined, Point, Percent, Auto, MaxContent, FitContent, Stretch

`Display.cs` (4 values): Flex, None, Contents, Grid

`PhysicalEdge.cs` (4 values): Left, Top, Right, Bottom

`Dimension.cs` (2 values): Width, Height

`SizingMode.cs` (3 values): StretchFit, FitContent, MaxContent — maps to yoga's `SizingMode`

All other enums follow their C++ counterparts with sequential values starting at 0.

- [ ] **Step 2: Create public enum re-exports**

`src/Asura.Layout/Enums/PublicEnums.cs` — use `global using` or type-forwarding to expose enums consumers need: Align, Direction, Display, FlexDirection, Justify, Overflow, PositionType, Wrap, MeasureMode, Edge, BoxSizing, Gutter, GridTrackType, Unit.

- [ ] **Step 3: Write enum validation tests**

```csharp
public class EnumTests
{
    [Fact]
    public void Align_HasCorrectValueCount() =>
        Assert.Equal(11, Enum.GetValues<Align>().Length);

    [Fact]
    public void Edge_HasCorrectValues()
    {
        Assert.Equal(0, (int)Edge.Left);
        Assert.Equal(8, (int)Edge.All);
    }

    [Fact]
    public void Errata_SupportsFlags() =>
        Assert.Equal(Errata.StretchFlexBasis | Errata.AbsolutePositionWithoutInsetsExcludesPadding | Errata.AbsolutePercentAgainstInnerSize, Errata.Classic);
}
```

- [ ] **Step 4: Build and run tests**

```bash
dotnet test tests/Asura.Layout.Tests
```
Expected: All pass.

- [ ] **Step 5: Commit**

```bash
git add -A && git commit -m "feat: port all Yoga enums to Asura.Layout.Core"
```

---

### Task 3: Port Numeric Utilities (FloatOptional, Comparison)

Port `yoga/numeric/FloatOptional.h` and `yoga/numeric/Comparison.h`.

**Files:**
- Create: `src/Asura.Layout.Core/Numeric/FloatOptional.cs`
- Create: `src/Asura.Layout.Core/Numeric/Comparison.cs`
- Test: `tests/Asura.Layout.Tests/Manual/NumericTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class FloatOptionalTests
{
    [Fact]
    public void Default_IsUndefined()
    {
        var opt = new FloatOptional();
        Assert.True(opt.IsUndefined);
        Assert.False(opt.IsDefined);
    }

    [Fact]
    public void WithValue_IsDefined()
    {
        var opt = new FloatOptional(42f);
        Assert.True(opt.IsDefined);
        Assert.Equal(42f, opt.Unwrap());
    }

    [Fact]
    public void UnwrapOr_ReturnsDefaultWhenUndefined()
    {
        Assert.Equal(42f, new FloatOptional(42f).UnwrapOr(0f));
        Assert.Equal(99f, new FloatOptional().UnwrapOr(99f));
    }
}

public class ComparisonTests
{
    [Fact]
    public void InexactEquals_WithinEpsilon()
    {
        Assert.True(Comparison.InexactEquals(1.0f, 1.00001f));
        Assert.False(Comparison.InexactEquals(1.0f, 2.0f));
    }

    [Fact]
    public void IsUndefined_ForNaN() =>
        Assert.True(Comparison.IsUndefined(float.NaN));

    [Fact]
    public void MaxOrDefined_PicksDefined()
    {
        Assert.Equal(5f, Comparison.MaxOrDefined(float.NaN, 5f));
        Assert.Equal(10f, Comparison.MaxOrDefined(10f, 5f));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/Asura.Layout.Tests --filter "FloatOptional|Comparison"
```
Expected: FAIL — types don't exist.

- [ ] **Step 3: Implement FloatOptional**

```csharp
namespace Asura.Layout.Core.Numeric;

internal readonly struct FloatOptional : IEquatable<FloatOptional>
{
    private readonly float _value;

    public FloatOptional() => _value = float.NaN;
    public FloatOptional(float value) => _value = value;

    public bool IsUndefined => float.IsNaN(_value);
    public bool IsDefined => !float.IsNaN(_value);

    public float Unwrap() => _value;
    public float UnwrapOr(float defaultValue) => IsDefined ? _value : defaultValue;

    public bool Equals(FloatOptional other) =>
        (IsUndefined && other.IsUndefined) || _value == other._value;

    public override bool Equals(object? obj) => obj is FloatOptional other && Equals(other);
    public override int GetHashCode() => _value.GetHashCode();

    public static bool operator ==(FloatOptional left, FloatOptional right) => left.Equals(right);
    public static bool operator !=(FloatOptional left, FloatOptional right) => !left.Equals(right);
    public static bool operator >(FloatOptional left, FloatOptional right) =>
        left.IsDefined && right.IsDefined && left._value > right._value;
    public static bool operator <(FloatOptional left, FloatOptional right) =>
        left.IsDefined && right.IsDefined && left._value < right._value;
    public static bool operator >=(FloatOptional left, FloatOptional right) =>
        left.IsDefined && right.IsDefined && left._value >= right._value;
    public static bool operator <=(FloatOptional left, FloatOptional right) =>
        left.IsDefined && right.IsDefined && left._value <= right._value;

    public static implicit operator FloatOptional(float value) => new(value);
}
```

- [ ] **Step 4: Implement Comparison**

```csharp
namespace Asura.Layout.Core.Numeric;

internal static class Comparison
{
    private const float Epsilon = 0.0001f;

    public static bool IsUndefined(float value) => float.IsNaN(value);
    public static bool IsDefined(float value) => !float.IsNaN(value);

    public static bool InexactEquals(float a, float b)
    {
        if (IsDefined(a) && IsDefined(b))
            return MathF.Abs(a - b) < Epsilon;
        return IsUndefined(a) && IsUndefined(b);
    }

    public static float MaxOrDefined(float a, float b)
    {
        if (IsDefined(a) && IsDefined(b)) return MathF.Max(a, b);
        return IsDefined(a) ? a : b;
    }

    public static float MinOrDefined(float a, float b)
    {
        if (IsDefined(a) && IsDefined(b)) return MathF.Min(a, b);
        return IsDefined(a) ? a : b;
    }
}
```

- [ ] **Step 5: Run tests**

```bash
dotnet test tests/Asura.Layout.Tests --filter "FloatOptional|Comparison"
```
Expected: All pass.

- [ ] **Step 6: Commit**

```bash
git add -A && git commit -m "feat: port FloatOptional and Comparison numeric utilities"
```

---

### Task 4: Port Style Value Types (StyleValueHandle, StyleValuePool, SmallValueBuffer)

Port the compact value storage system from `yoga/style/`.

**Files:**
- Create: `src/Asura.Layout.Core/Style/StyleValueHandle.cs`
- Create: `src/Asura.Layout.Core/Style/SmallValueBuffer.cs`
- Create: `src/Asura.Layout.Core/Style/StyleValuePool.cs`
- Create: `src/Asura.Layout.Core/Style/StyleLength.cs`
- Create: `src/Asura.Layout.Core/Style/StyleSizeLength.cs`
- Test: `tests/Asura.Layout.Tests/Manual/StyleValueTests.cs`

- [ ] **Step 1: Write tests for StyleLength and StyleSizeLength**

```csharp
public class StyleLengthTests
{
    [Fact]
    public void Points_ResolvesToValue()
    {
        var length = StyleLength.Points(100f);
        var resolved = length.Resolve(200f);
        Assert.Equal(100f, resolved.Unwrap());
    }

    [Fact]
    public void Percent_ResolvesAgainstReference()
    {
        var length = StyleLength.Percent(50f);
        var resolved = length.Resolve(200f);
        Assert.Equal(100f, resolved.Unwrap());
    }

    [Fact]
    public void Auto_IsUndefinedOnResolve()
    {
        var length = StyleLength.Auto();
        Assert.True(length.Resolve(200f).IsUndefined);
    }

    [Fact]
    public void Undefined_IsUndefinedOnResolve()
    {
        var length = StyleLength.Undefined();
        Assert.True(length.Resolve(200f).IsUndefined);
    }
}

public class StyleValuePoolTests
{
    [Fact]
    public void StoreAndRetrieve_SmallInt()
    {
        var pool = new StyleValuePool();
        var handle = pool.Store(42f, Unit.Point);
        var length = pool.GetLength(handle);
        Assert.Equal(42f, length.Resolve(0).Unwrap());
    }

    [Fact]
    public void StoreAndRetrieve_LargeFloat()
    {
        var pool = new StyleValuePool();
        var handle = pool.Store(123.456f, Unit.Point);
        var length = pool.GetLength(handle);
        Assert.True(Comparison.InexactEquals(123.456f, length.Resolve(0).Unwrap()));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/Asura.Layout.Tests --filter "StyleLength|StyleValuePool"
```

- [ ] **Step 3: Implement StyleValueHandle**

16-bit packed handle mirroring C++: 3-bit type, 1-bit indexed flag, 12-bit payload.

```csharp
namespace Asura.Layout.Core.Style;

using System.Runtime.InteropServices;

[StructLayout(LayoutKind.Sequential, Size = 2)]
internal struct StyleValueHandle
{
    private ushort _data;

    // Bit layout: [type: 3 bits][indexed: 1 bit][value: 12 bits]
    private const int TypeBits = 3;
    private const int IndexedBits = 1;
    private const int ValueBits = 12;
    private const ushort TypeMask = (1 << TypeBits) - 1;
    private const ushort ValueMask = (1 << ValueBits) - 1;

    internal enum HandleType : byte
    {
        Undefined = 0,
        Point = 1,
        Percent = 2,
        Number = 3,
        Auto = 4,
        Keyword = 5,
    }

    public HandleType Type => (HandleType)(_data & TypeMask);
    public bool IsIndexed => ((_data >> TypeBits) & 1) != 0;
    public ushort Value => (ushort)((_data >> (TypeBits + IndexedBits)) & ValueMask);

    public static StyleValueHandle Undefined() => default;

    public static StyleValueHandle Auto()
    {
        var h = new StyleValueHandle();
        h._data = (ushort)HandleType.Auto;
        return h;
    }

    public static StyleValueHandle Pack(HandleType type, bool indexed, ushort value)
    {
        var h = new StyleValueHandle();
        h._data = (ushort)((ushort)type | ((indexed ? 1u : 0u) << TypeBits) | ((uint)value << (TypeBits + IndexedBits)));
        return h;
    }

    public bool IsUndefined => Type == HandleType.Undefined;
}
```

- [ ] **Step 4: Implement SmallValueBuffer**

Fixed inline buffer with heap overflow, mirroring C++ template.

```csharp
namespace Asura.Layout.Core.Style;

internal sealed class SmallValueBuffer
{
    private const int InlineCapacity = 4;
    private readonly uint[] _inline = new uint[InlineCapacity];
    private List<uint>? _overflow;
    private int _count;

    public int Count => _count;

    public ushort Push32(uint value)
    {
        var index = (ushort)_count;
        if (_count < InlineCapacity)
            _inline[_count] = value;
        else
        {
            _overflow ??= new List<uint>();
            _overflow.Add(value);
        }
        _count++;
        return index;
    }

    public uint Get32(ushort index) =>
        index < InlineCapacity ? _inline[index] : _overflow![index - InlineCapacity];

    public void Replace32(ushort index, uint value)
    {
        if (index < InlineCapacity)
            _inline[index] = value;
        else
            _overflow![index - InlineCapacity] = value;
    }
}
```

- [ ] **Step 5: Implement StyleValuePool**

```csharp
namespace Asura.Layout.Core.Style;

using System.Runtime.CompilerServices;
using Asura.Layout.Core.Enums;
using Asura.Layout.Core.Numeric;

internal sealed class StyleValuePool
{
    private readonly SmallValueBuffer _buffer = new();

    public StyleValueHandle Store(float value, Unit unit)
    {
        if (unit == Unit.Auto) return StyleValueHandle.Auto();
        if (unit == Unit.Undefined) return StyleValueHandle.Undefined();

        var handleType = unit switch
        {
            Unit.Point => StyleValueHandle.HandleType.Point,
            Unit.Percent => StyleValueHandle.HandleType.Percent,
            _ => StyleValueHandle.HandleType.Number,
        };

        // Try to pack small integers inline (0-4095)
        if (value >= 0 && value <= ValueMask && value == MathF.Truncate(value))
            return StyleValueHandle.Pack(handleType, indexed: false, (ushort)value);

        // Otherwise store in buffer
        var bits = Unsafe.BitCast<float, uint>(value);
        var index = _buffer.Push32(bits);
        return StyleValueHandle.Pack(handleType, indexed: true, index);
    }

    public StyleLength GetLength(StyleValueHandle handle) => handle.Type switch
    {
        StyleValueHandle.HandleType.Undefined => StyleLength.Undefined(),
        StyleValueHandle.HandleType.Auto => StyleLength.Auto(),
        StyleValueHandle.HandleType.Point => StyleLength.Points(ResolveFloat(handle)),
        StyleValueHandle.HandleType.Percent => StyleLength.Percent(ResolveFloat(handle)),
        _ => StyleLength.Undefined(),
    };

    public StyleSizeLength GetSize(StyleValueHandle handle) => handle.Type switch
    {
        StyleValueHandle.HandleType.Undefined => StyleSizeLength.Undefined(),
        StyleValueHandle.HandleType.Auto => StyleSizeLength.Auto(),
        StyleValueHandle.HandleType.Point => StyleSizeLength.Points(ResolveFloat(handle)),
        StyleValueHandle.HandleType.Percent => StyleSizeLength.Percent(ResolveFloat(handle)),
        StyleValueHandle.HandleType.Keyword => ResolveKeyword(handle),
        _ => StyleSizeLength.Undefined(),
    };

    public float GetNumber(StyleValueHandle handle) =>
        handle.IsUndefined ? float.NaN : ResolveFloat(handle);

    private float ResolveFloat(StyleValueHandle handle)
    {
        if (!handle.IsIndexed)
            return handle.Value;
        var bits = _buffer.Get32(handle.Value);
        return Unsafe.BitCast<uint, float>(bits);
    }

    private const ushort ValueMask = (1 << 12) - 1;

    private static StyleSizeLength ResolveKeyword(StyleValueHandle handle) => handle.Value switch
    {
        0 => StyleSizeLength.MaxContent(),
        1 => StyleSizeLength.FitContent(),
        2 => StyleSizeLength.Stretch(),
        _ => StyleSizeLength.Undefined(),
    };
}
```

- [ ] **Step 6: Implement StyleLength**

```csharp
namespace Asura.Layout.Core.Style;

using Asura.Layout.Core.Numeric;

internal readonly struct StyleLength
{
    private readonly float _value;
    private readonly StyleLengthUnit _unit;

    private enum StyleLengthUnit : byte { Undefined, Point, Percent, Auto }

    private StyleLength(float value, StyleLengthUnit unit) { _value = value; _unit = unit; }

    public static StyleLength Undefined() => new(float.NaN, StyleLengthUnit.Undefined);
    public static StyleLength Auto() => new(float.NaN, StyleLengthUnit.Auto);
    public static StyleLength Points(float value) => new(value, StyleLengthUnit.Point);
    public static StyleLength Percent(float value) => new(value, StyleLengthUnit.Percent);

    public bool IsAuto => _unit == StyleLengthUnit.Auto;
    public bool IsUndefined => _unit == StyleLengthUnit.Undefined;
    public bool IsDefined => _unit != StyleLengthUnit.Undefined;

    public FloatOptional Resolve(float referenceLength) => _unit switch
    {
        StyleLengthUnit.Point => new FloatOptional(_value),
        StyleLengthUnit.Percent => new FloatOptional(_value / 100f * referenceLength),
        _ => new FloatOptional(), // undefined
    };
}
```

- [ ] **Step 7: Implement StyleSizeLength**

Same as StyleLength but adds MaxContent, FitContent, Stretch keywords.

- [ ] **Step 8: Run tests**

```bash
dotnet test tests/Asura.Layout.Tests --filter "StyleLength|StyleValuePool"
```
Expected: All pass.

- [ ] **Step 9: Commit**

```bash
git add -A && git commit -m "feat: port style value types (StyleValueHandle, StyleValuePool, StyleLength)"
```

---

## Chunk 2: Config, Style, Node, and LayoutResults

### Task 5: Port Config

**Files:**
- Create: `src/Asura.Layout.Core/Config/Config.cs`
- Test: `tests/Asura.Layout.Tests/Manual/ConfigTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class ConfigTests
{
    [Fact]
    public void Default_PointScaleFactor_IsOne()
    {
        var config = new Config();
        Assert.Equal(1f, config.PointScaleFactor);
    }

    [Fact]
    public void SetErrata_UpdatesVersion()
    {
        var config = new Config();
        var v1 = config.Version;
        config.Errata = Errata.Classic;
        Assert.NotEqual(v1, config.Version);
    }

    [Fact]
    public void UseWebDefaults_SetsFlexDirectionRow()
    {
        var config = new Config { UseWebDefaults = true };
        Assert.True(config.UseWebDefaults);
    }
}
```

- [ ] **Step 2: Implement Config**

Mirror `yoga/config/Config.h/.cpp`. Fields: `useWebDefaults_`, `version_` (uint), `experimentalFeatures_`, `errata_`, `pointScaleFactor_`, logger delegate. Method `ConfigUpdateInvalidatesLayout` compares two configs for layout-affecting changes.

- [ ] **Step 3: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "Config"
git add -A && git commit -m "feat: port Config from yoga/config"
```

---

### Task 6: Port Style

The largest data structure. Mirror `yoga/style/Style.h`.

**Files:**
- Create: `src/Asura.Layout.Core/Style/Style.cs`
- Create: `src/Asura.Layout.Core/Style/GridTrack.cs`
- Create: `src/Asura.Layout.Core/Style/GridLine.cs`
- Test: `tests/Asura.Layout.Tests/Manual/StyleTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class StyleTests
{
    [Fact]
    public void Default_FlexDirection_IsColumn()
    {
        var style = new Style();
        Assert.Equal(FlexDirection.Column, style.FlexDirection);
    }

    [Fact]
    public void SetMargin_ByEdge()
    {
        var pool = new StyleValuePool();
        var style = new Style(pool);
        style.SetMargin(Edge.Left, StyleLength.Points(10f));
        var resolved = style.GetMargin(Edge.Left);
        Assert.Equal(10f, resolved.Resolve(0).Unwrap());
    }

    [Fact]
    public void ComputeEdgeValue_FallsBackToAll()
    {
        var pool = new StyleValuePool();
        var style = new Style(pool);
        style.SetPadding(Edge.All, StyleLength.Points(8f));
        // Querying specific edge should fall back to All
        var resolved = style.ComputeInlineStartPadding(FlexDirection.Row, Direction.LTR);
        Assert.Equal(8f, resolved.Resolve(0).Unwrap());
    }
}
```

- [ ] **Step 2: Implement GridTrack and GridLine**

`GridTrack.cs`: `GridTrackSize` struct (minTrack, maxTrack as StyleSizeLength, type as GridTrackType). `GridTrackList` as a `List<GridTrackSize>` wrapper.

`GridLine.cs`: `GridLine` struct with `start`/`end` integer positions.

- [ ] **Step 3: Implement Style**

Mirror `yoga/style/Style.h`. This is a class (not struct — too large at ~200+ bytes and needs reference semantics for the pool).

Key fields:
- Enum bitfields: direction, flexDirection, justifyContent, alignContent, alignItems, alignSelf, positionType, flexWrap, overflow, display, boxSizing (stored as individual enum fields, not packed bits — C# compiler handles this fine)
- StyleValueHandle arrays for: margin[9], position[9], padding[9], border[9], gap[3], dimensions[2], minDimensions[2], maxDimensions[2]
- Single handles: flex, flexGrow, flexShrink, flexBasis, aspectRatio
- Grid: gridTemplateColumns, gridTemplateRows (List<GridTrackSize>), gridAutoColumns, gridAutoRows, gridColumnStart/End, gridRowStart/End
- Reference to `StyleValuePool` for resolving handles

Key methods:
- `SetMargin(Edge, StyleLength)` / `GetMargin(Edge)` — and same for padding, border, position
- `ComputeInlineStartMargin(FlexDirection, Direction)` — resolves logical edges to physical
- `ComputeEdgeValueForColumn/Row` — edge resolution with fallback chain (specific → horizontal/vertical → all → undefined)

- [ ] **Step 4: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "Style"
git add -A && git commit -m "feat: port Style with edge resolution and grid properties"
```

---

### Task 7: Port LayoutResults and CachedMeasurement

**Files:**
- Create: `src/Asura.Layout.Core/Node/LayoutResults.cs`
- Create: `src/Asura.Layout.Core/Node/CachedMeasurement.cs`
- Test: `tests/Asura.Layout.Tests/Manual/LayoutResultsTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class LayoutResultsTests
{
    [Fact]
    public void Default_DimensionsAreUndefined()
    {
        var lr = new LayoutResults();
        Assert.True(float.IsNaN(lr.GetDimension(Dimension.Width)));
        Assert.True(float.IsNaN(lr.GetDimension(Dimension.Height)));
    }

    [Fact]
    public void SetAndGet_Position()
    {
        var lr = new LayoutResults();
        lr.SetPosition(PhysicalEdge.Left, 10f);
        Assert.Equal(10f, lr.GetPosition(PhysicalEdge.Left));
    }
}
```

- [ ] **Step 2: Implement CachedMeasurement**

```csharp
namespace Asura.Layout.Core.Node;

internal struct CachedMeasurement
{
    public float AvailableWidth;
    public float AvailableHeight;
    public SizingMode WidthSizingMode;
    public SizingMode HeightSizingMode;
    public float ComputedWidth;
    public float ComputedHeight;

    public CachedMeasurement()
    {
        AvailableWidth = float.NaN;
        AvailableHeight = float.NaN;
        ComputedWidth = float.NaN;
        ComputedHeight = float.NaN;
    }
}
```

- [ ] **Step 3: Implement LayoutResults**

Mirror `yoga/node/LayoutResults.h`. Fields:
- `Direction direction` (bitfield)
- `bool hadOverflow`
- `float[2] dimensions, measuredDimensions, rawDimensions`
- `float[4] position, margin, border, padding` (indexed by PhysicalEdge)
- `CachedMeasurement[8] cachedMeasurements` (MaxCachedMeasurements = 8)
- `CachedMeasurement cachedLayout`
- `FloatOptional computedFlexBasis`
- `uint generationCount, configVersion`

Use `fixed` arrays where possible for zero-allocation inline storage.

- [ ] **Step 4: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "LayoutResults"
git add -A && git commit -m "feat: port LayoutResults and CachedMeasurement"
```

---

### Task 8: Port Node

The central class. Mirror `yoga/node/Node.h/.cpp`.

**Files:**
- Create: `src/Asura.Layout.Core/Node/Node.cs`
- Create: `src/Asura.Layout.Core/Node/LayoutableChildren.cs`
- Test: `tests/Asura.Layout.Tests/Manual/NodeTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class NodeTests
{
    [Fact]
    public void InsertChild_AddsToChildren()
    {
        var config = new Config();
        var parent = new Node(config);
        var child = new Node(config);
        parent.InsertChild(child, 0);
        Assert.Equal(1, parent.ChildCount);
        Assert.Same(child, parent.GetChild(0));
    }

    [Fact]
    public void InsertChild_SetsOwner()
    {
        var config = new Config();
        var parent = new Node(config);
        var child = new Node(config);
        parent.InsertChild(child, 0);
        Assert.Same(parent, child.Owner);
    }

    [Fact]
    public void RemoveChild_ClearsOwner()
    {
        var config = new Config();
        var parent = new Node(config);
        var child = new Node(config);
        parent.InsertChild(child, 0);
        parent.RemoveChild(child);
        Assert.Null(child.Owner);
        Assert.Equal(0, parent.ChildCount);
    }

    [Fact]
    public void MarkDirty_PropagatesUpward()
    {
        var config = new Config();
        var root = new Node(config);
        var child = new Node(config);
        root.InsertChild(child, 0);
        root.IsDirty = false;
        child.MarkDirtyAndPropagate();
        Assert.True(root.IsDirty);
    }

    [Fact]
    public void ResolveFlexGrow_DefaultIsZero()
    {
        var node = new Node(new Config());
        Assert.Equal(0f, node.ResolveFlexGrow());
    }
}
```

- [ ] **Step 2: Implement LayoutableChildren**

An iterator/enumerable that transparently walks through `display: Contents` nodes to reach actual layoutable children. Mirrors `yoga/node/LayoutableChildren.h` which uses a forward_list for backtracking.

```csharp
namespace Asura.Layout.Core.Node;

internal struct LayoutableChildren
{
    private readonly Node _node;
    public LayoutableChildren(Node node) => _node = node;
    public Enumerator GetEnumerator() => new(_node);

    internal struct Enumerator
    {
        // Walks children, transparently descending into display:Contents nodes
        // Uses a stack for backtracking when exiting a Contents subtree
    }
}
```

- [ ] **Step 3: Implement Node**

Mirror `yoga/node/Node.h/.cpp`. Key members:

Fields:
- `Style style` (owned, via StyleValuePool)
- `LayoutResults layout`
- `List<Node> children`
- `Node? owner`
- `Config config`
- `bool hasNewLayout, isDirty, isReferenceBaseline, alwaysFormsContainingBlock`
- `NodeType nodeType`
- `MeasureFunc? measureFunc`
- `BaselineFunc? baselineFunc`
- `DirtiedFunc? dirtiedFunc`
- `int lineIndex`
- `int contentsChildrenCount`

Methods:
- `InsertChild(Node child, int index)` — adds child, updates contentsChildrenCount, marks dirty
- `RemoveChild(Node child)` — removes, clears owner, marks dirty
- `ReplaceChild(Node oldChild, Node newChild)`
- `SetChildren(List<Node> children)` — bulk replace
- `MarkDirtyAndPropagate()` — walks up tree marking dirty, calls dirtiedFunc on root
- `ResolveFlexGrow() / ResolveFlexShrink()` — flex resolution with defaults
- `ResolveDirection(Direction ownerDirection)` — LTR/RTL resolution
- `GetLeadingPosition / GetTrailingPosition(FlexDirection, float)` — position resolution
- `GetLeadingMargin / GetTrailingMargin(FlexDirection, float)` — margin resolution
- `GetLeadingBorder / GetTrailingBorder(FlexDirection)` — border resolution
- `GetLeadingPadding / GetTrailingPadding(FlexDirection, float)` — padding resolution
- `GetLeadingPaddingAndBorder / GetTrailingPaddingAndBorder(FlexDirection, float)`
- `Clear()` — resets all fields for pool reuse

- [ ] **Step 4: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "Node"
git add -A && git commit -m "feat: port Node with child management, dirty tracking, and flex resolution"
```

---

## Chunk 3: Algorithm Helpers

### Task 9: Port FlexDirection Utilities

**Files:**
- Create: `src/Asura.Layout.Core/Algorithm/FlexDirectionUtils.cs`
- Test: `tests/Asura.Layout.Tests/Manual/FlexDirectionUtilsTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class FlexDirectionUtilsTests
{
    [Theory]
    [InlineData(FlexDirection.Row, true)]
    [InlineData(FlexDirection.RowReverse, true)]
    [InlineData(FlexDirection.Column, false)]
    [InlineData(FlexDirection.ColumnReverse, false)]
    public void IsRow(FlexDirection dir, bool expected) =>
        Assert.Equal(expected, FlexDirectionUtils.IsRow(dir));

    [Theory]
    [InlineData(FlexDirection.Row, FlexDirection.Column)]
    [InlineData(FlexDirection.Column, FlexDirection.Row)]
    public void CrossDirection(FlexDirection main, FlexDirection expectedCross) =>
        Assert.Equal(expectedCross, FlexDirectionUtils.CrossDirection(main));

    [Fact]
    public void FlexStartEdge_Row_LTR() =>
        Assert.Equal(Edge.Left, FlexDirectionUtils.FlexStartEdge(FlexDirection.Row));
}
```

- [ ] **Step 2: Implement FlexDirectionUtils**

Mirror `yoga/algorithm/FlexDirection.h`. Static methods:
- `IsRow(FlexDirection)` / `IsColumn(FlexDirection)`
- `ResolveDirection(FlexDirection, Direction)` — reverses for RTL
- `FlexStartEdge(FlexDirection)` / `FlexEndEdge(FlexDirection)`
- `InlineStartEdge(FlexDirection, Direction)` / `InlineEndEdge(FlexDirection, Direction)`
- `CrossDirection(FlexDirection)` — perpendicular axis
- `Dimension(FlexDirection)` — Width for row, Height for column

- [ ] **Step 3: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "FlexDirection"
git add -A && git commit -m "feat: port FlexDirection utilities"
```

---

### Task 10: Port BoundAxis, TrailingPosition, Align Helpers

**Files:**
- Create: `src/Asura.Layout.Core/Algorithm/BoundAxis.cs`
- Create: `src/Asura.Layout.Core/Algorithm/TrailingPosition.cs`
- Create: `src/Asura.Layout.Core/Algorithm/AlignUtils.cs`
- Test: `tests/Asura.Layout.Tests/Manual/BoundAxisTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class BoundAxisTests
{
    [Fact]
    public void BoundAxisWithinMinAndMax_ClampsToMax()
    {
        var config = new Config();
        var node = new Node(config);
        node.Style.SetMaxDimension(Dimension.Width, StyleSizeLength.Points(50));
        var result = BoundAxis.BoundAxisWithinMinAndMax(
            node, FlexDirection.Row, new FloatOptional(100f), 200f);
        Assert.Equal(50f, result);
    }

    [Fact]
    public void BoundAxisWithinMinAndMax_ClampsToMin()
    {
        var config = new Config();
        var node = new Node(config);
        node.Style.SetMinDimension(Dimension.Width, StyleSizeLength.Points(50));
        var result = BoundAxis.BoundAxisWithinMinAndMax(
            node, FlexDirection.Row, new FloatOptional(10f), 200f);
        Assert.Equal(50f, result);
    }
}

public class AlignUtilsTests
{
    [Fact]
    public void ResolveAlign_Auto_FallsBackToParent()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.AlignItems = Align.Center;
        var child = new Node(config);
        child.Style.AlignSelf = Align.Auto;
        parent.InsertChild(child, 0);
        Assert.Equal(Align.Center, AlignUtils.ResolveChildAlignment(parent, child));
    }
}
```

- [ ] **Step 2: Implement BoundAxis**

Mirror `yoga/algorithm/BoundAxis.h`:
```csharp
internal static class BoundAxis
{
    public static float BoundAxisWithinMinAndMax(
        Node node, FlexDirection axis, FloatOptional value, float axisSize)
    {
        // Clamp value between min and max dimension for this axis
    }

    public static float BoundAxis(
        Node node, FlexDirection axis, float value,
        float axisSize, float widthSize)
    {
        // BoundAxisWithinMinAndMax then ensure >= paddingAndBorder
    }
}
```

- [ ] **Step 3: Implement TrailingPosition and AlignUtils**

TrailingPosition: maps flex direction to trailing edge positions.
AlignUtils: resolves `Align.Auto` to parent's alignItems value.

- [ ] **Step 4: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "BoundAxis|AlignUtils"
git add -A && git commit -m "feat: port BoundAxis, TrailingPosition, and Align algorithm helpers"
```

---

### Task 11: Port Cache

**Files:**
- Create: `src/Asura.Layout.Core/Algorithm/Cache.cs`
- Test: `tests/Asura.Layout.Tests/Manual/CacheTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class CacheTests
{
    [Fact]
    public void ExactMatch_CanUseCached()
    {
        Assert.True(LayoutCache.CanUseCachedMeasurement(
            SizingMode.StretchFit, 100f,
            SizingMode.StretchFit, 50f,
            SizingMode.StretchFit, 100f,
            SizingMode.StretchFit, 50f,
            100f, 50f));
    }
}
```

- [ ] **Step 2: Implement Cache**

Mirror `yoga/algorithm/Cache.cpp`. Four helper predicates + main `CanUseCachedMeasurement`.

- [ ] **Step 3: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "Cache"
git add -A && git commit -m "feat: port layout cache validation"
```

---

### Task 12: Port PixelGrid

**Files:**
- Create: `src/Asura.Layout.Core/Algorithm/PixelGrid.cs`
- Test: `tests/Asura.Layout.Tests/Manual/PixelGridTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class PixelGridTests
{
    [Theory]
    [InlineData(1.5, 2.0, false, false, 2.0)]
    [InlineData(1.5, 2.0, true, false, 2.0)]
    [InlineData(1.5, 2.0, false, true, 1.0)]
    public void RoundValueToPixelGrid(double value, double scale, bool ceil, bool floor, double expected) =>
        Assert.Equal(expected, PixelGrid.RoundValueToPixelGrid(value, scale, ceil, floor));
}
```

- [ ] **Step 2: Implement PixelGrid**

Mirror `yoga/algorithm/PixelGrid.cpp`:
- `RoundValueToPixelGrid(double value, double pointScaleFactor, bool forceCeil, bool forceFloor)` — uses `double` for precision (same as C++)
- `RoundLayoutResultsToPixelGrid(Node node, double absoluteLeft, double absoluteTop)` — recursive rounding

- [ ] **Step 3: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "PixelGrid"
git add -A && git commit -m "feat: port pixel grid rounding"
```

---

### Task 13: Port FlexLine

**Files:**
- Create: `src/Asura.Layout.Core/Algorithm/FlexLine.cs`
- Test: `tests/Asura.Layout.Tests/Manual/FlexLineTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class FlexLineTests
{
    [Fact]
    public void SingleLine_AllChildrenFit()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;

        for (int i = 0; i < 3; i++)
        {
            var child = new Node(config);
            child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
            parent.InsertChild(child, i);
        }

        var line = FlexLineCalculator.CalculateFlexLine(
            parent, FlexDirection.Row, 200f, 0);

        Assert.Equal(3, line.ItemsInFlow.Count);
        Assert.Equal(150f, line.SizeConsumed);
    }

    [Fact]
    public void MultiLine_BreaksAtAvailableSpace()
    {
        var config = new Config();
        var parent = new Node(config);
        parent.Style.FlexDirection = FlexDirection.Row;
        parent.Style.FlexWrap = Wrap.Wrap;

        for (int i = 0; i < 4; i++)
        {
            var child = new Node(config);
            child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(60));
            parent.InsertChild(child, i);
        }

        var line1 = FlexLineCalculator.CalculateFlexLine(
            parent, FlexDirection.Row, 150f, 0);
        Assert.Equal(2, line1.ItemsInFlow.Count);
    }
}
```

- [ ] **Step 2: Implement FlexLine**

Mirror `yoga/algorithm/FlexLine.h/.cpp`:

```csharp
internal struct FlexLineRunningLayout
{
    public float TotalFlexGrowFactors;
    public float TotalFlexShrinkScaledFactors;
    public float RemainingFreeSpace;
    public float MainDim;
    public float CrossDim;
}

internal struct FlexLine
{
    public List<Node> ItemsInFlow;
    public float SizeConsumed;
    public int NumberOfAutoMargins;
    public FlexLineRunningLayout Layout;
}
```

`CalculateFlexLine(Node node, FlexDirection mainAxis, float mainAxisAvailableSize, int startIndex)` — iterates children from startIndex, accumulates size until line breaks.

- [ ] **Step 3: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "FlexLine"
git add -A && git commit -m "feat: port FlexLine calculation"
```

---

### Task 14: Port Baseline

**Files:**
- Create: `src/Asura.Layout.Core/Algorithm/Baseline.cs`
- Test: `tests/Asura.Layout.Tests/Manual/BaselineTests.cs`

- [ ] **Step 1: Write tests**

Test baseline calculation with custom baseline func and recursive descent.

- [ ] **Step 2: Implement Baseline**

Mirror `yoga/algorithm/Baseline.cpp`:
- `CalculateBaseline(Node node)` — recursive, returns float offset from top
- `IsBaselineLayout(Node node)` — checks if any child has Align.Baseline

- [ ] **Step 3: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "Baseline"
git add -A && git commit -m "feat: port baseline calculation"
```

---

## Chunk 4: Debug/Event Systems and Core Layout Algorithm

### Task 15: Port Debug and Event Systems

Must be ported before CalculateLayout since the algorithm references these types.

**Files:**
- Create: `src/Asura.Layout.Core/Debug/AssertFatal.cs`
- Create: `src/Asura.Layout.Core/Debug/Log.cs`
- Create: `src/Asura.Layout.Core/Debug/NodePrint.cs`
- Create: `src/Asura.Layout.Core/Event/LayoutEvent.cs`

- [ ] **Step 1: Implement Debug**

```csharp
namespace Asura.Layout.Core.Debug;

using System.Diagnostics;

internal static class AssertFatal
{
    [Conditional("DEBUG")]
    public static void Assert(bool condition, string message = "")
    {
        System.Diagnostics.Debug.Assert(condition, message);
    }
}
```

Log: delegate-based logger matching Yoga's callback pattern.

- [ ] **Step 2: Implement NodePrint (DEBUG only)**

```csharp
namespace Asura.Layout.Core.Debug;

internal static class NodePrint
{
    [Conditional("DEBUG")]
    public static void Print(Node node, System.IO.TextWriter writer, int indent = 0)
    {
        // Recursively prints node tree with style and layout info
        // Format: <div layout="..." style="..."> for each node
        // Used for diagnostic output, mirrors yoga/debug/ functionality
    }
}
```

- [ ] **Step 3: Implement Event**

```csharp
namespace Asura.Layout.Core.Event;

internal static class LayoutEvent
{
    public static event Action<Node, LayoutPassReason>? OnLayoutPassStart;
    public static event Action<Node>? OnLayoutPassEnd;

    public static void RaiseLayoutPassStart(Node node, LayoutPassReason reason)
        => OnLayoutPassStart?.Invoke(node, reason);

    public static void RaiseLayoutPassEnd(Node node)
        => OnLayoutPassEnd?.Invoke(node);
}
```

- [ ] **Step 4: Commit**

```bash
git add -A && git commit -m "feat: port debug assertions, node printing, and layout event hooks"
```

---

### Task 16: Port AbsoluteLayout

**Files:**
- Create: `src/Asura.Layout.Core/Algorithm/AbsoluteLayout.cs`
- Test: `tests/Asura.Layout.Tests/Manual/AbsoluteLayoutTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class AbsoluteLayoutTests
{
    [Fact]
    public void AbsoluteChild_WithInsets_IsPositionedCorrectly()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(200));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        var child = new Node(config);
        child.Style.PositionType = PositionType.Absolute;
        child.Style.SetPosition(Edge.Left, StyleLength.Points(10));
        child.Style.SetPosition(Edge.Top, StyleLength.Points(20));
        child.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(50));
        child.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child, 0);

        CalculateLayout.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(10f, child.Layout.GetPosition(PhysicalEdge.Left));
        Assert.Equal(20f, child.Layout.GetPosition(PhysicalEdge.Top));
    }

    [Fact]
    public void AbsoluteChild_Stretch_FillsParent()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(200));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        var child = new Node(config);
        child.Style.PositionType = PositionType.Absolute;
        child.Style.SetPosition(Edge.Left, StyleLength.Points(10));
        child.Style.SetPosition(Edge.Right, StyleLength.Points(10));
        child.Style.SetPosition(Edge.Top, StyleLength.Points(10));
        child.Style.SetPosition(Edge.Bottom, StyleLength.Points(10));
        root.InsertChild(child, 0);

        CalculateLayout.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(180f, child.Layout.GetDimension(Dimension.Width));
        Assert.Equal(180f, child.Layout.GetDimension(Dimension.Height));
    }
}
```

- [ ] **Step 2: Implement AbsoluteLayout**

Mirror `yoga/algorithm/AbsoluteLayout.cpp`. Static methods:
- `LayoutAbsoluteChild(...)` — measures and positions a single absolute child
- `LayoutAbsoluteDescendants(...)` — recursively finds and lays out absolute descendants
- Helper statics: `SetFlexStartLayoutPosition`, `SetFlexEndLayoutPosition`, `SetCenterLayoutPosition`, `JustifyAbsoluteChild`, `AlignAbsoluteChild`, `PositionAbsoluteChild`

This is ~400 lines of C++ → ~400 lines of C#. The function signatures are large (many parameters) — keep them matching C++ exactly for traceability.

- [ ] **Step 3: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "AbsoluteLayout"
git add -A && git commit -m "feat: port absolute layout positioning"
```

---

### Task 17: Port CalculateLayout (The Main Algorithm — Flexbox + Grid)

The largest and most critical file. ~2500 lines of C++. Port as a single static class. This includes both the flexbox layout path AND the CSS Grid layout path (the algorithm branches on `display: Grid` vs `display: Flex` inside `calculateLayoutImpl`).

**Files:**
- Create: `src/Asura.Layout.Core/Algorithm/CalculateLayout.cs`
- Test: `tests/Asura.Layout.Tests/Manual/CalculateLayoutTests.cs`

- [ ] **Step 1: Write smoke tests**

```csharp
public class CalculateLayoutTests
{
    [Fact]
    public void SingleNode_FixedSize()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(100));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        CalculateLayout.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(0f, root.Layout.GetPosition(PhysicalEdge.Left));
        Assert.Equal(0f, root.Layout.GetPosition(PhysicalEdge.Top));
        Assert.Equal(100f, root.Layout.GetDimension(Dimension.Width));
        Assert.Equal(200f, root.Layout.GetDimension(Dimension.Height));
    }

    [Fact]
    public void Column_TwoChildren()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.FlexDirection = FlexDirection.Column;
        root.Style.SetDimension(Dimension.Width, StyleSizeLength.Points(100));
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(200));

        var child0 = new Node(config);
        child0.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child0, 0);

        var child1 = new Node(config);
        child1.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(50));
        root.InsertChild(child1, 1);

        CalculateLayout.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(0f, child0.Layout.GetPosition(PhysicalEdge.Top));
        Assert.Equal(50f, child1.Layout.GetPosition(PhysicalEdge.Top));
        Assert.Equal(100f, child0.Layout.GetDimension(Dimension.Width)); // stretch
    }

    [Fact]
    public void FlexGrow_DistributesSpace()
    {
        var config = new Config();
        var root = new Node(config);
        root.Style.SetDimension(Dimension.Height, StyleSizeLength.Points(300));

        var child0 = new Node(config);
        child0.Style.FlexGrow = 1;
        root.InsertChild(child0, 0);

        var child1 = new Node(config);
        child1.Style.FlexGrow = 2;
        root.InsertChild(child1, 1);

        CalculateLayout.Calculate(root, float.NaN, float.NaN, Direction.LTR);

        Assert.Equal(100f, child0.Layout.GetDimension(Dimension.Height));
        Assert.Equal(200f, child1.Layout.GetDimension(Dimension.Height));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/Asura.Layout.Tests --filter "CalculateLayout"
```

- [ ] **Step 3: Implement CalculateLayout — helper functions**

Port the first ~1000 lines of `CalculateLayout.cpp`. These are the helper functions called by the main algorithm:

```csharp
namespace Asura.Layout.Core.Algorithm;

internal static partial class CalculateLayout
{
    // Line ~38
    private static float ConstrainMaxSizeForMode(
        Node node, FlexDirection axis, float ownerAxisSize,
        float ownerWidth, ref SizingMode mode, ref float size) { ... }

    // Line ~66
    private static void ComputeFlexBasisForChild(
        Node node, Node child, float width, SizingMode widthMode,
        float height, SizingMode heightMode, float ownerWidth, float ownerHeight,
        Direction direction, FlexDirection mainAxis, Config config,
        uint generationCount, uint depth, uint totalNodeCount) { ... }

    // Line ~292
    private static bool MeasureNodeWithMeasureFunc(
        Node node, float innerWidth, float innerHeight,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        float ownerWidth, float ownerHeight, ref LayoutResults layout) { ... }

    // Line ~406
    private static bool MeasureNodeWithoutChildren(
        Node node, float availableWidth, float availableHeight,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        float ownerWidth, float ownerHeight, ref LayoutResults layout) { ... }

    // Line ~447
    private static bool IsFixedSize(Node node, FlexDirection axis, float ownerSize) { ... }

    // Line ~495
    private static bool MeasureNodeWithFixedSize(
        Node node, float availableWidth, float availableHeight,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        float ownerWidth, float ownerHeight, ref LayoutResults layout) { ... }

    // Line ~497
    private static void ZeroOutLayoutRecursively(Node node) { ... }

    // Line ~527
    private static float CalculateAvailableInnerDimension(
        Node node, FlexDirection axis, float availableDim, float ownerDim, float ownerInnerDim) { ... }

    // Line ~562
    private static float ComputeFlexBasisForChildren(
        Node node, float mainAxisAvailableSize, float crossAxisAvailableSize,
        uint generationCount, ref uint totalNodeCount, ...) { ... }

    // Line ~650
    private static void DistributeFreeSpaceSecondPass(
        ref FlexLine flexLine, Node node, FlexDirection mainAxis, FlexDirection crossAxis,
        float mainAxisAvailableSize, float crossAxisAvailableSize,
        float availableInnerWidth, float availableInnerHeight, ...) { ... }

    // Line ~849
    private static void DistributeFreeSpaceFirstPass(
        ref FlexLine flexLine, FlexDirection mainAxis, float mainAxisAvailableSize, ...) { ... }

    // Line ~958
    private static void ResolveFlexibleLength(
        ref FlexLine flexLine, Node node, FlexDirection mainAxis, FlexDirection crossAxis, ...) { ... }

    // Line ~1010
    private static void JustifyMainAxis(
        ref FlexLine flexLine, Node node, FlexDirection mainAxis, FlexDirection crossAxis, ...) { ... }
}
```

Each method is a direct translation of the C++ function with the same name. Keep parameter lists matching C++ for traceability.

- [ ] **Step 4: Implement CalculateLayout — main algorithm (calculateLayoutImpl)**

Port `calculateLayoutImpl` (~lines 1250-2230). This is the 11-step flexbox/grid algorithm:

```csharp
internal static partial class CalculateLayout
{
    // The main 11-step algorithm
    private static void CalculateLayoutImpl(
        Node node,
        float availableWidth, float availableHeight,
        Direction ownerDirection,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        float ownerWidth, float ownerHeight,
        bool performLayout,
        uint generationCount, uint depth, uint totalNodeCount,
        LayoutPassReason reason)
    {
        // Step 1: Set resolved direction and main/cross axes
        // Step 2: Determine available size
        // Step 3: Branch on display type:
        //   - If display == Grid: run grid layout algorithm
        //     (resolve grid template tracks, place items, size tracks, position items)
        //   - If display == Flex (default): run flexbox algorithm:
        //     - Compute flex basis for all children
        //     - Collect children into flex lines
        //     - Resolve flexible lengths
        //     - Main axis justification
        //     - Cross axis alignment per line
        //     - Multi-line cross axis alignment
        // Step 4: Set final positions and dimensions
        // Step 5: Absolute descendants
        // Step 6: Overflow scrolling
    }
}
```

- [ ] **Step 5: Implement CalculateLayout — cache wrapper and public entry**

```csharp
    // Line ~2234: Cache-aware wrapper
    internal static void CalculateLayoutInternal(
        Node node, float availableWidth, float availableHeight,
        Direction ownerDirection,
        SizingMode widthSizingMode, SizingMode heightSizingMode,
        float ownerWidth, float ownerHeight,
        bool performLayout,
        uint generationCount, uint depth, uint totalNodeCount,
        LayoutPassReason reason)
    {
        // Check cache first
        // If miss, call CalculateLayoutImpl
        // Store result in cache
    }

    // Line ~2432: Public entry point
    public static void Calculate(Node node, float ownerWidth, float ownerHeight, Direction ownerDirection)
    {
        // Set generation count
        // Call CalculateLayoutInternal
        // Round to pixel grid
    }
```

- [ ] **Step 6: Run smoke tests**

```bash
dotnet test tests/Asura.Layout.Tests --filter "CalculateLayout"
```
Expected: All 3 smoke tests pass.

- [ ] **Step 7: Commit**

```bash
git add -A && git commit -m "feat: port core layout algorithm (CalculateLayout)"
```

---

## Chunk 5: Memory and Public API

### Task 18: Implement Memory Pool System

**Files:**
- Create: `src/Asura.Layout.Core/Memory/NodePool.cs`
- Create: `src/Asura.Layout.Core/Memory/NodeArena.cs`
- Test: `tests/Asura.Layout.Tests/Manual/MemoryTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class NodePoolTests
{
    [Fact]
    public void Rent_ReturnsCleanNode()
    {
        var pool = new NodePool();
        var config = new Config();
        var node = pool.Rent(config);
        Assert.Equal(0, node.ChildCount);
        Assert.True(float.IsNaN(node.Layout.GetDimension(Dimension.Width)));
    }

    [Fact]
    public void Return_RecyclesNode()
    {
        var pool = new NodePool();
        var config = new Config();
        var node1 = pool.Rent(config);
        pool.Return(node1);
        var node2 = pool.Rent(config);
        Assert.Same(node1, node2); // Recycled
    }
}

public class NodeArenaTests
{
    [Fact]
    public void Dispose_ReturnsAllNodesToPool()
    {
        var pool = new NodePool();
        var config = new Config();
        using (var arena = new NodeArena(pool))
        {
            var n1 = arena.CreateNode(config);
            var n2 = arena.CreateNode(config);
        }
        // After dispose, nodes should be back in pool
        // Rent should return recycled nodes
        var recycled = pool.Rent(config);
        Assert.Equal(0, recycled.ChildCount);
    }
}
```

- [ ] **Step 2: Implement NodePool**

```csharp
namespace Asura.Layout.Core.Memory;

using System.Collections.Concurrent;

internal sealed class NodePool
{
    private readonly ConcurrentBag<Node> _pool = new();

    public Node Rent(Config config)
    {
        if (_pool.TryTake(out var node))
        {
            node.Reset(config);
            return node;
        }
        return new Node(config);
    }

    public void Return(Node node)
    {
        node.Clear();
        _pool.Add(node);
    }
}
```

- [ ] **Step 3: Implement NodeArena**

```csharp
namespace Asura.Layout.Core.Memory;

internal sealed class NodeArena : IDisposable
{
    private readonly NodePool _pool;
    private readonly List<Node> _nodes = new();
    private bool _disposed;

    public NodeArena(NodePool pool) => _pool = pool;

    public Node CreateNode(Config config)
    {
        var node = _pool.Rent(config);
        _nodes.Add(node);
        return node;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        foreach (var node in _nodes)
            _pool.Return(node);
        _nodes.Clear();
    }
}
```

- [ ] **Step 4: Run tests, commit**

```bash
dotnet test tests/Asura.Layout.Tests --filter "NodePool|NodeArena"
git add -A && git commit -m "feat: implement NodePool and NodeArena memory management"
```

---

### Task 19: Implement Public API (AsuraNode, AsuraConfig, LayoutValue, LayoutResult, Edges)

The idiomatic C# wrapper layer.

**Files:**
- Create: `src/Asura.Layout/AsuraNode.cs`
- Create: `src/Asura.Layout/AsuraConfig.cs`
- Create: `src/Asura.Layout/LayoutValue.cs`
- Create: `src/Asura.Layout/LayoutResult.cs`
- Create: `src/Asura.Layout/Edges.cs`
- Create: `src/Asura.Layout/Delegates.cs` (MeasureFunction, BaselineFunction, DirtiedFunction, AsuraSize)
- Test: `tests/Asura.Layout.Tests/Manual/PublicApiTests.cs`

- [ ] **Step 1: Write tests**

```csharp
public class PublicApiTests
{
    [Fact]
    public void SimpleLayout_SingleNode()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.Width = 100;
        root.Height = 200;

        root.CalculateLayout();

        Assert.Equal(0f, root.Layout.Left);
        Assert.Equal(0f, root.Layout.Top);
        Assert.Equal(100f, root.Layout.Width);
        Assert.Equal(200f, root.Layout.Height);
        root.Dispose();
    }

    [Fact]
    public void FlexColumn_WithChildren()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 100;
        root.Height = 200;

        var child0 = AsuraNode.Create(config);
        child0.FlexGrow = 1;
        root.Add(child0);

        var child1 = AsuraNode.Create(config);
        child1.FlexGrow = 1;
        root.Add(child1);

        root.CalculateLayout();

        Assert.Equal(100f, child0.Layout.Height);
        Assert.Equal(100f, child1.Layout.Height);
        Assert.Equal(100f, child1.Layout.Top);
        root.Dispose();
    }

    [Fact]
    public void LayoutValue_ImplicitFromFloat()
    {
        LayoutValue v = 42f;
        Assert.Equal(42f, v.Value);
    }

    [Fact]
    public void LayoutValue_Percent()
    {
        var v = LayoutValue.Percent(50);
        Assert.True(v.IsPercent);
    }

    [Fact]
    public void MeasureFunc_CalledDuringLayout()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.Width = 200;

        var leaf = AsuraNode.Create(config);
        bool called = false;
        leaf.SetMeasureFunc((node, w, wMode, h, hMode) =>
        {
            called = true;
            return new AsuraSize(50, 30);
        });
        root.Add(leaf);
        root.CalculateLayout();

        Assert.True(called);
        Assert.Equal(50f, leaf.Layout.Width);
        Assert.Equal(30f, leaf.Layout.Height);
        root.Dispose();
    }
}
```

- [ ] **Step 2: Implement LayoutValue**

```csharp
namespace Asura.Layout;

public readonly struct LayoutValue : IEquatable<LayoutValue>
{
    public float Value { get; }
    public LayoutUnit Unit { get; }

    private LayoutValue(float value, LayoutUnit unit) { Value = value; Unit = unit; }

    public static LayoutValue Point(float value) => new(value, LayoutUnit.Point);
    public static LayoutValue Percent(float value) => new(value, LayoutUnit.Percent);
    public static LayoutValue Auto => new(float.NaN, LayoutUnit.Auto);
    public static LayoutValue Undefined => new(float.NaN, LayoutUnit.Undefined);

    public bool IsPercent => Unit == LayoutUnit.Percent;
    public bool IsAuto => Unit == LayoutUnit.Auto;
    public bool IsUndefined => Unit == LayoutUnit.Undefined;

    public static implicit operator LayoutValue(float value) => Point(value);
    // Equals, GetHashCode, operators...
}

public enum LayoutUnit : byte { Undefined, Point, Percent, Auto }
```

- [ ] **Step 3: Implement Delegates and AsuraSize**

```csharp
namespace Asura.Layout;

public readonly struct AsuraSize(float width, float height)
{
    public float Width { get; } = width;
    public float Height { get; } = height;
}

public delegate AsuraSize MeasureFunction(
    AsuraNode node, float width, MeasureMode widthMode, float height, MeasureMode heightMode);

public delegate float BaselineFunction(AsuraNode node, float width, float height);

public delegate void DirtiedFunction(AsuraNode node);
```

- [ ] **Step 4: Implement LayoutResult**

```csharp
public readonly struct LayoutResult
{
    public float Left { get; init; }
    public float Top { get; init; }
    public float Width { get; init; }
    public float Height { get; init; }
    public float Right => Left + Width;
    public float Bottom => Top + Height;
    // Margin, border, padding accessors by edge
}
```

- [ ] **Step 5: Implement Edges**

```csharp
public readonly struct Edges
{
    // Factory methods
    public static Edges All(float value) => ...;
    public static Edges Symmetric(float horizontal, float vertical) => ...;
    // Per-edge: Left, Top, Right, Bottom, Start, End, Horizontal, Vertical, All
}
```

- [ ] **Step 6: Implement AsuraConfig**

```csharp
public sealed class AsuraConfig : IDisposable
{
    internal Config Internal { get; }
    public float PointScaleFactor { get; set; }
    public bool UseWebDefaults { get; set; }
    // Wraps internal Config
}
```

- [ ] **Step 7: Implement AsuraNode**

```csharp
public sealed class AsuraNode : IDisposable
{
    internal Node Internal { get; }
    private readonly NodeArena _arena;

    public static AsuraNode Create(AsuraConfig config) { ... }

    // Style properties (delegate to Internal.Style)
    public FlexDirection FlexDirection { get; set; }
    public Justify JustifyContent { get; set; }
    public Align AlignItems { get; set; }
    public Align AlignSelf { get; set; }
    public Align AlignContent { get; set; }
    public Wrap FlexWrap { get; set; }
    public Overflow Overflow { get; set; }
    public Display Display { get; set; }
    public PositionType PositionType { get; set; }
    public Direction Direction { get; set; }
    public BoxSizing BoxSizing { get; set; }

    public float FlexGrow { get; set; }
    public float FlexShrink { get; set; }
    public LayoutValue FlexBasis { get; set; }

    public LayoutValue Width { get; set; }
    public LayoutValue Height { get; set; }
    public LayoutValue MinWidth { get; set; }
    public LayoutValue MinHeight { get; set; }
    public LayoutValue MaxWidth { get; set; }
    public LayoutValue MaxHeight { get; set; }

    public Edges Margin { get; set; }
    public Edges Padding { get; set; }
    public Edges Border { get; set; }
    public Edges Position { get; set; }

    public float Gap { get; set; }
    public float RowGap { get; set; }
    public float ColumnGap { get; set; }

    public float AspectRatio { get; set; }

    // Tree operations
    public void Add(AsuraNode child) { ... }
    public void Insert(int index, AsuraNode child) { ... }
    public void Remove(AsuraNode child) { ... }
    public AsuraNode this[int index] { get; }
    public int ChildCount { get; }

    // Measure / callbacks
    public void SetMeasureFunc(MeasureFunction func) { ... }
    public void SetBaselineFunc(BaselineFunction func) { ... }
    public void SetDirtiedFunc(DirtiedFunction func) { ... }

    // Layout
    public void CalculateLayout(float width = float.NaN, float height = float.NaN, Direction direction = Direction.LTR) { ... }
    public LayoutResult Layout { get; }

    // Cleanup
    public void Dispose() { ... } // Returns nodes to pool
}
```

- [ ] **Step 8: Run tests**

```bash
dotnet test tests/Asura.Layout.Tests --filter "PublicApi"
```
Expected: All pass.

- [ ] **Step 9: Commit**

```bash
git add -A && git commit -m "feat: implement public API (AsuraNode, AsuraConfig, LayoutValue, Edges)"
```

---

## Chunk 6: Testing

### Task 20: Build Test Generation Tool

**Files:**
- Create: `tools/GenTests/GenTests.csproj`
- Create: `tools/GenTests/Program.cs`
- Create: `tools/GenTests/CppTestParser.cs`

- [ ] **Step 1: Create the tool project**

```bash
mkdir -p tools/GenTests
dotnet new console -n GenTests -o tools/GenTests -f net8.0
```

- [ ] **Step 2: Implement C++ test parser**

A simple text parser that reads Yoga's generated C++ test files and emits C# xUnit equivalents:
- Regex-match `TEST(CategoryName, TestName)` blocks
- Map `YGNodeNew(config)` → `AsuraNode.Create(config)`
- Map `YGNodeStyleSetFlexDirection(node, YGFlexDirectionRow)` → `node.FlexDirection = FlexDirection.Row`
- Map `YGNodeStyleSetWidth(node, 100)` → `node.Width = 100`
- Map `YGNodeCalculateLayout(root, YGUndefined, YGUndefined, YGDirectionLTR)` → `root.CalculateLayout()`
- Map `ASSERT_FLOAT_EQ(0, YGNodeLayoutGetLeft(node))` → `Assert.Equal(0f, node.Layout.Left)`
- Map `YGNodeInsertChild(parent, child, 0)` → `parent.Insert(0, child)`

- [ ] **Step 3: Run the tool against Yoga's generated tests**

```bash
# Clone yoga repo for test sources
git clone --depth 1 https://github.com/facebook/yoga.git yoga-upstream
dotnet run --project tools/GenTests -- yoga-upstream/tests/generated tests/Asura.Layout.Tests/Generated
```

- [ ] **Step 4: Build and run generated tests**

```bash
dotnet test tests/Asura.Layout.Tests
```

Fix any failures — these indicate porting bugs in the core algorithm.

- [ ] **Step 5: Commit**

```bash
git add -A && git commit -m "feat: add test generation tool and port Yoga generated test suite"
```

---

### Task 21: Write Game-Specific Tests

**Files:**
- Create: `tests/Asura.Layout.GameTests/ChatLayoutTests.cs`
- Create: `tests/Asura.Layout.GameTests/StreamingTextTests.cs`
- Create: `tests/Asura.Layout.GameTests/ScrollContainerTests.cs`
- Create: `tests/Asura.Layout.GameTests/PoolingTests.cs`
- Create: `tests/Asura.Layout.GameTests/BenchmarkTests.cs`

- [ ] **Step 1: Chat layout tests**

```csharp
public class ChatLayoutTests
{
    [Fact]
    public void ChatBubbles_StackVertically()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 400;
        root.Height = 600;
        root.Padding = Edges.All(16);

        var container = AsuraNode.Create(config);
        container.FlexGrow = 1;
        container.FlexDirection = FlexDirection.Column;
        container.Gap = 8;
        root.Add(container);

        // Add 3 chat bubbles with measure funcs
        for (int i = 0; i < 3; i++)
        {
            var bubble = AsuraNode.Create(config);
            bubble.MaxWidth = LayoutValue.Percent(80);
            bubble.Padding = Edges.Symmetric(horizontal: 12, vertical: 8);
            int height = 30 + i * 10;
            bubble.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(MathF.Min(w, 200), height));
            container.Add(bubble);
        }

        root.CalculateLayout();

        // Verify bubbles don't overlap
        for (int i = 1; i < container.ChildCount; i++)
        {
            var prev = container[i - 1];
            var curr = container[i];
            Assert.True(curr.Layout.Top >= prev.Layout.Top + prev.Layout.Height);
        }
        root.Dispose();
    }

    [Fact]
    public void UserBubble_AlignsRight()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 400;

        var bubble = AsuraNode.Create(config);
        bubble.AlignSelf = Align.FlexEnd;
        bubble.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(150, 30));
        root.Add(bubble);

        root.CalculateLayout();

        Assert.Equal(250f, bubble.Layout.Left); // 400 - 150
        root.Dispose();
    }
}
```

- [ ] **Step 2: Streaming text reflow tests**

Test that changing a measure func and recalculating works correctly (simulates LLM streaming).

- [ ] **Step 3: Scroll container tests**

Test children exceeding parent height with overflow.

- [ ] **Step 4: Pooling correctness tests**

Test rapid create/dispose cycles, verify no state leaks between pooled node reuses.

- [ ] **Step 5: Performance benchmarks**

```csharp
public class BenchmarkTests
{
    [Fact]
    public void Layout1000Nodes_Under5ms()
    {
        using var config = new AsuraConfig();
        var root = AsuraNode.Create(config);
        root.FlexDirection = FlexDirection.Column;
        root.Width = 1920;
        root.Height = 1080;

        for (int i = 0; i < 1000; i++)
        {
            var child = AsuraNode.Create(config);
            child.Height = 20;
            child.FlexShrink = 0;
            root.Add(child);
        }

        var sw = System.Diagnostics.Stopwatch.StartNew();
        root.CalculateLayout();
        sw.Stop();

        Assert.True(sw.ElapsedMilliseconds < 5, $"Layout took {sw.ElapsedMilliseconds}ms");
        root.Dispose();
    }
}
```

- [ ] **Step 6: Run all tests**

```bash
dotnet test tests/Asura.Layout.GameTests
```
Expected: All pass.

- [ ] **Step 7: Commit**

```bash
git add -A && git commit -m "feat: add game-specific tests (chat layout, streaming, pooling, benchmarks)"
```

---

## Chunk 7: Final Integration and Cleanup

### Task 22: Integration Smoke Test and Cleanup

- [ ] **Step 1: Run full test suite**

```bash
dotnet test Asura.Layout.sln
```
Expected: All tests pass.

- [ ] **Step 2: Verify build warnings are clean**

```bash
dotnet build Asura.Layout.sln -warnaserror
```

- [ ] **Step 3: Final commit**

```bash
git add -A && git commit -m "chore: final cleanup and integration verification"
```

---

## Task Dependency Graph

```
Task 1 (Scaffold) → Task 2 (Enums) → Task 3 (Numerics) → Task 4 (Style Values)
                                                              ↓
Task 5 (Config) ← Task 2
Task 6 (Style) ← Task 4 + Task 5
Task 7 (LayoutResults) ← Task 2 + Task 3
Task 8 (Node) ← Task 6 + Task 7
Task 9 (FlexDirectionUtils) ← Task 2
Task 10 (BoundAxis etc.) ← Task 8 + Task 9
Task 11 (Cache) ← Task 7
Task 12 (PixelGrid) ← Task 7
Task 13 (FlexLine) ← Task 8 + Task 9
Task 14 (Baseline) ← Task 8
Task 15 (Debug/Event) ← Task 2
Task 16 (AbsoluteLayout) ← Task 8 + Task 9 + Task 10
Task 17 (CalculateLayout) ← Task 10-16 (all algorithm helpers + debug/event)
Task 18 (Memory) ← Task 8
Task 19 (Public API) ← Task 17 + Task 18
Task 20 (TestGen) ← Task 19
Task 21 (Game Tests) ← Task 19
Task 22 (Integration) ← Task 20 + Task 21
```

**Parallelizable groups:**
- Tasks 9, 11, 12, 15 can run in parallel (independent of each other, only depend on earlier chunks)
- Tasks 13, 14 can run in parallel
- Tasks 20, 21 can run in parallel
