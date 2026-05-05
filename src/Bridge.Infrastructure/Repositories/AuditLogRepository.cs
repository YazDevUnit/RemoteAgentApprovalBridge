using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Bridge.Infrastructure.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly BridgeDbContext _db;

    public AuditLogRepository(BridgeDbContext db) => _db = db;

    public async Task CreateAsync(AuditLog log, CancellationToken ct)
    {
        _db.AuditLogs.Add(log);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<AuditLog>> GetByEntityAsync(
        string entityType, Guid entityId, int page, int pageSize, CancellationToken ct)
        => await _db.AuditLogs
            .Where(a => a.EntityType == entityType && a.EntityId == entityId)
            .OrderByDescending(a => a.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);
}
