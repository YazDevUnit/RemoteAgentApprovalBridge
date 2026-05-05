# Security Model

This document describes the security architecture of the Remote Agent Approval Bridge, including authentication, authorization, API key management, and audit logging.

## Authentication Overview

The system uses **dual authentication** — two independent schemes running side by side:

```
┌─────────────────────────────────────────────────┐
│                  Bridge API                      │
│                                                  │
│  ┌──────────────┐       ┌──────────────────┐    │
│  │  JWT Bearer   │       │  API Key (X-Api  │    │
│  │  Scheme       │       │  -Key header)    │    │
│  │              │       │                  │    │
│  │  Mobile App  │       │  Agent / MCP     │    │
│  │  Users       │       │  Server          │    │
│  └──────────────┘       └──────────────────┘    │
└─────────────────────────────────────────────────┘
```

| Scheme | Purpose | Consumer | Header |
|--------|---------|----------|--------|
| JWT Bearer | User authentication | Mobile app | `Authorization: Bearer <token>` |
| API Key | Agent authentication | MCP server / agents | `X-Api-Key: raab_...` |

Controllers specify which scheme to use:
- Default `[Authorize]` → JWT Bearer
- `[Authorize(AuthenticationSchemes = "ApiKey")]` → API Key

## JWT Bearer Authentication

### Token Structure

JWT tokens include these claims:

| Claim | Description |
|-------|-------------|
| `sub` | User ID (GUID) |
| `email` | User email |
| `name` | Display name |
| `exp` | Expiration timestamp |
| `iss` | Issuer (configured in `Jwt:Issuer`) |
| `aud` | Audience (configured in `Jwt:Audience`) |

### Configuration

```json
{
  "Jwt": {
    "Secret": "YourSuperSecretKeyThatIsAtLeast32Characters!",
    "Issuer": "BridgeApi",
    "Audience": "BridgeApp",
    "ExpirationMinutes": 1440
  }
}
```

### Token Validation

The API validates:
- ✅ Issuer matches configuration
- ✅ Audience matches configuration
- ✅ Token has not expired
- ✅ Signing key is valid (HMAC-SHA256)

### SignalR JWT Transport

SignalR cannot send JWT tokens in headers during WebSocket negotiation. Instead, the token is passed as a query parameter:

```
wss://localhost:5001/hubs/approval?access_token=eyJ...
```

The `JwtBearerEvents.OnMessageReceived` handler extracts the token from the query string for hub paths.

### Password Hashing

User passwords are hashed using **bcrypt** (via `BcryptPasswordHasher`). Bcrypt includes automatic salting and configurable work factors.

## API Key Authentication

### Key Format

API keys follow this format:

```
raab_<48-random-characters>
```

- **Prefix**: `raab_` (Remote Agent Approval Bridge) — for identification
- **Length**: 48 random characters after the prefix
- **Character set**: Cryptographically random bytes, Base64-URL encoded

### Key Lifecycle

```mermaid
sequenceDiagram
    participant User as User (JWT)
    participant API as Bridge API
    participant DB as Database

    User->>API: POST /api/agentclients (name, machineName)
    API->>API: Generate random API key
    API->>API: SHA-256 hash the key
    API->>DB: Store hash + prefix
    API-->>User: Return { rawApiKey: "raab_..." }

    Note over User: Save rawApiKey securely!<br/>It is never shown again.

    User->>API: POST /api/agentclients/{id}/rotate-key
    API->>API: Generate new API key
    API->>API: SHA-256 hash new key
    API->>DB: Replace old hash with new
    API-->>User: Return { rawApiKey: "raab_new..." }
```

### Key Storage

| What | Where | Format |
|------|-------|--------|
| Raw API key | Returned once at creation | `raab_<base64url>` |
| Key hash | `AgentClients.ApiKeyHash` column | SHA-256 hex digest |
| Key prefix | `AgentClients.ApiKeyPrefix` column | `raab_` (for listing) |

The raw key is **never stored** in the database. Only the hash is persisted.

### Key Validation Flow

When an agent sends a request with `X-Api-Key`:

