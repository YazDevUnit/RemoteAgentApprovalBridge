using Bridge.Domain.Entities;

namespace Bridge.Application.Interfaces;

public interface IAuditLogRepository
{
    Task CreateAsync(AuditLog log, CancellationToken ct = default);
    Task<List<AuditLog>> GetByEntityAsync(string entityType, Guid entityId, int page, int pageSize, CancellationToken ct = default);
}
