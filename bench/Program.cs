using System.Diagnostics;
using Asura.Layout;
using Asura.Layout.Core.Enums;

// Replicate Yoga's official C benchmark (YGBenchmark.c) for apples-to-apples comparison.
// Each benchmark creates the tree, lays it out, and disposes — matching the C++ version exactly.

const int NUM_REPETITIONS = 1000;

Console.WriteLine("=== Asura.Layout vs Yoga C++ Benchmark ===");
Console.WriteLine($"    ({NUM_REPETITIONS} repetitions per benchmark)");
Console.WriteLine();

// Warmup JIT
{
    using var cfg = new AsuraConfig();
    for (int w = 0; w < 50; w++)
    {
        var r = AsuraNode.Create(cfg);
        r.Width = 100; r.Height = 100;
        for (int i = 0; i < 10; i++)
        {
            var c = AsuraNode.Create(cfg);
            c.SetMeasureFunc((n, w2, wm, h, hm) => new AsuraSize(
                wm == MeasureMode.Undefined ? 10 : w2,
                hm == MeasureMode.Undefined ? 10 : h));
            c.FlexGrow = 1;
            r.Add(c);
        }
        r.CalculateLayout();
        r.Dispose();
    }
}

RunBenchmark("Stack with flex", config =>
{
    var root = AsuraNode.Create(config);
    root.Width = 100;
    root.Height = 100;

    for (int i = 0; i < 10; i++)
    {
        var child = AsuraNode.Create(config);
        child.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(
            wm == MeasureMode.Undefined ? 10 : w,
            hm == MeasureMode.Undefined ? 10 : h));
        child.FlexGrow = 1;
        root.Insert(0, child);
    }

    root.CalculateLayout();
    root.Dispose();
});

RunBenchmark("Align stretch in undefined axis", config =>
{
    var root = AsuraNode.Create(config);

    for (int i = 0; i < 10; i++)
    {
        var child = AsuraNode.Create(config);
        child.Height = 20;
        child.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(
            wm == MeasureMode.Undefined ? 10 : w,
            hm == MeasureMode.Undefined ? 10 : h));
        root.Insert(0, child);
    }

    root.CalculateLayout();
    root.Dispose();
});

RunBenchmark("Nested flex", config =>
{
    var root = AsuraNode.Create(config);

    for (int i = 0; i < 10; i++)
    {
        var child = AsuraNode.Create(config);
        child.FlexGrow = 1;
        root.Insert(0, child);

        for (int ii = 0; ii < 10; ii++)
        {
            var grandChild = AsuraNode.Create(config);
            grandChild.SetMeasureFunc((n, w, wm, h, hm) => new AsuraSize(
                wm == MeasureMode.Undefined ? 10 : w,
                hm == MeasureMode.Undefined ? 10 : h));
            grandChild.FlexGrow = 1;
            child.Insert(0, grandChild);
        }
    }

    root.CalculateLayout();
    root.Dispose();
});

RunBenchmark("Huge nested layout", config =>
{
    var root = AsuraNode.Create(config);

    for (int i = 0; i < 10; i++)
    {
        var child = AsuraNode.Create(config);
        child.FlexGrow = 1;
        child.Width = 10;
        child.Height = 10;
        root.Insert(0, child);

        for (int ii = 0; ii < 10; ii++)
        {
            var grandChild = AsuraNode.Create(config);
            grandChild.FlexDirection = FlexDirection.Row;
            grandChild.FlexGrow = 1;
            grandChild.Width = 10;
            grandChild.Height = 10;
            child.Insert(0, grandChild);

            for (int iii = 0; iii < 10; iii++)
            {
                var ggChild = AsuraNode.Create(config);
                ggChild.FlexGrow = 1;
                ggChild.Width = 10;
                ggChild.Height = 10;
                grandChild.Insert(0, ggChild);

                for (int iiii = 0; iiii < 10; iiii++)
                {
                    var gggChild = AsuraNode.Create(config);
                    gggChild.FlexDirection = FlexDirection.Row;
                    gggChild.FlexGrow = 1;
                    gggChild.Width = 10;
                    gggChild.Height = 10;
                    ggChild.Insert(0, gggChild);
                }
            }
        }
    }

    root.CalculateLayout();
    root.Dispose();
});

void RunBenchmark(string name, Action<AsuraConfig> action)
{
    using var config = new AsuraConfig();
    var times = new double[NUM_REPETITIONS];

    for (int i = 0; i < NUM_REPETITIONS; i++)
    {
        var sw = Stopwatch.StartNew();
        action(config);
        sw.Stop();
        times[i] = sw.Elapsed.TotalMilliseconds;
    }

    Array.Sort(times);
    double median = times[NUM_REPETITIONS / 2];
    double mean = times.Average();
    double variance = times.Sum(t => Math.Pow(t - mean, 2)) / NUM_REPETITIONS;
    double stddev = Math.Sqrt(variance);

    Console.WriteLine($"{name + ":",-40} median: {median:F4} ms, stddev: {stddev:F4} ms");
}