1. `ApiKeyAuthenticationHandler` extracts the header value
2. The key is hashed with SHA-256
3. The hash is looked up in the `AgentClients` table
4. If found and `IsActive == true`, authentication succeeds
5. Claims are created: `agentClientId`, `agentName`, `sub` (owner's user ID)

### Key Rotation

```bash
curl -X POST https://localhost:5001/api/agentclients/{id}/rotate-key \
  -H "Authorization: Bearer <jwt>"
```

- The old key is immediately invalidated
- A new key is generated and returned
- Update `BRIDGE_API_KEY` in your MCP configuration after rotation

### Key Deactivation

```bash
curl -X POST https://localhost:5001/api/agentclients/{id}/deactivate \
  -H "Authorization: Bearer <jwt>"
```

Deactivation sets `IsActive = false`. The key can no longer authenticate.

## Authorization Model

### Resource Ownership

- Users can only see/manage their own agent clients and devices
- Agent clients can only create requests under their own identity
- Requests are visible to the user who owns the agent client that created them

### Endpoint Permissions

| Endpoint | Auth | Who Can Access |
|----------|------|----------------|
| `POST /api/auth/register` | None | Anyone |
| `POST /api/auth/login` | None | Anyone |
| `POST /api/requests` | API Key | Agent clients |
| `GET /api/requests/pending` | JWT | Request owner |
| `POST /api/requests/{id}/answer` | JWT | Request owner |
| `POST /api/requests/{id}/seen` | JWT | Request owner |
| `GET /api/requests/{id}/wait` | API Key | Creating agent |
| `POST /api/requests/{id}/cancel` | API Key | Creating agent |
| `GET /api/requests/history` | JWT | Request owner |
| `*  /api/agentclients/*` | JWT | Agent owner |
| `*  /api/devices/*` | JWT | Device owner |

## Audit Logging

Every significant action is recorded in the `AuditLogs` table for compliance and debugging.

### Tracked Events

| Event Type | Description |
|------------|-------------|
| `UserCreated` | New user registration |
| `UserLogin` | Successful login |
| `UserLogout` | User logout |
| `AgentClientCreated` | New agent client created |
| `AgentClientDeactivated` | Agent client deactivated |
| `ApiKeyGenerated` | API key created |
| `ApiKeyRotated` | API key rotated |
| `RequestCreated` | Approval request created |
| `RequestDelivered` | Request delivered to mobile |
| `RequestSeen` | User viewed the request |
| `RequestAnswered` | User answered the request |
| `RequestExpired` | Request timed out |
| `RequestCancelled` | Agent cancelled the request |
| `RequestFailed` | Request processing failed |
| `DeviceRegistered` | Mobile device registered |
| `DeviceDeactivated` | Mobile device deactivated |
| `NotificationSent` | Push notification dispatched |

### Audit Log Entry Structure

```json
{
  "id": "guid",
  "eventType": "RequestAnswered",
  "entityType": "ApprovalRequest",
  "entityId": "request-guid",
  "userId": "user-guid",
  "agentClientId": "agent-guid",
  "message": "Request 'Delete old logs' answered with 'approve'",
  "dataJson": "{\"selectedOption\":\"approve\"}",
  "createdAt": "2025-01-15T10:02:30Z",
  "ipAddress": "192.168.1.100"
}
```

### Querying Audit Logs

Audit logs are indexed on:
- `CreatedAt` — for time-range queries
- `EntityType` + `EntityId` — for entity-specific history

## CORS Policy

The `AllowMobile` CORS policy controls which origins can access the API:

```json
{
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:3000",
      "https://localhost:3000"
    ]
  }
}
```

The policy allows:
- ✅ Specified origins
- ✅ Any HTTP method
- ✅ Any header
- ✅ Credentials (cookies, auth headers)

## Security Best Practices

### For Deployment

1. **Use strong JWT secrets** — at least 32 characters, randomly generated
2. **Enable HTTPS** — never expose the API over plain HTTP in production
3. **Restrict CORS origins** — only allow your mobile app's domain
4. **Rotate API keys regularly** — especially after team member departures
5. **Monitor audit logs** — watch for unusual patterns (rapid request creation, failed auth)
6. **Use a secrets manager** — store JWT secrets and connection strings in Azure Key Vault or similar

### For Developers

1. **Never commit API keys** — use environment variables or user secrets
2. **Use `dotnet user-secrets`** for local development:
   ```bash
   dotnet user-secrets set "Jwt:Secret" "your-secret-here" --project src/Bridge.Api
   ```
3. **Never log raw API keys** — only log the prefix (`raab_`)
4. **Validate all input** — max lengths are enforced by entity configurations

### For API Consumers

1. **Store API keys securely** — use environment variables, not config files committed to Git
2. **Handle token expiration** — refresh JWTs before they expire
3. **Use HTTPS** — all API calls should use TLS
4. **Set appropriate timeouts** — don't set excessively long request timeouts
