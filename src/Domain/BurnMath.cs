using System;

namespace FlamingArrow.Domain;

public static class BurnMath
{
    public static double ComputeEndTotalHours(double nowTotalHours, double remainingHours)
    {
        return nowTotalHours + Math.Max(0.0, remainingHours);
    }

    public static double ComputeRemainingHours(double nowTotalHours, double burnEndTotalHours)
    {
        return Math.Max(0.0, burnEndTotalHours - nowTotalHours);
    }

    public static bool IsBurnExpired(double nowTotalHours, double burnEndTotalHours)
    {
        return nowTotalHours >= burnEndTotalHours;
    }

    public static bool ShouldExtinguish(
        bool isSwimmingOrInWater,
        bool isSkyExposed,
        float precipitation,
        float rainThreshold)
    {
        if (isSwimmingOrInWater)
        {
            return true;
        }

        return isSkyExposed && precipitation >= rainThreshold;
    }
}
