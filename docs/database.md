# Database Schema

The Bridge API uses **SQL Server** with **Entity Framework Core** (Code First). All schema is defined through Fluent API configurations.

## Database Provider

| Property | Value |
|----------|-------|
| Provider | Microsoft SQL Server |
| ORM | Entity Framework Core 9 |
| Approach | Code First with Migrations |
| Context | `Bridge.Infrastructure.Data.BridgeDbContext` |

## Connection String

```
Server=localhost,1433;Database=BridgeDb;User Id=sa;Password=BridgeDb_2024!;TrustServerCertificate=True
```

Configured via `ConnectionStrings:DefaultConnection` in `appsettings.json` or environment variables.

## Tables

### Users

Stores user accounts for mobile app authentication.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `Id` | `uniqueidentifier` | PK | User ID |
| `DisplayName` | `nvarchar(200)` | NOT NULL | User's display name |
| `Email` | `nvarchar(256)` | NOT NULL, UNIQUE | Login email |
| `PasswordHash` | `nvarchar(512)` | NOT NULL | Bcrypt hash |
| `IsActive` | `bit` | NOT NULL, DEFAULT `1` | Account active flag |
| `CreatedAt` | `datetime2` | NOT NULL | Registration timestamp |

**Indexes:**
- `IX_Users_Email` (unique)

**Relationships:**
- One-to-many → `MobileDevices` (cascade delete)
- One-to-many → `AgentClients` (cascade delete)

---

### AgentClients

Represents an AI agent installation (e.g., Copilot on a specific machine).

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `Id` | `uniqueidentifier` | PK | Agent client ID |
| `UserId` | `uniqueidentifier` | FK → Users | Owner |
| `Name` | `nvarchar(200)` | NOT NULL | Descriptive name |
| `MachineName` | `nvarchar(200)` | NOT NULL | Host machine name |
| `ApiKeyHash` | `nvarchar(512)` | NOT NULL, UNIQUE | SHA-256 hash of API key |
| `ApiKeyPrefix` | `nvarchar(20)` | NOT NULL | Key prefix (`raab_`) |
| `IsActive` | `bit` | NOT NULL, DEFAULT `1` | Active flag |
| `CreatedAt` | `datetime2` | NOT NULL | Creation timestamp |
| `LastSeenAt` | `datetime2` | NULL | Last API call timestamp |

**Indexes:**
- `IX_AgentClients_ApiKeyHash` (unique)

**Relationships:**
- Many-to-one → `Users`
- One-to-many → `ApprovalRequests` (restrict delete)

---

### ApprovalRequests

The core table — stores approval/choice/text requests and their responses.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `Id` | `uniqueidentifier` | PK | Request ID |
| `AgentClientId` | `uniqueidentifier` | FK → AgentClients | Creating agent |
| `CorrelationId` | `nvarchar(100)` | NOT NULL, INDEXED | External correlation ID |
| `RequestType` | `nvarchar(50)` | NOT NULL | `Approval`, `Choice`, `FreeText`, `Notification` |
| `Title` | `nvarchar(200)` | NOT NULL | Short title |
| `Message` | `nvarchar(5000)` | NOT NULL | Detailed message |
| `ContextJson` | `nvarchar(10000)` | NULL | Arbitrary JSON context |
| `OptionsJson` | `nvarchar(2000)` | NULL | JSON array of options |
| `RecommendedOption` | `nvarchar(200)` | NULL | Suggested option |
| `DefaultOption` | `nvarchar(200)` | NULL | Fallback on timeout |
| `RiskLevel` | `nvarchar(50)` | NOT NULL | `Low`, `Medium`, `High`, `Critical` |
| `Status` | `nvarchar(50)` | NOT NULL, INDEXED | See status values below |
| `CreatedAt` | `datetime2` | NOT NULL | Creation timestamp |
| `DeliveredAt` | `datetime2` | NULL | Push notification sent |
| `SeenAt` | `datetime2` | NULL | User viewed the request |
| `AnsweredAt` | `datetime2` | NULL | User responded |
| `ExpiresAt` | `datetime2` | NOT NULL, INDEXED | Expiration deadline |
| `AnswerJson` | `nvarchar(5000)` | NULL | Structured answer data |
| `AnswerText` | `nvarchar(5000)` | NULL | Free-text answer |
| `ErrorMessage` | `nvarchar(1000)` | NULL | Error details if failed |

**Status Values:** `Pending`, `Delivered`, `Seen`, `Answered`, `Expired`, `Cancelled`, `Failed`

**Indexes:**
- `IX_ApprovalRequests_CorrelationId`
- `IX_ApprovalRequests_Status`
- `IX_ApprovalRequests_ExpiresAt`
- `IX_ApprovalRequests_AgentClientId_Status` (composite)

**Relationships:**
- Many-to-one → `AgentClients`

---

### MobileDevices

Registered mobile devices for push notifications.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `Id` | `uniqueidentifier` | PK | Device ID |
| `UserId` | `uniqueidentifier` | FK → Users | Owner |
| `DeviceName` | `nvarchar(200)` | NOT NULL | Device description |
| `PushToken` | `nvarchar(500)` | NULL | FCM/APNS token |
| `Platform` | `nvarchar(50)` | NOT NULL | `Android`, `iOS`, `Windows`, `macOS` |
| `IsActive` | `bit` | NOT NULL, DEFAULT `1` | Active flag |
| `CreatedAt` | `datetime2` | NOT NULL | Registration timestamp |
| `LastSeenAt` | `datetime2` | NULL | Last connection timestamp |

**Relationships:**
- Many-to-one → `Users`

---

