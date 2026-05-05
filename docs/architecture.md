# Architecture

This document describes the system architecture of the Remote Agent Approval Bridge, including component responsibilities, communication flows, and data models.

## System Overview

The system connects AI agents to human decision-makers through a three-tier architecture:

```mermaid
graph LR
    subgraph "AI Agent Host"
        A[AI Agent<br/>Copilot / Claude / etc.]
        M[Bridge.McpServer<br/>stdio transport]
    end

    subgraph "Backend"
        API[Bridge.Api<br/>ASP.NET Core 9]
        DB[(SQL Server)]
        BG[Expiration<br/>Background Service]
    end

    subgraph "Mobile"
        APP[.NET MAUI App]
    end

    A -- "MCP tools<br/>(stdio)" --> M
    M -- "HTTP + API Key<br/>(X-Api-Key header)" --> API
    API -- "EF Core" --> DB
    BG -- "expire requests" --> DB
    API -- "SignalR<br/>(JWT auth)" --> APP
    APP -- "REST + JWT" --> API
```

## Clean Architecture Layers

The solution follows Clean Architecture with four layers. Dependencies point inward—outer layers depend on inner layers, never the reverse.

```mermaid
graph TB
    subgraph "Outer"
        API_LAYER[Bridge.Api<br/>Controllers, Hubs, Middleware, Auth]
        MCP_LAYER[Bridge.McpServer<br/>MCP Tools, HTTP Client]
    end

    subgraph "Infrastructure"
        INFRA[Bridge.Infrastructure<br/>EF Core, Repositories, Services]
    end

    subgraph "Application"
        APP_LAYER[Bridge.Application<br/>Services, DTOs, Interfaces]
    end

    subgraph "Core"
        DOMAIN[Bridge.Domain<br/>Entities, Enums, Constants]
    end

    API_LAYER --> APP_LAYER
    API_LAYER --> INFRA
    MCP_LAYER --> APP_LAYER
    INFRA --> APP_LAYER
    APP_LAYER --> DOMAIN
```

### Bridge.Domain

Zero external dependencies. Contains:

- **Entities**: `User`, `AgentClient`, `ApprovalRequest`, `MobileDevice`, `AuditLog`
- **Enums**: `RequestType`, `RequestStatus`, `RiskLevel`, `DevicePlatform`, `AuditEventType`
- **Constants**: `AppConstants` (timeouts, limits, SignalR method names)

Key domain behavior lives on `ApprovalRequest`: state transitions (`MarkDelivered`, `MarkSeen`, `Answer`, `Expire`, `Cancel`, `Fail`) with guard clauses.

### Bridge.Application

Defines business logic and contracts:

- **Services**: `ApprovalRequestService`, `AuthService`, `AgentClientService`, `DeviceService`
- **Interfaces**: Repository contracts (`IApprovalRequestRepository`, `IUserRepository`, etc.) and service contracts (`IJwtService`, `IApiKeyService`, `IPasswordHasher`, `INotificationHub`, `IPushNotificationService`)
- **DTOs**: Request/response models for the API layer
- **Exceptions**: `NotFoundException`, `UnauthorizedException`, `ConflictException`, `ValidationException`

### Bridge.Infrastructure

Implements the contracts defined in Application:

- **EF Core**: `BridgeDbContext` with Fluent API configurations
- **Repositories**: SQL Server implementations of all repository interfaces
- **Services**: `JwtService`, `ApiKeyService`, `BcryptPasswordHasher`, `LocalPushNotificationService`
- **Background Services**: `RequestExpirationService` — polls every 30 seconds for expired requests
- **DI**: `AddInfrastructure()` extension method wires everything up

### Bridge.Api

The HTTP entry point:

- **Controllers**: `AuthController`, `RequestsController`, `AgentClientsController`, `DevicesController`
- **SignalR Hub**: `ApprovalHub` — groups clients by `user_{userId}`, sends real-time events
- **Auth Handlers**: `ApiKeyAuthenticationHandler` for the `X-Api-Key` scheme
- **Middleware**: `ExceptionHandlingMiddleware` maps domain exceptions to HTTP status codes

### Bridge.McpServer

A standalone console app that connects AI agents to the Bridge API via MCP:

- **Transport**: stdio (standard input/output)
- **Tools**: `ApprovalTools` class exposes six MCP tools
- **HTTP Client**: `BridgeApiClient` wraps calls to the Bridge API with the `X-Api-Key` header
- **Config**: `BRIDGE_API_URL` and `BRIDGE_API_KEY` environment variables

## Request Lifecycle

