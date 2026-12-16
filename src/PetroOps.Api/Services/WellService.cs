using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using PetroOps.Api.Common;
using PetroOps.Api.Data;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;

namespace PetroOps.Api.Services;

public class WellService(AppDbContext db, AuditService audit, SiteClock clock)
{
    private static readonly Expression<Func<Well, WellResponse>> ToResponse = w => new WellResponse(
        w.Id, w.FieldId, w.Field.Name, w.Code, w.LiftMethod, w.Status,
        w.OnStreamDate, w.PotentialOilBopd);

    public Task<List<FieldResponse>> GetFieldsAsync(CancellationToken ct) =>
        db.Fields
            .AsNoTracking()
            .OrderBy(f => f.Name)
            .Select(f => new FieldResponse(f.Id, f.Code, f.Name, f.Location, f.Wells.Count))
            .ToListAsync(ct);

    public Task<List<WellResponse>> GetWellsAsync(
        int? fieldId, WellStatus? status, CancellationToken ct)
    {
        var query = db.Wells.AsNoTracking();

        if (fieldId.HasValue)
            query = query.Where(w => w.FieldId == fieldId);

        if (status.HasValue)
            query = query.Where(w => w.Status == status);

        return query.OrderBy(w => w.Code).Select(ToResponse).ToListAsync(ct);
    }

    public async Task<WellResponse> GetByIdAsync(int id, CancellationToken ct) =>
        await db.Wells.AsNoTracking().Where(w => w.Id == id).Select(ToResponse)
            .FirstOrDefaultAsync(ct)
        ?? throw new NotFoundException("Well not found.");

    public async Task<WellResponse> CreateAsync(
        SaveWellRequest request, int userId, CancellationToken ct)
    {
        var well = new Well { CreatedAt = clock.UtcNow };
        await ApplyAsync(well, request, ct);

        db.Wells.Add(well);
        audit.Add(nameof(Well), well.Code, "Created", userId);
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(well.Id, ct);
    }

    public async Task<WellResponse> UpdateAsync(
        int id, SaveWellRequest request, int userId, CancellationToken ct)
    {
        var well = await db.Wells.FindAsync([id], ct)
            ?? throw new NotFoundException("Well not found.");

        if (well.FieldId != request.FieldId &&
            await db.ProductionReports.AnyAsync(r => r.WellId == id, ct))
            throw new BusinessRuleException(
                "A well with production reports cannot be moved to another field.");

        var before = $"{well.Status}, {well.PotentialOilBopd:0.##} BOPD";
        await ApplyAsync(well, request, ct);

        audit.Add(nameof(Well), well.Code, "Updated", userId,
            $"{before} -> {well.Status}, {well.PotentialOilBopd:0.##} BOPD");
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(id, ct);
    }

    private async Task ApplyAsync(Well well, SaveWellRequest request, CancellationToken ct)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (!await db.Fields.AnyAsync(f => f.Id == request.FieldId, ct))
            throw new NotFoundException("Field not found.");

        if (await db.Wells.AnyAsync(w => w.Code == code && w.Id != well.Id, ct))
            throw new ConflictException($"Well code {code} already exists.");

        well.FieldId = request.FieldId;
        well.Code = code;
        well.LiftMethod = request.LiftMethod;
        well.Status = request.Status;
        well.OnStreamDate = request.OnStreamDate!.Value;
        well.PotentialOilBopd = request.PotentialOilBopd;
        well.UpdatedAt = clock.UtcNow;
    }
}
