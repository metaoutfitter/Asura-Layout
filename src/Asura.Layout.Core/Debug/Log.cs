#nullable enable
namespace Asura.Layout.Core.Debug;

using Asura.Layout.Core.Enums;

internal static class Log
{
    public delegate void LogFunc(LogLevel level, string message);
    public static LogFunc? Logger { get; set; }

    public static void Write(LogLevel level, string message)
    {
        Logger?.Invoke(level, message);
    }
}
