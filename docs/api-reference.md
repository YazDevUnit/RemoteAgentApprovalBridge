# API Reference

Base URL: `https://localhost:5001`

Interactive documentation: `https://localhost:5001/swagger` (Development mode only)

## Authentication

The API uses two authentication schemes:

| Scheme | Header | Used By |
|--------|--------|---------|
| **JWT Bearer** | `Authorization: Bearer <token>` | Mobile app / users |
| **API Key** | `X-Api-Key: raab_...` | Agent clients / MCP server |

---

## Auth Endpoints

### POST `/api/auth/register`

Register a new user account.

**Auth:** None

**Request:**

```json
{
  "displayName": "Alice",
  "email": "alice@example.com",
  "password": "P@ssw0rd!"
}
```

**Response (200 OK):**

```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": "2025-01-16T12:00:00Z",
  "userId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "displayName": "Alice"
}
```

**Errors:**

| Status | Reason |
|--------|--------|
| 409 | Email already registered |
| 400 | Invalid input |

---

### POST `/api/auth/login`

Authenticate and receive a JWT token.

**Auth:** None

**Request:**

```json
{
  "email": "alice@example.com",
  "password": "P@ssw0rd!"
}
```

**Response (200 OK):**

```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": "2025-01-16T12:00:00Z",
  "userId": "a1b2c3d4-e5f6-7890-abcd-ef1234567890",
  "displayName": "Alice"
}
```

**Errors:**

| Status | Reason |
|--------|--------|
| 401 | Invalid email or password |

---

## Request Endpoints

### POST `/api/requests`

Create a new approval request. Called by agents via the MCP server.

**Auth:** API Key (`X-Api-Key`)

**Request:**

```json
{
  "title": "Delete production database backup",
  "message": "The agent wants to delete backup files older than 90 days from the production backup store.",
  "requestType": "Approval",
  "riskLevel": "High",
  "options": ["approve", "deny", "approve_with_conditions"],
  "recommendedOption": "deny",
  "defaultOption": "deny",
  "timeoutSeconds": 300,
  "context": {
    "affectedFiles": 12,
    "totalSizeMb": 340,
    "oldestBackup": "2024-10-01"
  },
  "correlationId": "task-42"
}
```

**Fields:**

| Field | Type | Required | Default | Description |
|-------|------|----------|---------|-------------|
| `title` | string | ✅ | — | Max 200 chars |
| `message` | string | ✅ | — | Max 5000 chars |
| `requestType` | enum | | `Approval` | `Approval`, `Choice`, `FreeText`, `Notification` |
| `riskLevel` | enum | | `Low` | `Low`, `Medium`, `High`, `Critical` |
| `options` | string[] | | — | Max 10 options |
| `recommendedOption` | string | | — | Must be in `options` |
| `defaultOption` | string | | — | Fallback on timeout |
| `timeoutSeconds` | int | | `300` | 30–3600 seconds |
| `context` | object | | — | Arbitrary JSON context (max 10KB) |
| `correlationId` | string | | (auto-generated) | Max 100 chars |

**Response (200 OK):**

```json
{
  "id": "f47ac10b-58cc-4372-a567-0e02b2c3d479",
  "correlationId": "task-42",
  "requestType": "Approval",
  "title": "Delete production database backup",
  "message": "The agent wants to delete backup files...",
  "context": { "affectedFiles": 12, "totalSizeMb": 340 },
  "options": ["approve", "deny", "approve_with_conditions"],
  "recommendedOption": "deny",
  "defaultOption": "deny",
  "riskLevel": "High",
  "status": "Pending",
  "agentName": "My Copilot Agent",
  "machineName": "WORKSTATION-01",
  "createdAt": "2025-01-15T10:00:00Z",
  "expiresAt": "2025-01-15T10:05:00Z",
  "remainingSeconds": 300
}
```

---

### GET `/api/requests/pending`

Get all pending requests for the authenticated user.

