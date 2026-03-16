namespace Asura.Layout.Core.Algorithm;

using Asura.Layout.Core.Node;
using Asura.Layout.Core.Enums;

internal static class BaselineUtils
{
    public static float CalculateBaseline(Node node)
    {
        if (node.HasBaselineFunc)
        {
            var width = node.Layout.GetDimension(Dimension.Width);
            var height = node.Layout.GetDimension(Dimension.Height);
            return node.Baseline(width, height);
        }

        // Find the first child with a baseline
        Node? baselineChild = null;
        foreach (var child in node.GetLayoutableChildren())
        {
            if (child.LineIndex > 0)
                break;

            if (child.Style.PositionType == PositionType.Absolute)
                continue;

            if (AlignUtils.ResolveChildAlignment(node, child) == Align.Baseline ||
                child.IsReferenceBaseline)
            {
                baselineChild = child;
                break;
            }

            if (baselineChild == null)
                baselineChild = child;
        }

        if (baselineChild != null)
        {
            var childBaseline = CalculateBaseline(baselineChild);
            return childBaseline + baselineChild.Layout.GetPosition(PhysicalEdge.Top);
        }

        return node.Layout.GetDimension(Dimension.Height);
    }

    public static bool IsBaselineLayout(Node node)
    {
        if (FlexDirectionUtils.IsColumn(node.Style.FlexDirection))
            return false;

        if (node.Style.AlignItems == Align.Baseline)
            return true;

        foreach (var child in node.GetLayoutableChildren())
        {
            if (child.Style.PositionType != PositionType.Absolute &&
                child.Style.AlignSelf == Align.Baseline)
                return true;
        }

        return false;
    }
}
