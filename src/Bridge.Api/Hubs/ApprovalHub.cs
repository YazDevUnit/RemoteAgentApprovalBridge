using Bridge.Application.DTOs.Responses;
using Bridge.Application.Interfaces;
using Bridge.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Bridge.Api.Hubs;

[Authorize]
public class ApprovalHub : Hub
{
    private readonly ILogger<ApprovalHub> _logger;

    public ApprovalHub(ILogger<ApprovalHub> logger) => _logger = logger;

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirst("sub")?.Value;
        if (userId != null)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user_{userId}");
            _logger.LogInformation("User {UserId} connected to SignalR hub", userId);
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirst("sub")?.Value;
        if (userId != null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user_{userId}");
            _logger.LogInformation("User {UserId} disconnected from SignalR hub", userId);
        }
        await base.OnDisconnectedAsync(exception);
    }
}

public class SignalRNotificationHub : INotificationHub
{
    private readonly IHubContext<ApprovalHub> _hubContext;
    private readonly ILogger<SignalRNotificationHub> _logger;

    public SignalRNotificationHub(
        IHubContext<ApprovalHub> hubContext,
        ILogger<SignalRNotificationHub> logger)
    {
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task SendRequestCreatedAsync(
        Guid userId, ApprovalRequestResponse request, CancellationToken ct)
    {
        await _hubContext.Clients.Group($"user_{userId}")
            .SendAsync(AppConstants.SignalRMethods.RequestCreated, request, ct);
        _logger.LogDebug("Sent RequestCreated to user {UserId}", userId);
    }

    public async Task SendRequestUpdatedAsync(
        Guid userId, ApprovalRequestResponse request, CancellationToken ct)
    {
        await _hubContext.Clients.Group($"user_{userId}")
            .SendAsync(AppConstants.SignalRMethods.RequestUpdated, request, ct);
    }

    public async Task SendRequestAnsweredAsync(
        Guid agentClientId, Guid requestId, CancellationToken ct)
    {
        await _hubContext.Clients.Group($"agent_{agentClientId}")
            .SendAsync(AppConstants.SignalRMethods.RequestAnswered, new { requestId }, ct);
    }

    public async Task SendRequestExpiredAsync(
        Guid userId, Guid requestId, CancellationToken ct)
    {
        await _hubContext.Clients.Group($"user_{userId}")
            .SendAsync(AppConstants.SignalRMethods.RequestExpired, new { requestId }, ct);
    }
}
