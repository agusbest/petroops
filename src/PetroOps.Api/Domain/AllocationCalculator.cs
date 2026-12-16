using PetroOps.Api.Common;

namespace PetroOps.Api.Domain;

public record WellVolume(int WellId, decimal OilBbl);

public record AllocationResult(
    decimal TheoreticalOilBbl,
    decimal Factor,
    IReadOnlyList<WellVolume> Lines);

/// <summary>
/// Pro-rata allocation: each well receives metered volume in proportion to its
/// theoretical volume. Rounding leftovers go to the wells with the largest
/// remainders, so the lines always add up to the metered volume.
/// </summary>
public static class AllocationCalculator
{
    private const decimal Unit = 0.01m;

    public static AllocationResult Allocate(
        decimal meteredOilBbl,
        IReadOnlyCollection<WellVolume> wells)
    {
        if (meteredOilBbl < 0)
            throw new BusinessRuleException("Metered volume cannot be negative.");

        var theoretical = wells.Sum(w => w.OilBbl);

        if (theoretical == 0)
        {
            if (meteredOilBbl > 0)
                throw new BusinessRuleException(
                    "The meter shows oil, but the wells reported none. Check the reports first.");

            return new AllocationResult(0, 0, wells.Select(w => w with { OilBbl = 0 }).ToList());
        }

        var shares = wells
            .Select(w =>
            {
                var exact = meteredOilBbl * w.OilBbl / theoretical;
                var floored = Math.Floor(exact / Unit) * Unit;
                return (w.WellId, Floored: floored, Remainder: exact - floored);
            })
            .ToList();

        var leftoverUnits = (int)Math.Round((meteredOilBbl - shares.Sum(s => s.Floored)) / Unit);

        var lucky = shares
            .OrderByDescending(s => s.Remainder)
            .ThenBy(s => s.WellId)
            .Take(leftoverUnits)
            .Select(s => s.WellId)
            .ToHashSet();

        var lines = shares
            .Select(s => new WellVolume(
                s.WellId,
                s.Floored + (lucky.Contains(s.WellId) ? Unit : 0)))
            .ToList();

        return new AllocationResult(
            theoretical,
            Math.Round(meteredOilBbl / theoretical, 6),
            lines);
    }
}
