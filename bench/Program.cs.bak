using System.Diagnostics;
using Asura.Layout;
using Asura.Layout.Core.Enums;

Console.WriteLine("=== Asura.Layout Performance Benchmarks ===");
Console.WriteLine();

// Warmup JIT
{
    using var cfg = new AsuraConfig();
    for (int w = 0; w < 10; w++) RunFlat(cfg, 100);
}
GC.Collect();
GC.WaitForPendingFinalizers();
GC.Collect();

Console.WriteLine("--- Throughput (time per layout) ---");
Console.WriteLine();
BenchWithConfig("Flat 100 nodes", cfg => RunFlat(cfg, 100));
BenchWithConfig("Flat 1000 nodes", cfg => RunFlat(cfg, 1000));
BenchWithConfig("Flat 5000 nodes", cfg => RunFlat(cfg, 5000));
BenchWithConfig("Deep 50 levels", cfg => RunDeep(cfg, 50));
BenchWithConfig("Deep 200 levels", cfg => RunDeep(cfg, 200));
BenchWithConfig("Chat UI (50 msgs)", cfg => RunChat(cfg, 50));
BenchWithConfig("Chat UI (200 msgs)", cfg => RunChat(cfg, 200));
BenchRelayout("Relayout (dirty 1/100)", 100);

Console.WriteLine();
Console.WriteLine("--- GC Pressure (allocations per layout) ---");
Console.WriteLine();
BenchAllocs("Flat 100 nodes", cfg => RunFlat(cfg, 100));
BenchAllocs("Flat 1000 nodes", cfg => RunFlat(cfg, 1000));
BenchAllocs("Chat UI (50 msgs)", cfg => RunChat(cfg, 50));
BenchAllocsRelayout("Relayout (dirty 1/100)", 100);

Console.WriteLine();
Console.WriteLine("--- Object Pool Effectiveness ---");
Console.WriteLine();
BenchPooling("Create/dispose 1000x", 1000);

// ===== Benchmark harnesses =====

void BenchWithConfig(string name, Action<AsuraConfig> action)
{
    using var config = new AsuraConfig();
    var sw = Stopwatch.StartNew();
    int iters = 0;
    while (sw.ElapsedMilliseconds < 1000) { action(config); iters++; }
    sw.Stop();
    var usPerIter = sw.Elapsed.TotalMicroseconds / iters;
    Console.WriteLine($"  {name,-35} {usPerIter,8:F0} µs  ({iters:N0} ops/sec)");
}

void BenchRelayout(string name, int count)
{
    using var config = new AsuraConfig();
    var root = AsuraNode.Create(config);
    root.FlexDirection = FlexDirection.Column;
    root.Width = 400; root.Height = 800;
    var children = new AsuraNode[count];
    for (int i = 0; i < count; i++)
    {
        children[i] = AsuraNode.Create(config);
        children[i].Height = 20;
        root.Add(children[i]);
    }
    root.CalculateLayout();

    var sw = Stopwatch.StartNew();
    int iters = 0;
    while (sw.ElapsedMilliseconds < 1000)
    {
        children[50].Height = (iters % 2 == 0) ? 40 : 20;
        root.CalculateLayout();
        iters++;
    }
    sw.Stop();
    var usPerIter = sw.Elapsed.TotalMicroseconds / iters;
    Console.WriteLine($"  {name,-35} {usPerIter,8:F2} µs  ({iters:N0} ops/sec)");
    root.Dispose();
}

void BenchAllocs(string name, Action<AsuraConfig> action)
{
    using var config = new AsuraConfig();
    // Warm the pool
    for (int i = 0; i < 5; i++) action(config);

    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();

    long before = GC.GetAllocatedBytesForCurrentThread();
    int runs = 100;
    for (int i = 0; i < runs; i++) action(config);
    long after = GC.GetAllocatedBytesForCurrentThread();

    long bytesPerRun = (after - before) / runs;
    Console.WriteLine($"  {name,-35} {bytesPerRun,8:N0} bytes/layout");
}

