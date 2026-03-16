using System;

namespace Asura.Layout.Core.Algorithm;

internal static class PixelGrid
{
    public static double RoundValueToPixelGrid(
        double value, double pointScaleFactor, bool forceCeil, bool forceFloor)
    {
        if (pointScaleFactor == 0.0)
            return value;

        double scaledValue = value * pointScaleFactor;
        double fractial = scaledValue % 1.0;
        if (fractial < 0)
            fractial += 1.0;

        if (forceFloor)
            scaledValue = scaledValue - fractial;
        else if (forceCeil)
            scaledValue = scaledValue - fractial + 1.0;
        else
        {
            // Round to nearest, with 0.5 going up
            scaledValue = scaledValue - fractial +
                (fractial > 0.0 && (fractial > 0.5 || IsEqual(fractial, 0.5)) ? 1.0 : 0.0);
        }

        return scaledValue / pointScaleFactor;
    }

    // Note: RoundLayoutResultsToPixelGrid will be added in Task 17 (CalculateLayout)
    // since it requires Node which isn't available yet. The pixel grid rounding of
    // layout results is called from the Calculate entry point.

    private static bool IsEqual(double a, double b) =>
        System.Math.Abs(a - b) < 0.0001;
}
