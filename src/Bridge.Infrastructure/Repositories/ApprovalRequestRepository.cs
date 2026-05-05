using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Domain.Enums;
using Bridge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Bridge.Infrastructure.Repositories;

public class ApprovalRequestRepository : IApprovalRequestRepository
{
    private readonly BridgeDbContext _db;

    public ApprovalRequestRepository(BridgeDbContext db) => _db = db;

    public async Task<ApprovalRequest?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.ApprovalRequests.FirstOrDefaultAsync(r => r.Id == id, ct);

    public async Task<ApprovalRequest?> GetByCorrelationIdAsync(string correlationId, Guid agentClientId, CancellationToken ct)
        => await _db.ApprovalRequests.FirstOrDefaultAsync(
            r => r.CorrelationId == correlationId && r.AgentClientId == agentClientId, ct);

    public async Task<List<ApprovalRequest>> GetPendingByUserAsync(Guid userId, CancellationToken ct)
        => await _db.ApprovalRequests
            .Include(r => r.AgentClient)
            .Where(r => r.AgentClient.UserId == userId &&
                (r.Status == RequestStatus.Pending ||
                 r.Status == RequestStatus.Delivered ||
                 r.Status == RequestStatus.Seen))
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

    public async Task<List<ApprovalRequest>> GetByAgentClientAsync(
        Guid agentClientId, int page, int pageSize, CancellationToken ct)
        => await _db.ApprovalRequests
            .Where(r => r.AgentClientId == agentClientId)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public async Task<List<ApprovalRequest>> GetHistoryByUserAsync(
        Guid userId, int page, int pageSize, CancellationToken ct)
        => await _db.ApprovalRequests
            .Include(r => r.AgentClient)
            .Where(r => r.AgentClient.UserId == userId)
            .OrderByDescending(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

    public async Task<List<ApprovalRequest>> GetExpiredPendingRequestsAsync(CancellationToken ct)
        => await _db.ApprovalRequests
            .Where(r => (r.Status == RequestStatus.Pending ||
                         r.Status == RequestStatus.Delivered ||
                         r.Status == RequestStatus.Seen) &&
                        r.ExpiresAt <= DateTime.UtcNow)
            .ToListAsync(ct);

    public async Task<ApprovalRequest> CreateAsync(ApprovalRequest request, CancellationToken ct)
    {
        _db.ApprovalRequests.Add(request);
        await _db.SaveChangesAsync(ct);
        return request;
    }

    public async Task UpdateAsync(ApprovalRequest request, CancellationToken ct)
    {
        _db.ApprovalRequests.Update(request);
        await _db.SaveChangesAsync(ct);
    }
}