void BenchAllocsRelayout(string name, int count)
{
    using var config = new AsuraConfig();
    var root = AsuraNode.Create(config);
    root.FlexDirection = FlexDirection.Column;
    root.Width = 400; root.Height = 800;
    var children = new AsuraNode[count];
    for (int i = 0; i < count; i++)
    {
        children[i] = AsuraNode.Create(config);
        children[i].Height = 20;
        root.Add(children[i]);
    }
    root.CalculateLayout();

    GC.Collect();
    GC.WaitForPendingFinalizers();
    GC.Collect();

    long before = GC.GetAllocatedBytesForCurrentThread();
    int runs = 1000;
    for (int i = 0; i < runs; i++)
    {
        children[50].Height = (i % 2 == 0) ? 40 : 20;
        root.CalculateLayout();
    }
    long after = GC.GetAllocatedBytesForCurrentThread();

    long bytesPerRun = (after - before) / runs;
    Console.WriteLine($"  {name,-35} {bytesPerRun,8:N0} bytes/layout");
    root.Dispose();
}

void BenchPooling(string name, int iterations)
{
    // Without pool reuse (fresh config each time)
    long freshBytes;
    {
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < iterations; i++)
        {
            using var config = new AsuraConfig();
            var root = AsuraNode.Create(config);
            root.Width = 100; root.Height = 100;
            var child = AsuraNode.Create(config);
            child.FlexGrow = 1;
            root.Add(child);
            root.CalculateLayout();
            root.Dispose();
        }
        freshBytes = GC.GetAllocatedBytesForCurrentThread() - before;
    }

    // With pool reuse (shared config)
    long pooledBytes;
    {
        using var config = new AsuraConfig();
        // Warm pool
        for (int i = 0; i < 5; i++)
        {
            var r = AsuraNode.Create(config);
            r.Width = 100; r.Height = 100;
            var c = AsuraNode.Create(config);
            c.FlexGrow = 1; r.Add(c);
            r.CalculateLayout(); r.Dispose();
        }

        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < iterations; i++)
        {
            var root = AsuraNode.Create(config);
            root.Width = 100; root.Height = 100;
            var child = AsuraNode.Create(config);
            child.FlexGrow = 1;
            root.Add(child);
            root.CalculateLayout();
            root.Dispose();
        }
        pooledBytes = GC.GetAllocatedBytesForCurrentThread() - before;
    }

    Console.WriteLine($"  Fresh configs:  {freshBytes / iterations,8:N0} bytes/iter");
    Console.WriteLine($"  Pooled (reuse): {pooledBytes / iterations,8:N0} bytes/iter");
    Console.WriteLine($"  Reduction:      {(1.0 - (double)pooledBytes / freshBytes) * 100:F1}%");
}

// ===== Layout builders =====

void RunFlat(AsuraConfig config, int count)
{
    var root = AsuraNode.Create(config);
    root.FlexDirection = FlexDirection.Column;
    root.Width = 1920; root.Height = 1080;
    for (int i = 0; i < count; i++)
    {
        var c = AsuraNode.Create(config);
        c.Height = 20; c.FlexShrink = 0;
        root.Add(c);
    }
    root.CalculateLayout();
    root.Dispose();
}

void RunDeep(AsuraConfig config, int depth)
{
    var root = AsuraNode.Create(config);
    root.Width = 500; root.Height = 500;
    var cur = root;
    for (int i = 0; i < depth; i++)
    {
        var c = AsuraNode.Create(config);
        c.FlexGrow = 1;
        cur.Add(c);
        cur = c;
    }
    root.CalculateLayout();
    root.Dispose();
}

void RunChat(AsuraConfig config, int msgs)
{
    var root = AsuraNode.Create(config);
    root.FlexDirection = FlexDirection.Column;
    root.Width = 400; root.Height = 800;

    var list = AsuraNode.Create(config);
    list.FlexGrow = 1; list.FlexDirection = FlexDirection.Column;
    list.AlignItems = Align.FlexStart;
    root.Add(list);

    for (int i = 0; i < msgs; i++)
    {
        var bubble = AsuraNode.Create(config);
        bubble.MaxWidth = LayoutValue.Percent(80);
        int h = 30 + (i % 5) * 10;
        bubble.SetMeasureFunc((n, w, wm, hh, hm) => new AsuraSize(MathF.Min(w, 250), h));
        list.Add(bubble);
    }

    var input = AsuraNode.Create(config);
    input.Height = 50;
    root.Add(input);

    root.CalculateLayout();
    root.Dispose();
}
