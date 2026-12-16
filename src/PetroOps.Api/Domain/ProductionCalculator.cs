using PetroOps.Api.Common;

namespace PetroOps.Api.Domain;

/// <summary>Production formulas. No database or HTTP, so they are easy to unit test.</summary>
public static class ProductionCalculator
{
    public const decimal HoursPerDay = 24m;

    /// <summary>Splits gross liquid into oil and water. The two always add up to gross.</summary>
    public static (decimal OilBbl, decimal WaterBbl) SplitLiquid(
        decimal grossLiquidBbl,
        decimal waterCutPercent)
    {
        if (grossLiquidBbl < 0)
            throw new BusinessRuleException("Gross liquid cannot be negative.");

        if (waterCutPercent is < 0 or > 100)
            throw new BusinessRuleException("Water cut must be between 0 and 100 percent.");

        var water = Round(grossLiquidBbl * waterCutPercent / 100m);

        return (grossLiquidBbl - water, water);
    }

    /// <summary>Oil not produced because the well was down.</summary>
    public static decimal DeferredOil(decimal potentialOilBopd, decimal downtimeHours) =>
        Round(potentialOilBopd * downtimeHours / HoursPerDay);

    public static void EnsureHoursBalance(
        decimal hoursOnline,
        IEnumerable<decimal> downtimeHours,
        decimal grossLiquidBbl)
    {
        var downtime = downtimeHours.Sum();

        if (hoursOnline + downtime != HoursPerDay)
            throw new BusinessRuleException(
                $"Hours online ({hoursOnline:0.##}) plus downtime ({downtime:0.##}) must equal 24.");

        if (hoursOnline == 0 && grossLiquidBbl > 0)
            throw new BusinessRuleException("A well that was down all day cannot have production.");
    }

    private static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
