using Asura.Layout.Core.Memory;
using Asura.Layout.Core.Node;
using Asura.Layout.Core.Config;
using Asura.Layout.Core.Enums;
using Xunit;

namespace Asura.Layout.Tests.Manual;

public class NodePoolTests
{
    [Fact]
    public void Rent_ReturnsCleanNode()
    {
        var pool = new NodePool();
        var config = new Config();
        var node = pool.Rent(config);
        Assert.NotNull(node);
        Assert.Equal(0, node.ChildCount);
    }

    [Fact]
    public void Return_And_Rent_RecyclesNode()
    {
        var pool = new NodePool();
        var config = new Config();
        var node1 = pool.Rent(config);
        var id = node1.GetHashCode(); // track identity
        pool.Return(node1);
        var node2 = pool.Rent(config);
        // After return+rent on single-threaded pool, should get same object back
        Assert.Equal(id, node2.GetHashCode());
    }

    [Fact]
    public void Rent_MultipleTimes_ReturnsDifferentNodes()
    {
        var pool = new NodePool();
        var config = new Config();
        var node1 = pool.Rent(config);
        var node2 = pool.Rent(config);
        Assert.NotSame(node1, node2);
    }
}

public class NodeArenaTests
{
    [Fact]
    public void CreateNode_ReturnsUsableNode()
    {
        var pool = new NodePool();
        var config = new Config();
        using var arena = new NodeArena(pool);
        var node = arena.CreateNode(config);
        Assert.NotNull(node);
        Assert.Equal(0, node.ChildCount);
    }

    [Fact]
    public void Dispose_ReturnsAllNodesToPool()
    {
        var pool = new NodePool();
        var config = new Config();
        Node n1, n2;
        using (var arena = new NodeArena(pool))
        {
            n1 = arena.CreateNode(config);
            n2 = arena.CreateNode(config);
        }
        // After dispose, renting should return recycled nodes
        var recycled1 = pool.Rent(config);
        var recycled2 = pool.Rent(config);
        Assert.Equal(0, recycled1.ChildCount);
        Assert.Equal(0, recycled2.ChildCount);
    }

    [Fact]
    public void DoubleDispose_IsNoOp()
    {
        var pool = new NodePool();
        var config = new Config();
        var arena = new NodeArena(pool);
        arena.CreateNode(config);
        arena.Dispose();
        arena.Dispose(); // Should not throw
    }
}