**Auth:** JWT Bearer

**Response (200 OK):**

```json
[
  {
    "id": "f47ac10b-...",
    "requestType": "Approval",
    "title": "Delete production database backup",
    "status": "Pending",
    "riskLevel": "High",
    "agentName": "My Copilot Agent",
    "machineName": "WORKSTATION-01",
    "createdAt": "2025-01-15T10:00:00Z",
    "expiresAt": "2025-01-15T10:05:00Z",
    "remainingSeconds": 245
  }
]
```

---

### GET `/api/requests/history`

Get request history for the authenticated user (paginated).

**Auth:** JWT Bearer

**Query Parameters:**

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `page` | int | `1` | Page number |
| `pageSize` | int | `20` | Items per page |

**Response (200 OK):** Array of `ApprovalRequestResponse` objects.

---

### GET `/api/requests/{id}`

Get a specific request by ID.

**Auth:** JWT Bearer

**Response (200 OK):** Single `ApprovalRequestResponse` object.

**Errors:**

| Status | Reason |
|--------|--------|
| 404 | Request not found |

---

### POST `/api/requests/{id}/answer`

Answer a pending request. Called by the mobile user.

**Auth:** JWT Bearer

**Request:**

```json
{
  "selectedOption": "approve",
  "answerText": null,
  "extraInstruction": "Only delete files older than 180 days"
}
```

**Fields:**

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| `selectedOption` | string | Conditional | Required for `Approval`/`Choice` types |
| `answerText` | string | Conditional | Required for `FreeText` type (max 5000 chars) |
| `extraInstruction` | string | | Optional extra instructions |

**Response (200 OK):** Updated `ApprovalRequestResponse` with `status: "Answered"`.

**Errors:**

| Status | Reason |
|--------|--------|
| 400 | Request already in terminal state |
| 404 | Request not found |

---

### POST `/api/requests/{id}/seen`

Mark a request as seen by the user.

**Auth:** JWT Bearer

**Response (204 No Content)**

---

### GET `/api/requests/{id}/wait`

Long-poll for a request response. Called by the MCP server after creating a request.

**Auth:** API Key (`X-Api-Key`)

**Query Parameters:**

| Parameter | Type | Default | Description |
|-----------|------|---------|-------------|
| `timeoutSeconds` | int | `300` | Max wait time (30–3600) |

**Response (200 OK):**

```json
{
  "status": "Answered",
  "selectedOption": "approve",
  "answerText": null,
  "extraInstruction": "Only delete files older than 180 days",
  "defaultOption": "deny",
  "message": null,
  "answeredAt": "2025-01-15T10:02:30Z",
  "requestId": "f47ac10b-..."
}
```

If the request expires before a response:

```json
{
  "status": "Expired",
  "selectedOption": null,
  "answerText": null,
  "defaultOption": "deny",
  "message": "Request expired without a response.",
  "requestId": "f47ac10b-..."
}
```

---

### POST `/api/requests/{id}/cancel`

Cancel a pending request. Called by the agent.

**Auth:** API Key (`X-Api-Key`)

**Response (200 OK):** Updated `ApprovalRequestResponse` with `status: "Cancelled"`.

---

## Agent Client Endpoints

### POST `/api/agentclients`

Create a new agent client and generate an API key.

**Auth:** JWT Bearer

**Request:**

```json
{
  "name": "My Copilot Agent",
  "machineName": "WORKSTATION-01"
}
```

**Response (200 OK):**

```json
{
  "id": "b2c3d4e5-f6a7-8901-bcde-f23456789012",
  "name": "My Copilot Agent",
  "machineName": "WORKSTATION-01",
  "apiKeyPrefix": "raab_",
  "isActive": true,
  "createdAt": "2025-01-15T09:00:00Z",
  "lastSeenAt": null,
  "rawApiKey": "raab_abc123def456..."
}
```

> ⚠️ **Important:** `rawApiKey` is returned **only on creation**. Save it securely — it cannot be retrieved again.

