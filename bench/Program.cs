using System.Diagnostics;
using Asura.Layout;
using Asura.Layout.Core.Enums;

// Warmup
{
    using var cfg = new AsuraConfig();
    for (int w = 0; w < 5; w++) RunFlat(cfg, 100);
}

// Benchmark scenarios
BenchWithConfig("Flat 100 nodes", cfg => RunFlat(cfg, 100));
BenchWithConfig("Flat 1000 nodes", cfg => RunFlat(cfg, 1000));
BenchWithConfig("Flat 5000 nodes", cfg => RunFlat(cfg, 5000));
BenchWithConfig("Deep 50 levels", cfg => RunDeep(cfg, 50));
BenchWithConfig("Deep 200 levels", cfg => RunDeep(cfg, 200));
BenchWithConfig("Chat UI (50 messages)", cfg => RunChat(cfg, 50));
BenchWithConfig("Chat UI (200 messages)", cfg => RunChat(cfg, 200));
BenchWithConfig("Relayout (dirty 1 of 100)", cfg => RunRelayout(cfg, 100));
BenchRelayoutOnly("Relayout-only (dirty 1 of 100)", 100);

void BenchWithConfig(string name, Action<AsuraConfig> action)
{
    using var config = new AsuraConfig();
    var sw = Stopwatch.StartNew();
    int iters = 0;
    while (sw.ElapsedMilliseconds < 1000) { action(config); iters++; }
    sw.Stop();
    var usPerIter = sw.Elapsed.TotalMicroseconds / iters;
    Console.WriteLine($"{name,-35} {usPerIter,8:F0} µs/iter  ({iters} iters)");
}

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

void BenchRelayoutOnly(string name, int count)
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

    // Now benchmark ONLY the dirty+relayout part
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
    Console.WriteLine($"{name,-35} {usPerIter,8:F0} µs/iter  ({iters} iters)");
    root.Dispose();
}

void RunRelayout(AsuraConfig config, int count)
{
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

    // Dirty one child and relayout
    children[50].Height = 40;
    root.CalculateLayout();
    root.Dispose();
}
