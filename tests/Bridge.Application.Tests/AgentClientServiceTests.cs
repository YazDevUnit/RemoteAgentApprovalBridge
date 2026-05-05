using Bridge.Application.DTOs.Requests;
using Bridge.Application.Exceptions;
using Bridge.Application.Interfaces;
using Bridge.Application.Services;
using Bridge.Domain.Entities;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Bridge.Application.Tests;

public class AgentClientServiceTests
{
    private readonly Mock<IAgentClientRepository> _agentRepo;
    private readonly Mock<IApiKeyService> _apiKeyService;
    private readonly Mock<IAuditLogRepository> _auditRepo;
    private readonly AgentClientService _service;

    public AgentClientServiceTests()
    {
        _agentRepo = new Mock<IAgentClientRepository>();
        _apiKeyService = new Mock<IApiKeyService>();
        _auditRepo = new Mock<IAuditLogRepository>();
        var logger = new Mock<ILogger<AgentClientService>>();

        _service = new AgentClientService(
            _agentRepo.Object,
            _apiKeyService.Object,
            _auditRepo.Object,
            logger.Object);
    }

    [Fact]
    public async Task CreateAgentClient_ShouldReturnRawApiKey()
    {
        var userId = Guid.NewGuid();
        _apiKeyService.Setup(s => s.GenerateApiKey())
            .Returns(("raab_testkey123", "hash123", "raab_tes"));
        _agentRepo.Setup(r => r.CreateAsync(It.IsAny<AgentClient>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AgentClient c, CancellationToken _) => c);

        var dto = new CreateAgentClientDto { Name = "MyAgent", MachineName = "WORKPC" };
        var result = await _service.CreateAgentClientAsync(userId, dto, CancellationToken.None);

        result.Name.Should().Be("MyAgent");
        result.MachineName.Should().Be("WORKPC");
        result.RawApiKey.Should().Be("raab_testkey123");
        result.ApiKeyPrefix.Should().Be("raab_tes");
    }

    [Fact]
    public async Task RotateApiKey_ByWrongUser_ShouldThrowForbidden()
    {
        var clientId = Guid.NewGuid();
        var client = new AgentClient { Id = clientId, UserId = Guid.NewGuid() };

        _agentRepo.Setup(r => r.GetByIdAsync(clientId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);

        var wrongUserId = Guid.NewGuid();
        var act = () => _service.RotateApiKeyAsync(clientId, wrongUserId, CancellationToken.None);
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task ValidateApiKey_WithValidKey_ShouldReturnClient()
    {
        var client = new AgentClient
        {
            Id = Guid.NewGuid(),
            IsActive = true,
            ApiKeyHash = "hash123"
        };

        _apiKeyService.Setup(s => s.HashApiKey("raab_testkey")).Returns("hash123");
        _agentRepo.Setup(r => r.GetByApiKeyHashAsync("hash123", It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);

        var result = await _service.ValidateApiKeyAsync("raab_testkey", CancellationToken.None);
        result.Should().NotBeNull();
        result!.Id.Should().Be(client.Id);
    }

    [Fact]
    public async Task ValidateApiKey_WithInvalidKey_ShouldReturnNull()
    {
        _apiKeyService.Setup(s => s.HashApiKey("bad_key")).Returns("badhash");
        _agentRepo.Setup(r => r.GetByApiKeyHashAsync("badhash", It.IsAny<CancellationToken>()))
            .ReturnsAsync((AgentClient?)null);

        var result = await _service.ValidateApiKeyAsync("bad_key", CancellationToken.None);
        result.Should().BeNull();
    }

    [Fact]
    public async Task ValidateApiKey_WithInactiveClient_ShouldReturnNull()
    {
        var client = new AgentClient { Id = Guid.NewGuid(), IsActive = false };
        _apiKeyService.Setup(s => s.HashApiKey("key")).Returns("hash");
        _agentRepo.Setup(r => r.GetByApiKeyHashAsync("hash", It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);

        var result = await _service.ValidateApiKeyAsync("key", CancellationToken.None);
        result.Should().BeNull();
    }

    [Fact]
    public async Task Deactivate_ByWrongUser_ShouldThrowForbidden()
    {
        var clientId = Guid.NewGuid();
        var client = new AgentClient { Id = clientId, UserId = Guid.NewGuid() };

        _agentRepo.Setup(r => r.GetByIdAsync(clientId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(client);

        var act = () => _service.DeactivateAsync(clientId, Guid.NewGuid(), CancellationToken.None);
        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
