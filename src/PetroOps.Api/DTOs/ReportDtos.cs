using System.ComponentModel.DataAnnotations;
using PetroOps.Api.Models;

namespace PetroOps.Api.DTOs;

public class ReportFilter
{
    public int? FieldId { get; set; }
    public int? WellId { get; set; }
    public ReportStatus? Status { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
}

public class DowntimeRequest
{
    [EnumDataType(typeof(DowntimeCategory))]
    public DowntimeCategory Category { get; set; }

    [Range(0.01, 24)]
    public decimal Hours { get; set; }

    [StringLength(300)]
    public string? Description { get; set; }
}

public class SaveReportRequest
{
    [Range(1, int.MaxValue)]
    public int WellId { get; set; }

    [Required]
    public DateOnly? ReportDate { get; set; }

    [Range(0, 24)]
    public decimal HoursOnline { get; set; }

    [Range(0, 1000000)]
    public decimal GrossLiquidBbl { get; set; }

    [Range(0, 100)]
    public decimal WaterCutPercent { get; set; }

    [Range(0, 10000000)]
    public decimal GasMscf { get; set; }

    [Range(0, 20000)]
    public decimal? TubingPressurePsi { get; set; }

    [StringLength(500)]
    public string? Remarks { get; set; }

    [Required, MaxLength(20)]
    public List<DowntimeRequest> DowntimeEvents { get; set; } = [];

    /// <summary>The version that was read. Required on update, ignored on create.</summary>
    public uint? Version { get; set; }
}

public class RejectReportRequest
{
    [Required, StringLength(500, MinimumLength = 5)]
    public string Reason { get; set; } = string.Empty;
}

public record ReportListItem(
    int Id,
    DateOnly ReportDate,
    int WellId,
    string WellCode,
    string FieldName,
    decimal HoursOnline,
    decimal GrossLiquidBbl,
    decimal WaterCutPercent,
    decimal OilBbl,
    decimal WaterBbl,
    decimal GasMscf,
    decimal DeferredOilBbl,
    ReportStatus Status,
    int CreatedById,
    string CreatedBy);

public record DowntimeResponse(
    DowntimeCategory Category,
    decimal Hours,
    decimal DeferredOilBbl,
    string? Description);

public record ReportDetail(
    int Id,
    DateOnly ReportDate,
    int WellId,
    string WellCode,
    string FieldName,
    decimal HoursOnline,
    decimal GrossLiquidBbl,
    decimal WaterCutPercent,
    decimal OilBbl,
    decimal WaterBbl,
    decimal GasMscf,
    decimal? TubingPressurePsi,
    decimal DeferredOilBbl,
    string? Remarks,
    ReportStatus Status,
    string? RejectionReason,
    int CreatedById,
    string CreatedBy,
    DateTime? SubmittedAt,
    string? ReviewedBy,
    DateTime? ReviewedAt,
    uint Version,
    IReadOnlyList<DowntimeResponse> DowntimeEvents);

public record AuditResponse(string Action, string? Details, string User, DateTime CreatedAt);
