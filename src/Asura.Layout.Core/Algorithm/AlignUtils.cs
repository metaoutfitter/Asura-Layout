namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Node;
using Asura.Layout.Core.Enums;

internal static class AlignUtils
{
    public static Align ResolveChildAlignment(Node parent, Node child)
    {
        var align = child.Style.AlignSelf;
        if (align == Align.Auto)
            align = parent.Style.AlignItems;
        return align;
    }
}
