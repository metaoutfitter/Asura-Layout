namespace Asura.Layout.Core.Memory;

using System.Collections.Concurrent;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;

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
