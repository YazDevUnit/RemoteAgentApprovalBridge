using Bridge.Application.DTOs.Requests;
using Bridge.Application.Exceptions;
using Bridge.Application.Interfaces;
using Bridge.Application.Services;
using Bridge.Domain.Entities;
using Bridge.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;

namespace Bridge.Application.Tests;

public class ApprovalRequestServiceTests
{
    private readonly Mock<IApprovalRequestRepository> _requestRepo;
    private readonly Mock<IAgentClientRepository> _agentRepo;
    private readonly Mock<IAuditLogRepository> _auditRepo;
    private readonly Mock<INotificationHub> _notificationHub;
    private readonly Mock<IPushNotificationService> _pushService;
    private readonly Mock<IMobileDeviceRepository> _deviceRepo;
    private readonly ApprovalRequestService _service;

    public ApprovalRequestServiceTests()
    {
        _requestRepo = new Mock<IApprovalRequestRepository>();
        _agentRepo = new Mock<IAgentClientRepository>();
        _auditRepo = new Mock<IAuditLogRepository>();
        _notificationHub = new Mock<INotificationHub>();
        _pushService = new Mock<IPushNotificationService>();
        _deviceRepo = new Mock<IMobileDeviceRepository>();
        var logger = new Mock<ILogger<ApprovalRequestService>>();

        _service = new ApprovalRequestService(
            _requestRepo.Object,
            _agentRepo.Object,
            _auditRepo.Object,
            _notificationHub.Object,
            _pushService.Object,
            _deviceRepo.Object,
            logger.Object);
    }

    [Fact]
    public async Task CreateRequest_WithValidAgent_ShouldCreateAndNotify()
    {
        var agentId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var agent = new AgentClient
        {
            Id = agentId, UserId = userId, Name = "TestAgent",
            MachineName = "TestMachine", IsActive = true
        };

        _agentRepo.Setup(r => r.GetByIdAsync(agentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agent);
        _requestRepo.Setup(r => r.CreateAsync(It.IsAny<ApprovalRequest>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApprovalRequest r, CancellationToken _) => r);
        _deviceRepo.Setup(r => r.GetByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<MobileDevice>());

        var dto = new CreateApprovalRequestDto
        {
            Title = "Delete files",
            Message = "Delete bin and obj",
            RequestType = RequestType.Approval,
            RiskLevel = RiskLevel.Medium
        };

        var result = await _service.CreateRequestAsync(agentId, dto, CancellationToken.None);

        result.Title.Should().Be("Delete files");
        result.Status.Should().Be(RequestStatus.Pending);
        result.AgentName.Should().Be("TestAgent");

        _requestRepo.Verify(r => r.CreateAsync(It.IsAny<ApprovalRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        _notificationHub.Verify(h => h.SendRequestCreatedAsync(userId, It.IsAny<DTOs.Responses.ApprovalRequestResponse>(), It.IsAny<CancellationToken>()), Times.Once);
        _auditRepo.Verify(a => a.CreateAsync(It.IsAny<AuditLog>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateRequest_WithInactiveAgent_ShouldThrowForbidden()
    {
        var agentId = Guid.NewGuid();
        var agent = new AgentClient { Id = agentId, IsActive = false };
        _agentRepo.Setup(r => r.GetByIdAsync(agentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agent);

        var dto = new CreateApprovalRequestDto { Title = "Test", Message = "Test" };

        var act = () => _service.CreateRequestAsync(agentId, dto, CancellationToken.None);
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task CreateRequest_WithNonExistentAgent_ShouldThrowNotFound()
    {
        _agentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((AgentClient?)null);

        var dto = new CreateApprovalRequestDto { Title = "Test", Message = "Test" };

        var act = () => _service.CreateRequestAsync(Guid.NewGuid(), dto, CancellationToken.None);
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task AnswerRequest_WithValidData_ShouldUpdate()
    {
        var requestId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var agentId = Guid.NewGuid();

        var request = new ApprovalRequest
        {
            Id = requestId,
            AgentClientId = agentId,
            Title = "Test",
            Status = RequestStatus.Pending,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5)
        };

        var agent = new AgentClient { Id = agentId, UserId = userId, Name = "Agent" };

        _requestRepo.Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _agentRepo.Setup(r => r.GetByIdAsync(agentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agent);

        var dto = new AnswerRequestDto
        {
            SelectedOption = "approve",
            AnswerText = "Go ahead"
        };

        var result = await _service.AnswerRequestAsync(requestId, userId, dto, CancellationToken.None);

        result.Status.Should().Be(RequestStatus.Answered);
        _requestRepo.Verify(r => r.UpdateAsync(It.IsAny<ApprovalRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        _notificationHub.Verify(h => h.SendRequestAnsweredAsync(agentId, requestId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AnswerRequest_ByWrongUser_ShouldThrowForbidden()
    {
        var requestId = Guid.NewGuid();
        var agentId = Guid.NewGuid();

        var request = new ApprovalRequest
        {
            Id = requestId,
            AgentClientId = agentId,
            Status = RequestStatus.Pending,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5)
        };

        var agent = new AgentClient { Id = agentId, UserId = Guid.NewGuid() };

        _requestRepo.Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _agentRepo.Setup(r => r.GetByIdAsync(agentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agent);

        var wrongUserId = Guid.NewGuid();
        var dto = new AnswerRequestDto { SelectedOption = "approve" };

        var act = () => _service.AnswerRequestAsync(requestId, wrongUserId, dto, CancellationToken.None);
        await act.Should().ThrowAsync<ForbiddenException>();
    }

    [Fact]
    public async Task AnswerRequest_WhenExpired_ShouldThrowConflict()
    {
        var requestId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var agentId = Guid.NewGuid();

        var request = new ApprovalRequest
        {
            Id = requestId,
            AgentClientId = agentId,
            Status = RequestStatus.Pending,
            ExpiresAt = DateTime.UtcNow.AddMinutes(-1) // Already expired
        };

        var agent = new AgentClient { Id = agentId, UserId = userId };

        _requestRepo.Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _agentRepo.Setup(r => r.GetByIdAsync(agentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agent);

        var dto = new AnswerRequestDto { SelectedOption = "approve" };

        var act = () => _service.AnswerRequestAsync(requestId, userId, dto, CancellationToken.None);
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task AnswerRequest_AlreadyAnswered_ShouldThrowConflict()
    {
        var requestId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var agentId = Guid.NewGuid();

        var request = new ApprovalRequest
        {
            Id = requestId,
            AgentClientId = agentId,
            Status = RequestStatus.Answered,
            ExpiresAt = DateTime.UtcNow.AddMinutes(5)
        };

        var agent = new AgentClient { Id = agentId, UserId = userId };

        _requestRepo.Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _agentRepo.Setup(r => r.GetByIdAsync(agentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(agent);

        var dto = new AnswerRequestDto { SelectedOption = "approve" };

        var act = () => _service.AnswerRequestAsync(requestId, userId, dto, CancellationToken.None);
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task CancelRequest_ByWrongAgent_ShouldThrowForbidden()
    {
        var requestId = Guid.NewGuid();
        var request = new ApprovalRequest
        {
            Id = requestId,
            AgentClientId = Guid.NewGuid(),
            Status = RequestStatus.Pending
        };

        _requestRepo.Setup(r => r.GetByIdAsync(requestId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var wrongAgentId = Guid.NewGuid();
        var act = () => _service.CancelRequestAsync(requestId, wrongAgentId, CancellationToken.None);
        await act.Should().ThrowAsync<ForbiddenException>();
    }
}
