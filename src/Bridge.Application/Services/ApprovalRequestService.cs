using System.Text.Json;
using Bridge.Application.DTOs.Requests;
using Bridge.Application.DTOs.Responses;
using Bridge.Application.Exceptions;
using Bridge.Application.Interfaces;
using Bridge.Domain.Constants;
using Bridge.Domain.Entities;
using Bridge.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Bridge.Application.Services;

public class ApprovalRequestService
{
    private readonly IApprovalRequestRepository _requestRepo;
    private readonly IAgentClientRepository _agentRepo;
    private readonly IAuditLogRepository _auditRepo;
    private readonly INotificationHub _notificationHub;
    private readonly IPushNotificationService _pushService;
    private readonly IMobileDeviceRepository _deviceRepo;
    private readonly ILogger<ApprovalRequestService> _logger;

    public ApprovalRequestService(
        IApprovalRequestRepository requestRepo,
        IAgentClientRepository agentRepo,
        IAuditLogRepository auditRepo,
        INotificationHub notificationHub,
        IPushNotificationService pushService,
        IMobileDeviceRepository deviceRepo,
        ILogger<ApprovalRequestService> logger)
    {
        _requestRepo = requestRepo;
        _agentRepo = agentRepo;
        _auditRepo = auditRepo;
        _notificationHub = notificationHub;
        _pushService = pushService;
        _deviceRepo = deviceRepo;
        _logger = logger;
    }

    public async Task<ApprovalRequestResponse> CreateRequestAsync(
        Guid agentClientId, CreateApprovalRequestDto dto, CancellationToken ct)
    {
        var agent = await _agentRepo.GetByIdAsync(agentClientId, ct)
            ?? throw new NotFoundException("AgentClient", agentClientId);

        if (!agent.IsActive)
            throw new ForbiddenException("Agent client is deactivated.");

        var timeoutSeconds = Math.Clamp(dto.TimeoutSeconds,
            AppConstants.MinTimeoutSeconds, AppConstants.MaxTimeoutSeconds);

        var request = new ApprovalRequest
        {
            Id = Guid.NewGuid(),
            AgentClientId = agentClientId,
            CorrelationId = dto.CorrelationId ?? Guid.NewGuid().ToString("N"),
            RequestType = dto.RequestType,
            Title = dto.Title.Length > AppConstants.MaxTitleLength
                ? dto.Title[..AppConstants.MaxTitleLength] : dto.Title,
            Message = dto.Message.Length > AppConstants.MaxMessageLength
                ? dto.Message[..AppConstants.MaxMessageLength] : dto.Message,
            ContextJson = dto.Context != null ? JsonSerializer.Serialize(dto.Context) : null,
            OptionsJson = dto.Options != null ? JsonSerializer.Serialize(dto.Options) : null,
            RecommendedOption = dto.RecommendedOption,
            DefaultOption = dto.DefaultOption,
            RiskLevel = dto.RiskLevel,
            Status = RequestStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddSeconds(timeoutSeconds)
        };

        await _requestRepo.CreateAsync(request, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.RequestCreated,
            EntityType = nameof(ApprovalRequest),
            EntityId = request.Id,
            AgentClientId = agentClientId,
            Message = $"Request '{request.Title}' created by agent '{agent.Name}'",
            CreatedAt = DateTime.UtcNow
        }, ct);

        var response = MapToResponse(request, agent);

        await _notificationHub.SendRequestCreatedAsync(agent.UserId, response, ct);

        _ = Task.Run(async () =>
        {
            try
            {
                var devices = await _deviceRepo.GetByUserAsync(agent.UserId, CancellationToken.None);
                foreach (var device in devices.Where(d => d.IsActive && d.PushToken != null))
                {
                    await _pushService.SendAsync(device.PushToken!,
                        $"[{request.RiskLevel}] {request.Title}",
                        request.Message, CancellationToken.None);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send push notifications for request {RequestId}", request.Id);
            }
        }, CancellationToken.None);

        _logger.LogInformation("Created approval request {RequestId} for agent {AgentName}",
            request.Id, agent.Name);

        return response;
    }

    public async Task<ApprovalRequestResponse> GetRequestAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _requestRepo.GetByIdAsync(requestId, ct)
            ?? throw new NotFoundException("ApprovalRequest", requestId);

