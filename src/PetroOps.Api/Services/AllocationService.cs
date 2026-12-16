using System.Globalization;
using Microsoft.EntityFrameworkCore;
using PetroOps.Api.Common;
using PetroOps.Api.Data;
using PetroOps.Api.Domain;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;

namespace PetroOps.Api.Services;

public class AllocationService(AppDbContext db, AuditService audit, SiteClock clock)
{
    // Illustrative limits. A real site takes them from its metering agreement.
    private const decimal MinFactor = 0.95m;
    private const decimal MaxFactor = 1.05m;

    public async Task<List<AllocationResponse>> GetAsync(
        int? fieldId, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var query = db.FieldAllocations.AsNoTracking();

        if (fieldId.HasValue)
            query = query.Where(a => a.FieldId == fieldId);

        if (from.HasValue)
            query = query.Where(a => a.ProductionDate >= from);

        if (to.HasValue)
            query = query.Where(a => a.ProductionDate <= to);

        return await Project(query
                .OrderByDescending(a => a.ProductionDate)
                .ThenBy(a => a.Field.Name)
                .Take(100))
            .ToListAsync(ct);
    }

    /// <summary>Calculates the allocation, or recalculates it when the meter value is corrected.</summary>
    public async Task<AllocationResponse> RunAsync(
        RunAllocationRequest request, int userId, CancellationToken ct)
    {
        var date = request.ProductionDate!.Value;
        var metered = Math.Round(request.MeteredOilBbl, 2, MidpointRounding.AwayFromZero);

        if (!await db.Fields.AnyAsync(f => f.Id == request.FieldId, ct))
            throw new NotFoundException("Field not found.");

        var volumes = await GetApprovedVolumesAsync(request.FieldId, date, ct);
        var result = AllocationCalculator.Allocate(metered, volumes);

        var allocation = await db.FieldAllocations
            .Include(a => a.Lines)
            .FirstOrDefaultAsync(a => a.FieldId == request.FieldId && a.ProductionDate == date, ct);

        var key = $"{request.FieldId}:{date:yyyy-MM-dd}";

        if (allocation is null)
        {
            allocation = new FieldAllocation { FieldId = request.FieldId, ProductionDate = date };
            db.FieldAllocations.Add(allocation);
            audit.Add(nameof(FieldAllocation), key, "Calculated", userId,
                string.Create(CultureInfo.InvariantCulture, $"metered {metered:0.##} bbl"));
        }
        else
        {
            audit.Add(nameof(FieldAllocation), key, "Recalculated", userId,
                string.Create(CultureInfo.InvariantCulture,
                    $"metered {allocation.MeteredOilBbl:0.##} -> {metered:0.##} bbl"));
        }

        allocation.MeteredOilBbl = metered;
        allocation.TheoreticalOilBbl = result.TheoreticalOilBbl;
        allocation.AllocationFactor = result.Factor;
        allocation.CalculatedById = userId;
        allocation.CalculatedAt = clock.UtcNow;

        var existing = allocation.Lines.ToDictionary(l => l.WellId);

        foreach (var volume in volumes)
        {
            if (!existing.TryGetValue(volume.WellId, out var line))
            {
                line = new AllocationLine { WellId = volume.WellId };
                allocation.Lines.Add(line);
            }

            line.TheoreticalOilBbl = volume.OilBbl;
            line.AllocatedOilBbl = result.Lines.Single(l => l.WellId == volume.WellId).OilBbl;
        }

        await db.SaveChangesAsync(ct);

        return await Project(db.FieldAllocations.AsNoTracking().Where(a => a.Id == allocation.Id))
            .SingleAsync(ct);
    }

    private async Task<List<WellVolume>> GetApprovedVolumesAsync(
        int fieldId, DateOnly date, CancellationToken ct)
    {
        var reports = await db.ProductionReports
            .AsNoTracking()
            .Where(r => r.Well.FieldId == fieldId && r.ReportDate == date)
            .Select(r => new { r.WellId, r.Well.Code, r.OilBbl, r.Status })
            .ToListAsync(ct);

        var activeWells = await db.Wells
            .AsNoTracking()
            .Where(w => w.FieldId == fieldId
                && w.Status == WellStatus.Active
                && w.OnStreamDate <= date)
            .Select(w => w.Code)
            .ToListAsync(ct);

        var approved = reports.Where(r => r.Status == ReportStatus.Approved).ToList();

        var blocking = activeWells
            .Concat(reports.Select(r => r.Code))
            .Except(approved.Select(r => r.Code))
            .Order()
            .ToList();

        if (blocking.Count > 0)
            throw new BusinessRuleException(
                $"Every active well needs an approved report first. Still open: {string.Join(", ", blocking)}.");

        if (approved.Count == 0)
            throw new BusinessRuleException("There are no approved reports for this field and date.");

        return approved.Select(r => new WellVolume(r.WellId, r.OilBbl)).ToList();
    }

    private static IQueryable<AllocationResponse> Project(IQueryable<FieldAllocation> query) =>
        query.Select(a => new AllocationResponse(
            a.Id, a.FieldId, a.Field.Name, a.ProductionDate,
            a.MeteredOilBbl, a.TheoreticalOilBbl, a.AllocationFactor,
            a.AllocationFactor >= MinFactor && a.AllocationFactor <= MaxFactor,
            a.CalculatedBy.FullName, a.CalculatedAt,
            a.Lines
                .OrderBy(l => l.Well.Code)
                .Select(l => new AllocationLineResponse(
                    l.WellId, l.Well.Code, l.TheoreticalOilBbl, l.AllocatedOilBbl))
                .ToList()));
}