```mermaid
sequenceDiagram
    participant Agent as AI Agent
    participant MCP as MCP Server
    participant API as Bridge API
    participant DB as SQL Server
    participant Hub as SignalR Hub
    participant App as Mobile App

    Agent->>MCP: request_user_approval(title, message, ...)
    MCP->>API: POST /api/requests (X-Api-Key)
    API->>DB: INSERT ApprovalRequest (Status=Pending)
    API->>Hub: SendRequestCreatedAsync()
    Hub->>App: "RequestCreated" event
    API-->>MCP: 200 OK (request ID)
    MCP->>API: GET /api/requests/{id}/wait (long-poll)

    App->>API: POST /api/requests/{id}/seen (JWT)
    API->>DB: UPDATE Status=Seen

    App->>API: POST /api/requests/{id}/answer (JWT)
    API->>DB: UPDATE Status=Answered
    API->>Hub: SendRequestAnsweredAsync()

    API-->>MCP: 200 OK (answer payload)
    MCP-->>Agent: JSON result {status, selectedOption, answerText}
```

### Request States

```mermaid
stateDiagram-v2
    [*] --> Pending: Created
    Pending --> Delivered: Push notification sent
    Delivered --> Seen: User opened request
    Pending --> Seen: User opened (skip Delivered)
    Seen --> Answered: User responds
    Delivered --> Answered: User responds (skip Seen)
    Pending --> Answered: User responds directly

    Pending --> Expired: Timeout reached
    Delivered --> Expired: Timeout reached
    Seen --> Expired: Timeout reached

    Pending --> Cancelled: Agent cancels
    Delivered --> Cancelled: Agent cancels
    Seen --> Cancelled: Agent cancels

    Pending --> Failed: Error
    Delivered --> Failed: Error
    Seen --> Failed: Error

    Answered --> [*]
    Expired --> [*]
    Cancelled --> [*]
    Failed --> [*]
```

## Database ERD

```mermaid
erDiagram
    Users {
        guid Id PK
        string DisplayName
        string Email UK
        string PasswordHash
        bool IsActive
        datetime CreatedAt
    }

    AgentClients {
        guid Id PK
        guid UserId FK
        string Name
        string MachineName
        string ApiKeyHash UK
        string ApiKeyPrefix
        bool IsActive
        datetime CreatedAt
        datetime LastSeenAt
    }

    ApprovalRequests {
        guid Id PK
        guid AgentClientId FK
        string CorrelationId
        string RequestType
        string Title
        string Message
        string ContextJson
        string OptionsJson
        string RecommendedOption
        string DefaultOption
        string RiskLevel
        string Status
        datetime CreatedAt
        datetime DeliveredAt
        datetime SeenAt
        datetime AnsweredAt
        datetime ExpiresAt
        string AnswerJson
        string AnswerText
        string ErrorMessage
    }

    MobileDevices {
        guid Id PK
        guid UserId FK
        string DeviceName
        string PushToken
        string Platform
        bool IsActive
        datetime CreatedAt
        datetime LastSeenAt
    }

    AuditLogs {
        guid Id PK
        string EventType
        string EntityType
        guid EntityId
        guid UserId
        guid AgentClientId
        string Message
        string DataJson
        datetime CreatedAt
        string IpAddress
    }

    Users ||--o{ AgentClients : "owns"
    Users ||--o{ MobileDevices : "registers"
    AgentClients ||--o{ ApprovalRequests : "creates"
```

## Authentication & Authorization

| Consumer | Auth Scheme | Header / Transport | Purpose |
|----------|-------------|-------------------|---------|
| Mobile app | JWT Bearer | `Authorization: Bearer <token>` | User identity for answering requests |
| Agent / MCP | API Key | `X-Api-Key: raab_...` | Agent identity for creating requests |
| SignalR | JWT Bearer | `?access_token=<token>` (query string) | Real-time connection from mobile |

Both schemes are registered simultaneously. Controllers select the scheme via `[Authorize(AuthenticationSchemes = "ApiKey")]` or the default JWT bearer.

## SignalR Events

| Event | Direction | Payload |
|-------|-----------|---------|
| `RequestCreated` | Server → Mobile | `ApprovalRequestResponse` |
| `RequestUpdated` | Server → Mobile | `ApprovalRequestResponse` |
| `RequestAnswered` | Server → Agent group | `{ requestId }` |
| `RequestExpired` | Server → Mobile | `{ requestId }` |
| `RequestCancelled` | Server → Mobile | `{ requestId }` |

Clients are grouped by `user_{userId}` on connection. Agent groups use `agent_{agentClientId}`.

## Background Services

### RequestExpirationService

- **Interval**: Every 30 seconds
- **Logic**: Queries for `Pending`/`Delivered`/`Seen` requests where `ExpiresAt < UtcNow`, sets status to `Expired`, and creates audit log entries
- **Scope**: Creates a new DI scope per iteration to avoid DbContext lifetime issues
