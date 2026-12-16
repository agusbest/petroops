using System.Globalization;
using System.Linq.Expressions;
using System.Text;
using Microsoft.EntityFrameworkCore;
using PetroOps.Api.Common;
using PetroOps.Api.Data;
using PetroOps.Api.Domain;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;

namespace PetroOps.Api.Services;

public class ReportService(AppDbContext db, AuditService audit, SiteClock clock)
{
    private const int MaxExportRows = 10_000;

    private static readonly Expression<Func<ProductionReport, ReportListItem>> ToListItem = r =>
        new ReportListItem(
            r.Id, r.ReportDate, r.WellId, r.Well.Code, r.Well.Field.Name,
            r.HoursOnline, r.GrossLiquidBbl, r.WaterCutPercent, r.OilBbl, r.WaterBbl,
            r.GasMscf, r.DeferredOilBbl, r.Status, r.CreatedById, r.CreatedBy.FullName);

    public async Task<PagedResult<ReportListItem>> GetAsync(
        ReportFilter filter, int page, int pageSize, CancellationToken ct)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = ApplyFilter(filter);
        var total = await query.CountAsync(ct);
        var items = await Sort(query)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToListItem)
            .ToListAsync(ct);

        return new PagedResult<ReportListItem>(items, page, pageSize, total);
    }

    public async Task<ReportDetail> GetByIdAsync(int id, CancellationToken ct) =>
        await db.ProductionReports
            .AsNoTracking()
            .Where(r => r.Id == id)
            .Select(r => new ReportDetail(
                r.Id, r.ReportDate, r.WellId, r.Well.Code, r.Well.Field.Name,
                r.HoursOnline, r.GrossLiquidBbl, r.WaterCutPercent, r.OilBbl, r.WaterBbl,
                r.GasMscf, r.TubingPressurePsi, r.DeferredOilBbl, r.Remarks,
                r.Status, r.RejectionReason, r.CreatedById, r.CreatedBy.FullName, r.SubmittedAt,
                r.ReviewedBy == null ? null : r.ReviewedBy.FullName, r.ReviewedAt, r.Version,
                r.DowntimeEvents
                    .OrderBy(d => d.Id)
                    .Select(d => new DowntimeResponse(
                        d.Category, d.Hours, d.DeferredOilBbl, d.Description))
                    .ToList()))
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Report not found.");

    public async Task<List<AuditResponse>> GetHistoryAsync(int id, CancellationToken ct)
    {
        if (!await db.ProductionReports.AnyAsync(r => r.Id == id, ct))
            throw new NotFoundException("Report not found.");

        return await audit.GetAsync(nameof(ProductionReport), id.ToString(), ct);
    }

    public async Task<ReportDetail> CreateAsync(
        SaveReportRequest request, int userId, CancellationToken ct)
    {
        var report = new ProductionReport { CreatedById = userId, CreatedAt = clock.UtcNow };
        await ApplyAsync(report, request, ct);
        db.ProductionReports.Add(report);

        // The audit entry needs the generated id, so both saves share one transaction
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.SaveChangesAsync(ct);
        Log(report, "Created", userId, Summary(report));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        return await GetByIdAsync(report.Id, ct);
    }

    public async Task<ReportDetail> UpdateAsync(
        int id, SaveReportRequest request, int userId, CancellationToken ct)
    {
        if (request.Version is null)
            throw new BusinessRuleException("Version is required when updating a report.");

        var report = await FindAsync(id, ct);
        report.EnsureCanBeChangedBy(userId);

        // Fails with 409 if the row changed after the client read it
        db.Entry(report).Property(r => r.Version).OriginalValue = request.Version.Value;

        var before = Summary(report);
        await ApplyAsync(report, request, ct);
        Log(report, "Updated", userId, $"{before} -> {Summary(report)}");
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    public async Task DeleteAsync(int id, int userId, CancellationToken ct)
    {
        var report = await FindAsync(id, ct);
        report.EnsureCanBeChangedBy(userId);

        db.ProductionReports.Remove(report);
        Log(report, "Deleted", userId, Summary(report));
        await db.SaveChangesAsync(ct);
    }

    public Task<ReportDetail> SubmitAsync(int id, int userId, CancellationToken ct) =>
        ChangeStatusAsync(id, userId, "Submitted", null,
            r => r.Submit(userId, clock.UtcNow), ct);

    public Task<ReportDetail> ApproveAsync(int id, int userId, CancellationToken ct) =>
        ChangeStatusAsync(id, userId, "Approved", null,
            r => r.Approve(userId, clock.UtcNow), ct);

    public Task<ReportDetail> RejectAsync(
        int id, string reason, int userId, CancellationToken ct) =>
        ChangeStatusAsync(id, userId, "Rejected", reason,
            r => r.Reject(userId, reason, clock.UtcNow), ct);

    public async Task<string> ExportCsvAsync(ReportFilter filter, CancellationToken ct)
    {
        var query = ApplyFilter(filter);

        if (await query.CountAsync(ct) > MaxExportRows)
            throw new BusinessRuleException(
                $"The export is limited to {MaxExportRows:N0} rows. Choose a shorter period.");

        var rows = await Sort(query).Select(ToListItem).ToListAsync(ct);

        var csv = new StringBuilder(
            "Date,Field,Well,HoursOnline,GrossBbl,WaterCutPct,OilBbl,WaterBbl,GasMscf,DeferredOilBbl,Status\n");

        foreach (var r in rows)
            csv.Append(CultureInfo.InvariantCulture,
                $"{r.ReportDate:yyyy-MM-dd},{Text(r.FieldName)},{Text(r.WellCode)},{r.HoursOnline},{r.GrossLiquidBbl},{r.WaterCutPercent},{r.OilBbl},{r.WaterBbl},{r.GasMscf},{r.DeferredOilBbl},{r.Status}\n");

        return csv.ToString();
    }

    private async Task<ReportDetail> ChangeStatusAsync(
        int id, int userId, string action, string? details,
        Action<ProductionReport> change, CancellationToken ct)
    {
        var report = await FindAsync(id, ct);
        change(report);
        Log(report, action, userId, details);
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    private async Task ApplyAsync(
        ProductionReport report, SaveReportRequest request, CancellationToken ct)
    {
        var date = request.ReportDate!.Value;
        var well = await db.Wells.FindAsync([request.WellId], ct)
            ?? throw new NotFoundException("Well not found.");

        if (well.Status == WellStatus.Abandoned)
            throw new BusinessRuleException("An abandoned well cannot have new reports.");

        if (date > clock.Today)
            throw new BusinessRuleException("The report date cannot be in the future.");

        if (date < well.OnStreamDate)
            throw new BusinessRuleException(
                $"Well {well.Code} came on stream on {well.OnStreamDate:yyyy-MM-dd}.");

        if (await db.FieldAllocations.AnyAsync(
            a => a.FieldId == well.FieldId && a.ProductionDate == date, ct))
            throw new BusinessRuleException(
                "Production for this field and date has already been allocated.");

        if (await db.ProductionReports.AnyAsync(
            r => r.WellId == well.Id && r.ReportDate == date && r.Id != report.Id, ct))
            throw new ConflictException($"Well {well.Code} already has a report for {date:yyyy-MM-dd}.");

        // The database keeps two decimals, so every check uses the same precision
        var hoursOnline = Round(request.HoursOnline);
        var gross = Round(request.GrossLiquidBbl);
        var waterCut = Round(request.WaterCutPercent);
        var downtimes = request.DowntimeEvents
            .Select(d => new DowntimeEvent
            {
                Category = d.Category,
                Hours = Round(d.Hours),
                DeferredOilBbl = ProductionCalculator.DeferredOil(
                    well.PotentialOilBopd, Round(d.Hours)),
                Description = Clean(d.Description)
            })
            .ToList();

        ProductionCalculator.EnsureHoursBalance(hoursOnline, downtimes.Select(d => d.Hours), gross);
        var (oil, water) = ProductionCalculator.SplitLiquid(gross, waterCut);

        report.WellId = well.Id;
        report.ReportDate = date;
        report.HoursOnline = hoursOnline;
        report.GrossLiquidBbl = gross;
        report.WaterCutPercent = waterCut;
        report.OilBbl = oil;
        report.WaterBbl = water;
        report.GasMscf = Round(request.GasMscf);
        report.TubingPressurePsi = request.TubingPressurePsi is { } psi ? Round(psi) : null;
        report.DeferredOilBbl = downtimes.Sum(d => d.DeferredOilBbl);
        report.Remarks = Clean(request.Remarks);
        report.UpdatedAt = clock.UtcNow;

        report.DowntimeEvents.Clear();
        foreach (var downtime in downtimes)
            report.DowntimeEvents.Add(downtime);
    }

    private IQueryable<ProductionReport> ApplyFilter(ReportFilter filter)
    {
        var query = db.ProductionReports.AsNoTracking();

        if (filter.FieldId.HasValue)
            query = query.Where(r => r.Well.FieldId == filter.FieldId);

        if (filter.WellId.HasValue)
            query = query.Where(r => r.WellId == filter.WellId);

        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status);

        if (filter.From.HasValue)
            query = query.Where(r => r.ReportDate >= filter.From);

        if (filter.To.HasValue)
            query = query.Where(r => r.ReportDate <= filter.To);

        return query;
    }

    private static IQueryable<ProductionReport> Sort(IQueryable<ProductionReport> query) =>
        query.OrderByDescending(r => r.ReportDate).ThenBy(r => r.Well.Code);

    private async Task<ProductionReport> FindAsync(int id, CancellationToken ct) =>
        await db.ProductionReports
            .Include(r => r.DowntimeEvents)
            .FirstOrDefaultAsync(r => r.Id == id, ct)
        ?? throw new NotFoundException("Report not found.");

    private void Log(ProductionReport report, string action, int userId, string? details) =>
        audit.Add(nameof(ProductionReport), report.Id.ToString(), action, userId, details);

    private static string Summary(ProductionReport r) =>
        string.Create(CultureInfo.InvariantCulture,
            $"well {r.WellId}, {r.ReportDate:yyyy-MM-dd}, {r.HoursOnline:0.##} h, gross {r.GrossLiquidBbl:0.##} bbl, WC {r.WaterCutPercent:0.##}%, oil {r.OilBbl:0.##} bbl");

    private static decimal Round(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string? Clean(string? text) =>
        string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>Quotes text and stops Excel from running a cell that starts like a formula.</summary>
    private static string Text(string value)
    {
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            value = "'" + value;

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
