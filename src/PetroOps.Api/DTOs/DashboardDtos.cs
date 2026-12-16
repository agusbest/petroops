using PetroOps.Api.Models;

namespace PetroOps.Api.DTOs;

public record DashboardResponse(
    DateOnly From,
    DateOnly To,
    decimal TotalOilBbl,
    decimal AverageOilBopd,
    decimal TotalGasMscf,
    decimal WaterCutPercent,
    decimal UptimePercent,
    decimal DeferredOilBbl,
    int PendingReview,
    IReadOnlyList<DailyProduction> Trend,
    IReadOnlyList<DowntimeSummary> Downtime);

public record DailyProduction(DateOnly Date, decimal OilBbl, decimal WaterBbl, decimal DeferredOilBbl);

public record DowntimeSummary(DowntimeCategory Category, decimal Hours, decimal DeferredOilBbl);

/// <summary>A well whose oil rate dropped against its previous seven approved reports.</summary>
public class RateDrop
{
    public int WellId { get; set; }
    public string WellCode { get; set; } = string.Empty;
    public string FieldName { get; set; } = string.Empty;
    public DateOnly ReportDate { get; set; }
    public decimal OilRateBopd { get; set; }
    public decimal PreviousAverageBopd { get; set; }
    public decimal DropPercent { get; set; }
}
