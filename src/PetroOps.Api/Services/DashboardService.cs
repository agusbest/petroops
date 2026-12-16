using Microsoft.EntityFrameworkCore;
using PetroOps.Api.Common;
using PetroOps.Api.Data;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;

namespace PetroOps.Api.Services;

public class DashboardService(AppDbContext db, SiteClock clock)
{
    private const int MaxDays = 366;

    /// <summary>
    /// Uses only days on which every report in scope is approved. A partly approved day
    /// would look like a production drop.
    /// </summary>
    public async Task<DashboardResponse> GetAsync(
        int? fieldId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var (start, end) = ResolvePeriod(from, to);

        var scope = db.ProductionReports.AsNoTracking()
            .Where(r => fieldId == null || r.Well.FieldId == fieldId);

        var approved = scope.Where(r =>
            r.ReportDate >= start && r.ReportDate <= end
            && !scope.Any(open =>
                open.ReportDate == r.ReportDate && open.Status != ReportStatus.Approved));

        var totals = await approved
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Reports = g.Count(),
                Oil = g.Sum(r => r.OilBbl),
                Water = g.Sum(r => r.WaterBbl),
                Gross = g.Sum(r => r.GrossLiquidBbl),
                Gas = g.Sum(r => r.GasMscf),
                Hours = g.Sum(r => r.HoursOnline),
                Deferred = g.Sum(r => r.DeferredOilBbl)
            })
            .FirstOrDefaultAsync(ct);

        var trend = await approved
            .GroupBy(r => r.ReportDate)
            .OrderBy(g => g.Key)
            .Select(g => new DailyProduction(
                g.Key,
                g.Sum(r => r.OilBbl),
                g.Sum(r => r.WaterBbl),
                g.Sum(r => r.DeferredOilBbl)))
            .ToListAsync(ct);

        var downtime = await approved
            .SelectMany(r => r.DowntimeEvents)
            .GroupBy(d => d.Category)
            .Select(g => new DowntimeSummary(
                g.Key,
                g.Sum(d => d.Hours),
                g.Sum(d => d.DeferredOilBbl)))
            .ToListAsync(ct);

        var pending = await scope.CountAsync(r => r.Status == ReportStatus.Submitted, ct);

        return new DashboardResponse(
            start,
            end,
            totals?.Oil ?? 0,
            trend.Count == 0 ? 0 : Math.Round(totals!.Oil / trend.Count, 2),
            totals?.Gas ?? 0,
            // Weighted by volume. A plain average of water cuts would be wrong.
            totals is { Gross: > 0 } ? Math.Round(totals.Water / totals.Gross * 100, 2) : 0,
            totals is null ? 0 : Math.Round(totals.Hours / (totals.Reports * 24m) * 100, 2),
            totals?.Deferred ?? 0,
            pending,
            trend,
            downtime.OrderByDescending(d => d.DeferredOilBbl).ToList());
    }

    /// <summary>
    /// Wells whose latest rate is at least <paramref name="thresholdPercent"/> below their
    /// average over the previous seven approved reports. Volumes are normalised to 24 hours,
    /// so a well that was simply down for part of the day is not flagged.
    /// </summary>
    public Task<List<RateDrop>> GetRateDropsAsync(
        int? fieldId, decimal thresholdPercent, CancellationToken ct)
    {
        var oldest = clock.Today.AddDays(-30);

        // Interpolated values are sent as SQL parameters, not as text
        return db.Database.SqlQuery<RateDrop>($"""
            WITH rates AS (
                SELECT r."WellId",
                       r."ReportDate",
                       r."OilBbl" / r."HoursOnline" * 24 AS rate
                FROM "ProductionReports" r
                WHERE r."Status" = 'Approved'
                  AND r."HoursOnline" > 0
                  AND r."ReportDate" >= {oldest}
            ),
            compared AS (
                SELECT *,
                       AVG(rate) OVER previous AS previous_average,
                       COUNT(*)  OVER previous AS previous_count,
                       ROW_NUMBER() OVER (
                           PARTITION BY "WellId" ORDER BY "ReportDate" DESC) AS recency
                FROM rates
                WINDOW previous AS (
                    PARTITION BY "WellId" ORDER BY "ReportDate"
                    ROWS BETWEEN 7 PRECEDING AND 1 PRECEDING)
            )
            SELECT w."Id"   AS "WellId",
                   w."Code" AS "WellCode",
                   f."Name" AS "FieldName",
                   c."ReportDate",
                   ROUND(c.rate, 2)             AS "OilRateBopd",
                   ROUND(c.previous_average, 2) AS "PreviousAverageBopd",
                   ROUND((1 - c.rate / c.previous_average) * 100, 2) AS "DropPercent"
            FROM compared c
            JOIN "Wells" w  ON w."Id" = c."WellId"
            JOIN "Fields" f ON f."Id" = w."FieldId"
            WHERE c.recency = 1
              AND c.previous_count = 7
              AND c.previous_average > 0
              AND c.rate <= c.previous_average * (1 - {thresholdPercent} / 100.0)
              AND ({fieldId}::int IS NULL OR w."FieldId" = {fieldId}::int)
            ORDER BY "DropPercent" DESC
            """)
            .ToListAsync(ct);
    }

    private (DateOnly Start, DateOnly End) ResolvePeriod(DateOnly? from, DateOnly? to)
    {
        var end = to ?? clock.Today.AddDays(-1);
        var start = from ?? end.AddDays(-29);

        if (start > end)
            throw new BusinessRuleException("The start date must be before the end date.");

        if (end.DayNumber - start.DayNumber >= MaxDays)
            throw new BusinessRuleException($"The period cannot be longer than {MaxDays} days.");

        return (start, end);
    }
}
