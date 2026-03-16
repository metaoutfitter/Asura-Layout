namespace Asura.Layout.Core.Debug;

using System.Diagnostics;

internal static class AssertFatal
{
    [Conditional("DEBUG")]
    public static void Assert(bool condition, string message = "")
    {
        System.Diagnostics.Debug.Assert(condition, message);
    }
}