        var agent = await _agentRepo.GetByIdAsync(request.AgentClientId, ct);
        return MapToResponse(request, agent);
    }

    public async Task<List<ApprovalRequestResponse>> GetPendingRequestsAsync(Guid userId, CancellationToken ct)
    {
        var requests = await _requestRepo.GetPendingByUserAsync(userId, ct);
        var responses = new List<ApprovalRequestResponse>();

        foreach (var request in requests)
        {
            var agent = await _agentRepo.GetByIdAsync(request.AgentClientId, ct);
            responses.Add(MapToResponse(request, agent));
        }

        return responses;
    }

    public async Task<List<ApprovalRequestResponse>> GetHistoryAsync(Guid userId, int page, int pageSize, CancellationToken ct)
    {
        var requests = await _requestRepo.GetHistoryByUserAsync(userId, page, pageSize, ct);
        var responses = new List<ApprovalRequestResponse>();

        foreach (var request in requests)
        {
            var agent = await _agentRepo.GetByIdAsync(request.AgentClientId, ct);
            responses.Add(MapToResponse(request, agent));
        }

        return responses;
    }

    public async Task<ApprovalRequestResponse> AnswerRequestAsync(
        Guid requestId, Guid userId, AnswerRequestDto dto, CancellationToken ct)
    {
        var request = await _requestRepo.GetByIdAsync(requestId, ct)
            ?? throw new NotFoundException("ApprovalRequest", requestId);

        var agent = await _agentRepo.GetByIdAsync(request.AgentClientId, ct)
            ?? throw new NotFoundException("AgentClient", request.AgentClientId);

        if (agent.UserId != userId)
            throw new ForbiddenException("You do not own this request.");

        if (!request.CanBeAnswered)
            throw new ConflictException($"Request cannot be answered in status '{request.Status}'.");

        if (request.ExpiresAt < DateTime.UtcNow)
        {
            request.Expire();
            await _requestRepo.UpdateAsync(request, ct);
            throw new ConflictException("Request has expired.");
        }

        var answerJson = JsonSerializer.Serialize(new
        {
            selectedOption = dto.SelectedOption,
            answerText = dto.AnswerText,
            extraInstruction = dto.ExtraInstruction
        });

        request.Answer(dto.SelectedOption, dto.AnswerText, answerJson);
        await _requestRepo.UpdateAsync(request, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.RequestAnswered,
            EntityType = nameof(ApprovalRequest),
            EntityId = request.Id,
            UserId = userId,
            Message = $"Request '{request.Title}' answered with '{dto.SelectedOption}'",
            CreatedAt = DateTime.UtcNow
        }, ct);

        await _notificationHub.SendRequestAnsweredAsync(request.AgentClientId, request.Id, ct);

        _logger.LogInformation("Request {RequestId} answered by user {UserId}", requestId, userId);

        return MapToResponse(request, agent);
    }

    public async Task MarkDeliveredAsync(Guid requestId, CancellationToken ct)
    {
        var request = await _requestRepo.GetByIdAsync(requestId, ct);
        if (request == null) return;

        request.MarkDelivered();
        await _requestRepo.UpdateAsync(request, ct);
    }

    public async Task MarkSeenAsync(Guid requestId, Guid userId, CancellationToken ct)
    {
        var request = await _requestRepo.GetByIdAsync(requestId, ct)
            ?? throw new NotFoundException("ApprovalRequest", requestId);

        var agent = await _agentRepo.GetByIdAsync(request.AgentClientId, ct);
        if (agent?.UserId != userId)
            throw new ForbiddenException("You do not own this request.");

        request.MarkSeen();
        await _requestRepo.UpdateAsync(request, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.RequestSeen,
            EntityType = nameof(ApprovalRequest),
            EntityId = request.Id,
            UserId = userId,
            Message = $"Request '{request.Title}' seen by user",
            CreatedAt = DateTime.UtcNow
        }, ct);
    }

    public async Task<ApprovalRequestResponse> CancelRequestAsync(
        Guid requestId, Guid agentClientId, CancellationToken ct)
    {
        var request = await _requestRepo.GetByIdAsync(requestId, ct)
            ?? throw new NotFoundException("ApprovalRequest", requestId);

        if (request.AgentClientId != agentClientId)
            throw new ForbiddenException("This request does not belong to your agent client.");

        if (request.IsTerminal)
            throw new ConflictException($"Request cannot be cancelled in status '{request.Status}'.");

        request.Cancel();
        await _requestRepo.UpdateAsync(request, ct);

        var agent = await _agentRepo.GetByIdAsync(request.AgentClientId, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.RequestCancelled,
            EntityType = nameof(ApprovalRequest),
            EntityId = request.Id,
            AgentClientId = agentClientId,
            Message = $"Request '{request.Title}' cancelled by agent",
            CreatedAt = DateTime.UtcNow
        }, ct);

        if (agent != null)
            await _notificationHub.SendRequestUpdatedAsync(agent.UserId, MapToResponse(request, agent), ct);

        return MapToResponse(request, agent);
    }

    public async Task<McpToolResponse> WaitForResponseAsync(
        Guid requestId, int timeoutSeconds, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow.AddSeconds(timeoutSeconds);
        var pollInterval = TimeSpan.FromSeconds(2);

        while (DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
        {
            var request = await _requestRepo.GetByIdAsync(requestId, ct);
            if (request == null)
                return new McpToolResponse
                {
                    Status = "failed",
                    Message = "Request not found."
                };

            if (request.Status == RequestStatus.Answered)
            {
                return new McpToolResponse
                {
                    Status = "answered",
                    SelectedOption = request.AnswerJson != null
                        ? TryExtractField(request.AnswerJson, "selectedOption") : null,
                    AnswerText = request.AnswerText,
                    ExtraInstruction = request.AnswerJson != null
                        ? TryExtractField(request.AnswerJson, "extraInstruction") : null,
                    AnsweredAt = request.AnsweredAt,
                    RequestId = request.Id
                };
            }

            if (request.Status == RequestStatus.Expired)
            {
                return new McpToolResponse
                {
                    Status = "expired",
                    SelectedOption = request.DefaultOption,
                    DefaultOption = request.DefaultOption,
                    Message = "User did not answer before timeout.",
                    RequestId = request.Id
                };
            }

            if (request.Status == RequestStatus.Cancelled)
            {
                return new McpToolResponse
                {
                    Status = "cancelled",
                    Message = "Request was cancelled.",
                    RequestId = request.Id
                };
            }

            if (request.Status == RequestStatus.Failed)
            {
                return new McpToolResponse
                {
                    Status = "failed",
                    Message = request.ErrorMessage ?? "Request failed.",
                    RequestId = request.Id
                };
            }

            await Task.Delay(pollInterval, ct);
        }

        return new McpToolResponse
        {
            Status = "expired",
            Message = "Polling timeout reached. User did not respond.",
            RequestId = requestId
        };
    }

    private static string? TryExtractField(string json, string field)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty(field, out var prop) &&
                prop.ValueKind == JsonValueKind.String)
                return prop.GetString();
        }
        catch { }
        return null;
    }

    private static ApprovalRequestResponse MapToResponse(ApprovalRequest request, AgentClient? agent)
    {
        var remaining = (int)Math.Max(0, (request.ExpiresAt - DateTime.UtcNow).TotalSeconds);

        return new ApprovalRequestResponse
        {
            Id = request.Id,
            CorrelationId = request.CorrelationId,
            RequestType = request.RequestType,
            Title = request.Title,
            Message = request.Message,
            Context = request.ContextJson != null
                ? JsonSerializer.Deserialize<object>(request.ContextJson) : null,
            Options = request.OptionsJson != null
                ? JsonSerializer.Deserialize<List<string>>(request.OptionsJson) : null,
            RecommendedOption = request.RecommendedOption,
            DefaultOption = request.DefaultOption,
            RiskLevel = request.RiskLevel,
            Status = request.Status,
            AgentName = agent?.Name ?? "Unknown",
            MachineName = agent?.MachineName ?? "Unknown",
            CreatedAt = request.CreatedAt,
            DeliveredAt = request.DeliveredAt,
            SeenAt = request.SeenAt,
            AnsweredAt = request.AnsweredAt,
            ExpiresAt = request.ExpiresAt,
            AnswerText = request.AnswerText,
            AnswerData = request.AnswerJson != null
                ? JsonSerializer.Deserialize<object>(request.AnswerJson) : null,
            ErrorMessage = request.ErrorMessage,
            RemainingSeconds = remaining
        };
    }
}
