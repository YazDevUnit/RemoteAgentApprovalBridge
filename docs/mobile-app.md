# Mobile App Design

The mobile app is built with **.NET MAUI** and serves as the human interface for reviewing and responding to approval requests from AI agents.

> **Status:** Planned — the API and SignalR hub are ready; the mobile app is under development.

## Overview

The mobile app enables users to:
- Receive real-time push notifications for new requests
- Review request details with risk-level context
- Approve, deny, or provide custom responses
- View request history and audit trail
- Manage agent clients and devices

## Architecture

```
┌──────────────────────────────────────────┐
│              .NET MAUI App               │
│                                          │
│  ┌────────────────┐  ┌───────────────┐  │
│  │  Views (XAML)   │  │  ViewModels   │  │
│  │                │  │  (MVVM)       │  │
│  └────────┬───────┘  └───────┬───────┘  │
│           │                  │          │
│  ┌────────▼──────────────────▼───────┐  │
│  │          Services Layer           │  │
│  │  ┌─────────┐  ┌────────────────┐  │  │
│  │  │ API     │  │ SignalR        │  │  │
│  │  │ Client  │  │ Connection     │  │  │
│  │  └────┬────┘  └───────┬────────┘  │  │
│  └───────┼───────────────┼───────────┘  │
└──────────┼───────────────┼──────────────┘
           │               │
     REST + JWT      WebSocket + JWT
           │               │
    ┌──────▼───────────────▼──────┐
    │        Bridge API           │
    └─────────────────────────────┘
```

## Screens

### 1. Login Screen

**Purpose:** Authenticate the user and obtain a JWT token.

**Elements:**
- Email input field
- Password input field
- Login button
- Register link
- "Remember me" toggle

**API Call:** `POST /api/auth/login`

### 2. Registration Screen

**Purpose:** Create a new user account.

**Elements:**
- Display name input
- Email input
- Password input (with strength indicator)
- Confirm password input
- Register button

**API Call:** `POST /api/auth/register`

### 3. Pending Requests Screen (Home)

**Purpose:** Show all requests awaiting user action.

**Elements:**
- Pull-to-refresh list
- Request cards showing:
  - Risk level badge (color-coded: green/yellow/orange/red)
  - Request title
  - Agent name and machine
  - Time remaining (countdown)
  - Request type icon (approval/choice/text/notification)
- Empty state: "No pending requests 🎉"
- Navigation bar with tabs

**API Call:** `GET /api/requests/pending`

**Real-time Updates:** SignalR `RequestCreated`, `RequestExpired`, `RequestCancelled` events

**Risk Level Colors:**

| Level | Color | Badge |
|-------|-------|-------|
| Low | 🟢 Green | Informational |
| Medium | 🟡 Yellow | Attention |
| High | 🟠 Orange | Warning |
| Critical | 🔴 Red | Urgent |

### 4. Request Detail Screen

**Purpose:** Show full request details and capture the user's response.

**Elements:**
- Request title and message
- Risk level banner
- Agent info (name, machine)
- Context panel (expandable JSON viewer)
- Countdown timer
- Response section (varies by type):
  - **Approval**: Approve / Deny / Approve with Conditions buttons
  - **Choice**: Radio buttons or selectable list
  - **Free Text**: Multi-line text input
  - **Notification**: "Dismiss" button only
- Extra instruction field (optional, for all types)
- Submit button

**API Calls:**
- `POST /api/requests/{id}/seen` — called when screen opens
- `POST /api/requests/{id}/answer` — called on submit

### 5. Request History Screen

**Purpose:** Browse past requests and their outcomes.

**Elements:**
- Paginated list of historical requests
- Status badges (Answered ✅, Expired ⏰, Cancelled ❌, Failed ⚠️)
- Date filter
- Search by title
- Tap to view details

**API Call:** `GET /api/requests/history?page=1&pageSize=20`

### 6. Settings Screen

**Purpose:** Manage account, devices, and agent clients.

**Sections:**

#### Account
- Display name
- Email (read-only)
- Change password

#### Agent Clients
- List of registered agents
- Name, machine, last seen, status
- Rotate key button
- Deactivate button
- Add new agent button

**API Calls:**
- `GET /api/agentclients`
- `POST /api/agentclients`
- `POST /api/agentclients/{id}/rotate-key`
- `POST /api/agentclients/{id}/deactivate`

#### Devices
- List of registered devices
- Deactivate device
- Register current device

**API Calls:**
- `GET /api/devices`
- `POST /api/devices`
- `POST /api/devices/{id}/deactivate`

#### Notifications
- Enable/disable push notifications
- Sound preferences
- Vibration settings

## SignalR Integration

The app maintains a persistent SignalR connection for real-time updates.

### Connection Setup

```csharp
var connection = new HubConnectionBuilder()
    .WithUrl($"{apiBaseUrl}/hubs/approval", options =>
    {
        options.AccessTokenProvider = () => Task.FromResult(jwtToken);
    })
    .WithAutomaticReconnect()
    .Build();
```

### Event Handlers

```csharp
connection.On<ApprovalRequestResponse>("RequestCreated", request =>
{
    // Show push notification
    // Add to pending requests list
    // Play alert sound based on risk level
});

connection.On<ApprovalRequestResponse>("RequestUpdated", request =>
{
    // Update request in the list
});

connection.On("RequestExpired", (object data) =>
{
    // Remove from pending list
    // Show "expired" toast
});

connection.On("RequestCancelled", (object data) =>
{
    // Remove from pending list
    // Show "cancelled" toast
});
```

### Reconnection Strategy

The app uses `WithAutomaticReconnect()` with default retry intervals (0, 2, 10, 30 seconds). On reconnection:
1. Refresh pending requests via `GET /api/requests/pending`
2. Re-join user group (handled automatically by `OnConnectedAsync`)

## Push Notifications

### Platform Support

| Platform | Push Service | Status |
|----------|-------------|--------|
| Android | Firebase Cloud Messaging (FCM) | Planned |
| iOS | Apple Push Notification Service (APNS) | Planned |
| Windows | Windows Push Notification Services (WNS) | Planned |
| macOS | APNS | Planned |

### Notification Content

```
Title: [RiskLevel] Request Title
Body:  Agent "AgentName" on MACHINE requests your attention
Action: Tap to review
```

Critical-risk notifications use high-priority delivery and override Do Not Disturb where supported.

### Device Registration

On app startup, the device registers with the API:

```csharp
var dto = new RegisterDeviceDto
{
    DeviceName = DeviceInfo.Name,
    PushToken = await GetPushTokenAsync(),
    Platform = GetCurrentPlatform()
};

await apiClient.PostAsync("/api/devices", dto);
```

## Offline Behavior

- Requests are cached locally for viewing when offline
- Responses are queued and submitted when connectivity is restored
- SignalR reconnection handles temporary disconnections
- Expired requests are cleaned up on reconnection

## Navigation Flow

```
Login ──► Pending Requests (Home)
              │
              ├──► Request Detail ──► Answer ──► Back to Home
              │
              ├──► History ──► Request Detail (read-only)
              │
              └──► Settings
                      ├──► Agent Clients
                      ├──► Devices
                      └──► Notifications
```
