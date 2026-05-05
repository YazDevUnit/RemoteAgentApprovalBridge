# Testing

This document describes the testing strategy, test project structure, and how to run tests for the Remote Agent Approval Bridge.

## Test Projects

| Project | Covers | Framework |
|---------|--------|-----------|
| `tests/Bridge.Api.Tests` | Controllers, middleware, auth handlers, integration | xUnit |
| `tests/Bridge.Application.Tests` | Services, business logic, DTOs | xUnit |
| `tests/Bridge.McpServer.Tests` | MCP tools, API client | xUnit |

## Running Tests

### Run All Tests

```bash
dotnet test
```

### Run a Specific Project

```bash
dotnet test tests/Bridge.Api.Tests
dotnet test tests/Bridge.Application.Tests
dotnet test tests/Bridge.McpServer.Tests
```

### Run with Verbose Output

```bash
dotnet test --verbosity detailed
```

### Run with Coverage

```bash
dotnet test --collect:"XPlat Code Coverage"
```

Coverage reports are generated in `TestResults/` within each test project.

### Filter by Test Name

```bash
dotnet test --filter "FullyQualifiedName~ApprovalRequest"
dotnet test --filter "Category=Integration"
```

## Testing Strategy

### Unit Tests

Unit tests verify individual components in isolation using mocks/fakes.

#### Application Layer Tests (`Bridge.Application.Tests`)

Focus on service classes with mocked repositories:

```csharp
public class ApprovalRequestServiceTests
{
    private readonly Mock<IApprovalRequestRepository> _mockRepo;
    private readonly Mock<INotificationHub> _mockHub;
    private readonly Mock<IAuditLogRepository> _mockAudit;
    private readonly ApprovalRequestService _service;

    public ApprovalRequestServiceTests()
    {
        _mockRepo = new Mock<IApprovalRequestRepository>();
        _mockHub = new Mock<INotificationHub>();
        _mockAudit = new Mock<IAuditLogRepository>();
        _service = new ApprovalRequestService(
            _mockRepo.Object, _mockHub.Object, _mockAudit.Object, ...);
    }

    [Fact]
    public async Task CreateRequest_ShouldSetPendingStatus()
    {
        // Arrange
        var dto = new CreateApprovalRequestDto
        {
            Title = "Test",
            Message = "Test message",
            RequestType = RequestType.Approval
        };

        // Act
        var result = await _service.CreateRequestAsync(agentId, dto, CancellationToken.None);

        // Assert
        Assert.Equal(RequestStatus.Pending, result.Status);
        _mockRepo.Verify(r => r.CreateAsync(It.IsAny<ApprovalRequest>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AnswerRequest_InTerminalState_ShouldThrow()
    {
        // Arrange - request already expired
        var request = new ApprovalRequest { Status = RequestStatus.Expired };
        _mockRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _service.AnswerRequestAsync(request.Id, userId, new AnswerRequestDto(), CancellationToken.None));
    }
}
```

#### Domain Entity Tests

Test state transition logic on `ApprovalRequest`:

```csharp
public class ApprovalRequestEntityTests
{
    [Fact]
    public void Answer_WhenPending_ShouldTransitionToAnswered()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Pending };
        request.Answer("approve", null, null);
        Assert.Equal(RequestStatus.Answered, request.Status);
        Assert.NotNull(request.AnsweredAt);
    }

    [Fact]
    public void Answer_WhenExpired_ShouldThrow()
    {
        var request = new ApprovalRequest { Status = RequestStatus.Expired };
        Assert.Throws<InvalidOperationException>(() =>
            request.Answer("approve", null, null));
    }

    [Theory]
    [InlineData(RequestStatus.Answered)]
    [InlineData(RequestStatus.Expired)]
    [InlineData(RequestStatus.Cancelled)]
    [InlineData(RequestStatus.Failed)]
    public void Expire_WhenTerminal_ShouldNotChange(RequestStatus status)
    {
        var request = new ApprovalRequest { Status = status };
        request.Expire();
        Assert.Equal(status, request.Status);
    }
}
```

#### MCP Server Tests (`Bridge.McpServer.Tests`)

Test MCP tool methods with a mocked `BridgeApiClient`:

```csharp
public class ApprovalToolsTests
{
    private readonly Mock<BridgeApiClient> _mockClient;
    private readonly ApprovalTools _tools;

    [Fact]
    public async Task RequestUserApproval_ShouldCreateAndWait()
    {
        _mockClient.Setup(c => c.CreateRequestAsync(It.IsAny<CreateApprovalRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ApprovalRequestResponse { Id = Guid.NewGuid() });

        _mockClient.Setup(c => c.WaitForResponseAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new McpToolResponse { Status = "Answered", SelectedOption = "approve" });

        var result = await _tools.RequestUserApproval("Test", "Test message");
        Assert.Contains("Answered", result);
    }
}
```

### Integration Tests

#### API Controller Tests (`Bridge.Api.Tests`)

Use `WebApplicationFactory` for in-memory integration testing:

```csharp
public class RequestsControllerTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public RequestsControllerTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                // Replace SQL Server with in-memory database
                services.RemoveAll<DbContextOptions<BridgeDbContext>>();
                services.AddDbContext<BridgeDbContext>(options =>
                    options.UseInMemoryDatabase("TestDb"));
            });
        }).CreateClient();
    }

    [Fact]
    public async Task CreateRequest_WithApiKey_ShouldReturn200()
    {
        _client.DefaultRequestHeaders.Add("X-Api-Key", "raab_test-key");
        var response = await _client.PostAsJsonAsync("/api/requests", new
        {
            Title = "Test",
            Message = "Test message"
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetPending_WithoutAuth_ShouldReturn401()
    {
        var response = await _client.GetAsync("/api/requests/pending");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
```

### What to Test

| Area | What to Verify |
|------|---------------|
| **Request creation** | Correct status, expiration time, audit log |
| **Request answering** | Status transition, answer stored, notification sent |
| **State transitions** | `Pending → Delivered → Seen → Answered` and invalid transitions throw |
| **Expiration** | Background service expires overdue requests |
| **API key auth** | Valid key authenticates; invalid/inactive key rejects |
| **JWT auth** | Valid token grants access; expired token rejects |
| **Input validation** | Max lengths, required fields, invalid enums |
| **MCP tools** | Correct API calls, response parsing, error handling |
| **SignalR** | Events dispatched to correct user groups |

## Test Dependencies

The test projects typically reference these packages:

```xml
<PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.*" />
<PackageReference Include="xunit" Version="2.*" />
<PackageReference Include="xunit.runner.visualstudio" Version="2.*" />
<PackageReference Include="Moq" Version="4.*" />
<PackageReference Include="FluentAssertions" Version="7.*" />
<PackageReference Include="Microsoft.AspNetCore.Mvc.Testing" Version="9.*" />
<PackageReference Include="Microsoft.EntityFrameworkCore.InMemory" Version="9.*" />
```

## Continuous Integration

Tests should run on every commit/PR. Example GitHub Actions workflow:

```yaml
name: Tests
on: [push, pull_request]
jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '9.0.x'
      - run: dotnet restore
      - run: dotnet build --no-restore
      - run: dotnet test --no-build --verbosity normal
```
