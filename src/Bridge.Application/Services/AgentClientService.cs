using Bridge.Application.DTOs.Requests;
using Bridge.Application.DTOs.Responses;
using Bridge.Application.Exceptions;
using Bridge.Application.Interfaces;
using Bridge.Domain.Entities;
using Bridge.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Bridge.Application.Services;

public class AgentClientService
{
    private readonly IAgentClientRepository _agentRepo;
    private readonly IApiKeyService _apiKeyService;
    private readonly IAuditLogRepository _auditRepo;
    private readonly ILogger<AgentClientService> _logger;

    public AgentClientService(
        IAgentClientRepository agentRepo,
        IApiKeyService apiKeyService,
        IAuditLogRepository auditRepo,
        ILogger<AgentClientService> logger)
    {
        _agentRepo = agentRepo;
        _apiKeyService = apiKeyService;
        _auditRepo = auditRepo;
        _logger = logger;
    }

    public async Task<AgentClientResponse> CreateAgentClientAsync(
        Guid userId, CreateAgentClientDto dto, CancellationToken ct)
    {
        var (rawKey, hash, prefix) = _apiKeyService.GenerateApiKey();

        var client = new AgentClient
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = dto.Name,
            MachineName = dto.MachineName,
            ApiKeyHash = hash,
            ApiKeyPrefix = prefix,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _agentRepo.CreateAsync(client, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.AgentClientCreated,
            EntityType = nameof(AgentClient),
            EntityId = client.Id,
            UserId = userId,
            Message = $"Agent client '{client.Name}' created for machine '{client.MachineName}'",
            CreatedAt = DateTime.UtcNow
        }, ct);

        _logger.LogInformation("Agent client {Name} created by user {UserId}", client.Name, userId);

        return new AgentClientResponse
        {
            Id = client.Id,
            Name = client.Name,
            MachineName = client.MachineName,
            ApiKeyPrefix = client.ApiKeyPrefix,
            IsActive = client.IsActive,
            CreatedAt = client.CreatedAt,
            RawApiKey = rawKey
        };
    }

    public async Task<List<AgentClientResponse>> GetAgentClientsAsync(Guid userId, CancellationToken ct)
    {
        var clients = await _agentRepo.GetByUserAsync(userId, ct);
        return clients.Select(c => new AgentClientResponse
        {
            Id = c.Id,
            Name = c.Name,
            MachineName = c.MachineName,
            ApiKeyPrefix = c.ApiKeyPrefix,
            IsActive = c.IsActive,
            CreatedAt = c.CreatedAt,
            LastSeenAt = c.LastSeenAt
        }).ToList();
    }

    public async Task<AgentClientResponse> RotateApiKeyAsync(Guid clientId, Guid userId, CancellationToken ct)
    {
        var client = await _agentRepo.GetByIdAsync(clientId, ct)
            ?? throw new NotFoundException("AgentClient", clientId);

        if (client.UserId != userId)
            throw new ForbiddenException("You do not own this agent client.");

        var (rawKey, hash, prefix) = _apiKeyService.GenerateApiKey();
        client.ApiKeyHash = hash;
        client.ApiKeyPrefix = prefix;

        await _agentRepo.UpdateAsync(client, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.ApiKeyRotated,
            EntityType = nameof(AgentClient),
            EntityId = client.Id,
            UserId = userId,
            Message = $"API key rotated for agent client '{client.Name}'",
            CreatedAt = DateTime.UtcNow
        }, ct);

        _logger.LogInformation("API key rotated for agent {Name} by user {UserId}", client.Name, userId);

        return new AgentClientResponse
        {
            Id = client.Id,
            Name = client.Name,
            MachineName = client.MachineName,
            ApiKeyPrefix = client.ApiKeyPrefix,
            IsActive = client.IsActive,
            CreatedAt = client.CreatedAt,
            RawApiKey = rawKey
        };
    }

    public async Task DeactivateAsync(Guid clientId, Guid userId, CancellationToken ct)
    {
        var client = await _agentRepo.GetByIdAsync(clientId, ct)
            ?? throw new NotFoundException("AgentClient", clientId);

        if (client.UserId != userId)
            throw new ForbiddenException("You do not own this agent client.");

        client.IsActive = false;
        await _agentRepo.UpdateAsync(client, ct);

        await _auditRepo.CreateAsync(new AuditLog
        {
            Id = Guid.NewGuid(),
            EventType = AuditEventType.AgentClientDeactivated,
            EntityType = nameof(AgentClient),
            EntityId = client.Id,
            UserId = userId,
            Message = $"Agent client '{client.Name}' deactivated",
            CreatedAt = DateTime.UtcNow
        }, ct);
    }

    public async Task<AgentClient?> ValidateApiKeyAsync(string rawApiKey, CancellationToken ct)
    {
        var hash = _apiKeyService.HashApiKey(rawApiKey);
        var client = await _agentRepo.GetByApiKeyHashAsync(hash, ct);

        if (client == null || !client.IsActive)
            return null;

        client.LastSeenAt = DateTime.UtcNow;
        await _agentRepo.UpdateAsync(client, ct);

        return client;
    }
}
