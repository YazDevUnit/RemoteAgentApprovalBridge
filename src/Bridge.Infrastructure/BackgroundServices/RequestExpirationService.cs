using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Domain.Enums;
using Bridge.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Bridge.Infrastructure.BackgroundServices;

public class RequestExpirationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<RequestExpirationService> _logger;
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(30);

    public RequestExpirationService(
        IServiceScopeFactory scopeFactory,
        ILogger<RequestExpirationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Request expiration service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessExpiredRequestsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error processing expired requests");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }

    private async Task ProcessExpiredRequestsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var requestRepo = scope.ServiceProvider.GetRequiredService<IApprovalRequestRepository>();
        var auditRepo = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        var notificationHub = scope.ServiceProvider.GetRequiredService<INotificationHub>();

        var expired = await requestRepo.GetExpiredPendingRequestsAsync(ct);

        foreach (var request in expired)
        {
            request.Expire();
            await requestRepo.UpdateAsync(request, ct);

            await auditRepo.CreateAsync(new AuditLog
            {
                Id = Guid.NewGuid(),
                EventType = AuditEventType.RequestExpired,
                EntityType = nameof(ApprovalRequest),
                EntityId = request.Id,
                AgentClientId = request.AgentClientId,
                Message = $"Request '{request.Title}' expired",
                CreatedAt = DateTime.UtcNow
            }, ct);

            _logger.LogInformation("Request {RequestId} expired", request.Id);
        }

        if (expired.Count > 0)
            _logger.LogInformation("Expired {Count} pending requests", expired.Count);
    }
}