### AuditLogs

Immutable audit trail for all significant actions.

| Column | Type | Constraints | Description |
|--------|------|-------------|-------------|
| `Id` | `uniqueidentifier` | PK | Log entry ID |
| `EventType` | `nvarchar(100)` | NOT NULL | See event types below |
| `EntityType` | `nvarchar(100)` | NOT NULL | Entity class name |
| `EntityId` | `uniqueidentifier` | NULL | Related entity ID |
| `UserId` | `uniqueidentifier` | NULL | Acting user |
| `AgentClientId` | `uniqueidentifier` | NULL | Acting agent |
| `Message` | `nvarchar(1000)` | NOT NULL | Human-readable description |
| `DataJson` | `nvarchar(10000)` | NULL | Additional structured data |
| `CreatedAt` | `datetime2` | NOT NULL | Event timestamp |
| `IpAddress` | `nvarchar(50)` | NULL | Client IP address |

**Event Types:** `UserCreated`, `UserLogin`, `UserLogout`, `AgentClientCreated`, `AgentClientDeactivated`, `ApiKeyGenerated`, `ApiKeyRotated`, `RequestCreated`, `RequestDelivered`, `RequestSeen`, `RequestAnswered`, `RequestExpired`, `RequestCancelled`, `RequestFailed`, `DeviceRegistered`, `DeviceDeactivated`, `NotificationSent`

**Indexes:**
- `IX_AuditLogs_CreatedAt`
- `IX_AuditLogs_EntityType_EntityId` (composite)

## Enum Storage

All enums are stored as **strings** (not integers) for readability:

| Enum | Column(s) | Values |
|------|-----------|--------|
| `RequestType` | `ApprovalRequests.RequestType` | `Approval`, `Choice`, `FreeText`, `Notification` |
| `RequestStatus` | `ApprovalRequests.Status` | `Pending`, `Delivered`, `Seen`, `Answered`, `Expired`, `Cancelled`, `Failed` |
| `RiskLevel` | `ApprovalRequests.RiskLevel` | `Low`, `Medium`, `High`, `Critical` |
| `DevicePlatform` | `MobileDevices.Platform` | `Android`, `iOS`, `Windows`, `macOS` |
| `AuditEventType` | `AuditLogs.EventType` | See table above |

## Migrations

### Location

Migrations are in `src/Bridge.Infrastructure/Data/Migrations/`.

### Initial Migration

The `InitialCreate` migration (dated `20260504134918`) creates all five tables with their indexes and relationships.

### Running Migrations

**Automatic (Development mode):**

The API auto-migrates on startup when `ASPNETCORE_ENVIRONMENT=Development`:

```csharp
using var scope = app.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<BridgeDbContext>();
await db.Database.MigrateAsync();
```

**Manual:**

```bash
# Apply pending migrations
cd src/Bridge.Api
dotnet ef database update --project ../Bridge.Infrastructure

# Create a new migration
dotnet ef migrations add <MigrationName> \
  --project ../Bridge.Infrastructure \
  --startup-project .

# Generate SQL script
dotnet ef migrations script \
  --project ../Bridge.Infrastructure \
  --startup-project . \
  --output migration.sql

# Revert last migration
dotnet ef database update <PreviousMigrationName> \
  --project ../Bridge.Infrastructure
```

### EF Core Tools

Install the EF Core CLI tools if not already installed:

```bash
dotnet tool install --global dotnet-ef
```

## Seed Data

There is no built-in seed data. To set up initial data:

### 1. Register via API

```bash
curl -X POST https://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"displayName":"Admin","email":"admin@example.com","password":"Admin_P@ss1"}'
```

### 2. Manual SQL Insert

```sql
-- Insert a test user (password hash for 'P@ssw0rd!')
INSERT INTO Users (Id, DisplayName, Email, PasswordHash, IsActive, CreatedAt)
VALUES (
  NEWID(),
  'Test User',
  'test@example.com',
  '$2a$11$...',  -- bcrypt hash
  1,
  GETUTCDATE()
);
```

### 3. Custom Seed Script

For development, you can add seed logic to `BridgeDbContext.OnModelCreating` or create a separate seeder service:

```csharp
// Example seeder (not included in the project)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var seeder = scope.ServiceProvider.GetRequiredService<DataSeeder>();
    await seeder.SeedAsync();
}
```

## Database Maintenance

### Useful Queries

```sql
-- Count requests by status
SELECT Status, COUNT(*) AS Count
FROM ApprovalRequests
GROUP BY Status
ORDER BY Count DESC;

-- Recent audit activity
SELECT TOP 20 EventType, EntityType, Message, CreatedAt
FROM AuditLogs
ORDER BY CreatedAt DESC;

-- Active agent clients and their request counts
SELECT
    ac.Name, ac.MachineName, ac.LastSeenAt,
    COUNT(ar.Id) AS TotalRequests,
    SUM(CASE WHEN ar.Status = 'Pending' THEN 1 ELSE 0 END) AS PendingRequests
FROM AgentClients ac
LEFT JOIN ApprovalRequests ar ON ac.Id = ar.AgentClientId
WHERE ac.IsActive = 1
GROUP BY ac.Name, ac.MachineName, ac.LastSeenAt;

-- Requests approaching expiration
SELECT Id, Title, Status, ExpiresAt,
    DATEDIFF(SECOND, GETUTCDATE(), ExpiresAt) AS RemainingSeconds
FROM ApprovalRequests
WHERE Status IN ('Pending', 'Delivered', 'Seen')
    AND ExpiresAt > GETUTCDATE()
ORDER BY ExpiresAt ASC;
```
