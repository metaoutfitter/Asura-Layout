namespace Asura.Layout.Core.Node;

using System.Collections.Generic;
using Asura.Layout.Core.Enums;

/// <summary>
/// An enumerable that transparently walks through display:Contents nodes.
/// When iterating children for layout, nodes with Display.Contents are skipped
/// and their children are yielded instead (recursively).
/// </summary>
internal readonly struct LayoutableChildren
{
    private readonly Node _node;
    public LayoutableChildren(Node node) => _node = node;

    public Enumerator GetEnumerator() => new(_node);

    internal struct Enumerator
    {
        private readonly Node _root;
        private Stack<(Node parent, int index)>? _stack;
        private Node? _current;
        private int _childIndex;

        public Enumerator(Node root)
        {
            _root = root;
            _current = null;
            _childIndex = 0;
            _stack = null;
        }

        public Node Current => _current!;

        public bool MoveNext()
        {
            while (true)
            {
                Node parent;
                int index;

                if (_stack != null && _stack.Count > 0)
                {
                    var top = _stack.Peek();
                    parent = top.parent;
                    index = top.index;
                }
                else
                {
                    parent = _root;
                    index = _childIndex;
                }

                if (index >= parent.GetDirectChildCount())
                {
                    if (_stack != null && _stack.Count > 0)
                    {
                        _stack.Pop();
                        // Increment the parent's index
                        if (_stack.Count > 0)
                        {
                            var prev = _stack.Pop();
                            _stack.Push((prev.parent, prev.index + 1));
                        }
                        else
                        {
                            _childIndex++;
                        }
                        continue;
                    }
                    return false;
                }

                var child = parent.GetChild(index);

                if (child.Style.Display == Display.Contents)
                {
                    // Descend into contents node
                    _stack ??= new Stack<(Node, int)>();
                    _stack.Push((child, 0));
                    continue;
                }

                // Found a layoutable child
                _current = child;
                if (_stack != null && _stack.Count > 0)
                {
                    var prev = _stack.Pop();
                    _stack.Push((prev.parent, prev.index + 1));
                }
                else
                {
                    _childIndex++;
                }
                return true;
            }
        }
    }
}
