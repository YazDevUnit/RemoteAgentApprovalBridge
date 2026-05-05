using Bridge.Application.DTOs.Responses;

namespace Bridge.Application.Interfaces;

public interface INotificationHub
{
    Task SendRequestCreatedAsync(Guid userId, ApprovalRequestResponse request, CancellationToken ct = default);
    Task SendRequestUpdatedAsync(Guid userId, ApprovalRequestResponse request, CancellationToken ct = default);
    Task SendRequestAnsweredAsync(Guid agentClientId, Guid requestId, CancellationToken ct = default);
    Task SendRequestExpiredAsync(Guid userId, Guid requestId, CancellationToken ct = default);
}