---

### GET `/api/agentclients`

List all agent clients for the authenticated user.

**Auth:** JWT Bearer

**Response (200 OK):**

```json
[
  {
    "id": "b2c3d4e5-...",
    "name": "My Copilot Agent",
    "machineName": "WORKSTATION-01",
    "apiKeyPrefix": "raab_",
    "isActive": true,
    "createdAt": "2025-01-15T09:00:00Z",
    "lastSeenAt": "2025-01-15T10:05:00Z",
    "rawApiKey": null
  }
]
```

---

### POST `/api/agentclients/{id}/rotate-key`

Rotate the API key for an agent client. Invalidates the old key immediately.

**Auth:** JWT Bearer

**Response (200 OK):**

```json
{
  "id": "b2c3d4e5-...",
  "name": "My Copilot Agent",
  "rawApiKey": "raab_newkey789..."
}
```

> ⚠️ After rotation, update the `BRIDGE_API_KEY` environment variable in your MCP config.

---

### POST `/api/agentclients/{id}/deactivate`

Deactivate an agent client. Its API key will no longer authenticate.

**Auth:** JWT Bearer

**Response (204 No Content)**

---

## Device Endpoints

### POST `/api/devices`

Register a mobile device for push notifications.

**Auth:** JWT Bearer

**Request:**

```json
{
  "deviceName": "Alice's iPhone",
  "pushToken": "fcm-token-abc123...",
  "platform": "iOS"
}
```

**Fields:**

| Field | Type | Required | Values |
|-------|------|----------|--------|
| `deviceName` | string | ✅ | Any descriptive name |
| `pushToken` | string | | FCM/APNS token |
| `platform` | enum | ✅ | `Android`, `iOS`, `Windows`, `macOS` |

**Response (200 OK):** Device object with generated ID.

---

### GET `/api/devices`

List all registered devices for the authenticated user.

**Auth:** JWT Bearer

**Response (200 OK):** Array of device objects.

---

### POST `/api/devices/{id}/deactivate`

Deactivate a device registration.

**Auth:** JWT Bearer

**Response (204 No Content)**

---

## SignalR Hub

**URL:** `/hubs/approval`

**Auth:** JWT Bearer (passed as `?access_token=<token>` query parameter)

### Connection

```javascript
const connection = new signalR.HubConnectionBuilder()
  .withUrl("https://localhost:5001/hubs/approval", {
    accessTokenFactory: () => jwtToken
  })
  .withAutomaticReconnect()
  .build();

await connection.start();
```

### Events

| Event | Payload | Description |
|-------|---------|-------------|
| `RequestCreated` | `ApprovalRequestResponse` | New request awaiting response |
| `RequestUpdated` | `ApprovalRequestResponse` | Request status changed |
| `RequestAnswered` | `{ requestId: guid }` | Request was answered |
| `RequestExpired` | `{ requestId: guid }` | Request expired |
| `RequestCancelled` | `{ requestId: guid }` | Request was cancelled |

### Example (JavaScript)

```javascript
connection.on("RequestCreated", (request) => {
  console.log(`New ${request.riskLevel} request: ${request.title}`);
  showNotification(request);
});

connection.on("RequestExpired", ({ requestId }) => {
  console.log(`Request ${requestId} expired`);
  removeFromPendingList(requestId);
});
```

---

## Health Check

### GET `/health`

**Auth:** None

**Response (200 OK):** `Healthy` (includes database connectivity check)

---

## Error Responses

All errors follow a consistent format:

```json
{
  "statusCode": 404,
  "message": "Request not found.",
  "details": null
}
```

| Status Code | Meaning |
|-------------|---------|
| 400 | Bad Request — validation error |
| 401 | Unauthorized — missing or invalid credentials |
| 404 | Not Found — resource does not exist |
| 409 | Conflict — duplicate resource (e.g., email) |
| 500 | Internal Server Error |
