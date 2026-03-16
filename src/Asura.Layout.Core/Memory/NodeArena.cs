namespace Asura.Layout.Core.Memory;

using System;
using System.Collections.Generic;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;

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
