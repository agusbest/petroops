using Microsoft.EntityFrameworkCore;
using PetroOps.Api.Common;
using PetroOps.Api.Data;
using PetroOps.Api.DTOs;
using PetroOps.Api.Models;

namespace PetroOps.Api.Services;

public class AuditService(AppDbContext db, SiteClock clock)
{
    /// <summary>Queues an entry. It is saved together with the change it describes.</summary>
    public void Add(string entity, string key, string action, int userId, string? details = null) =>
        db.AuditLogs.Add(new AuditLog
        {
            EntityName = entity,
            EntityKey = key,
            Action = action,
            Details = details,
            UserId = userId,
            CreatedAt = clock.UtcNow
        });

    public Task<List<AuditResponse>> GetAsync(string entity, string key, CancellationToken ct) =>
        db.AuditLogs
            .AsNoTracking()
            .Where(a => a.EntityName == entity && a.EntityKey == key)
            .OrderBy(a => a.Id)
            .Select(a => new AuditResponse(a.Action, a.Details, a.User.FullName, a.CreatedAt))
            .ToListAsync(ct);
}
