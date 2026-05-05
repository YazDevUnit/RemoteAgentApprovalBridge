using Bridge.Domain.Entities;

namespace Bridge.Application.Interfaces;

public interface IApprovalRequestRepository
{
    Task<ApprovalRequest?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ApprovalRequest?> GetByCorrelationIdAsync(string correlationId, Guid agentClientId, CancellationToken ct = default);
    Task<List<ApprovalRequest>> GetPendingByUserAsync(Guid userId, CancellationToken ct = default);
    Task<List<ApprovalRequest>> GetByAgentClientAsync(Guid agentClientId, int page, int pageSize, CancellationToken ct = default);
    Task<List<ApprovalRequest>> GetHistoryByUserAsync(Guid userId, int page, int pageSize, CancellationToken ct = default);
    Task<List<ApprovalRequest>> GetExpiredPendingRequestsAsync(CancellationToken ct = default);
    Task<ApprovalRequest> CreateAsync(ApprovalRequest request, CancellationToken ct = default);
    Task UpdateAsync(ApprovalRequest request, CancellationToken ct = default);
}
