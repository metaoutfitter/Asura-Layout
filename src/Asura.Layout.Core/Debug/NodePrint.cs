namespace Asura.Layout.Core.Debug;

using System.Diagnostics;
using System.Text;

internal static class NodePrint
{
    [Conditional("DEBUG")]
    public static void Print(object node, StringBuilder sb, int indent = 0)
    {
        // Placeholder — will be fleshed out after Node is available
        // Recursively prints node tree with style and layout info for diagnostics
    }
}
