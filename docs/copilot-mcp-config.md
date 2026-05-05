# Configuring GitHub Copilot CLI with the MCP Server

This guide explains how to connect GitHub Copilot CLI (or any MCP-compatible client) to the Remote Agent Approval Bridge MCP server.

## Overview

The MCP server (`Bridge.McpServer`) is a .NET console application that:
- Communicates with the AI agent via **stdio** (standard input/output)
- Connects to the Bridge API via **HTTP** using an API key
- Exposes six MCP tools for human-in-the-loop workflows

## Prerequisites

1. **Bridge API running** — locally or via Docker (see [Setup Guide](setup.md))
2. **API key created** — register a user, login, and create an agent client to obtain a `raab_...` API key
3. **GitHub Copilot CLI installed** — `gh copilot` or the standalone CLI

## MCP Configuration

### Option 1: User-level Configuration

Create or edit `~/.copilot/mcp-config.json` (Windows: `%USERPROFILE%\.copilot\mcp-config.json`):

```json
{
  "mcpServers": {
    "approval-bridge": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "E:\\RemoteAgentApprovalBridge\\src\\Bridge.McpServer"
      ],
      "env": {
        "BRIDGE_API_URL": "https://localhost:5001",
        "BRIDGE_API_KEY": "raab_your-api-key-here"
      }
    }
  }
}
```

### Option 2: Repository-level Configuration

Create `.mcp.json` in the repository root:

```json
{
  "mcpServers": {
    "approval-bridge": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "src/Bridge.McpServer"
      ],
      "env": {
        "BRIDGE_API_URL": "https://localhost:5001",
        "BRIDGE_API_KEY": "raab_your-api-key-here"
      }
    }
  }
}
```

### Option 3: Using a Published Executable

If you've published the MCP server as a self-contained executable:

```json
{
  "mcpServers": {
    "approval-bridge": {
      "command": "E:\\RemoteAgentApprovalBridge\\publish-mcp\\Bridge.McpServer.exe",
      "args": [],
      "env": {
        "BRIDGE_API_URL": "https://localhost:5001",
        "BRIDGE_API_KEY": "raab_your-api-key-here"
      }
    }
  }
}
```

To publish:

```bash
dotnet publish src/Bridge.McpServer/Bridge.McpServer.csproj -c Release -o ./publish-mcp
```

## Available MCP Tools

Once configured, the following tools become available to the AI agent:

### `request_user_approval`

Request explicit approval for risky or important operations.

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `title` | string | ✅ | — | Short descriptive title |
| `message` | string | ✅ | — | Detailed explanation |
| `riskLevel` | string | | `"Medium"` | `Low`, `Medium`, `High`, or `Critical` |
| `options` | string | | `["approve","deny","approve_with_conditions"]` | JSON array of options |
| `recommendedOption` | string | | — | The suggested option |
| `defaultOption` | string | | `"deny"` | Fallback if timeout |
| `timeoutSeconds` | int | | `300` | How long to wait |
| `context` | string | | — | JSON object with extra context |
| `correlationId` | string | | — | For tracking across systems |

### `request_user_choice`

Present multiple choices for user selection.

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `title` | string | ✅ | — | Short title |
| `message` | string | ✅ | — | Detailed explanation |
| `options` | string | ✅ | — | JSON array of choices |
| `recommendedOption` | string | | — | Suggested choice |
| `timeoutSeconds` | int | | `300` | Timeout |
| `context` | string | | — | JSON context object |

### `request_free_text_instruction`

Ask for free-form text input or instructions.

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `title` | string | ✅ | — | Short title |
| `message` | string | ✅ | — | What input is needed |
| `timeoutSeconds` | int | | `300` | Timeout |
| `context` | string | | — | JSON context object |

### `notify_user`

Send a one-way notification (no response expected).

| Parameter | Type | Required | Default | Description |
|-----------|------|----------|---------|-------------|
| `title` | string | ✅ | — | Notification title |
| `message` | string | ✅ | — | Notification body |
| `riskLevel` | string | | `"Low"` | Visual priority |
| `context` | string | | — | JSON context object |

### `get_pending_requests`

List all pending requests. Takes no parameters. Useful for debugging.

### `cancel_request`

Cancel a pending request.

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `requestId` | string | ✅ | The GUID of the request to cancel |

## Response Format

All tools that wait for a response return JSON:

```json
{
  "status": "Answered",
  "selectedOption": "approve",
  "answerText": null,
  "extraInstruction": "Please also update the staging environment",
  "defaultOption": "deny",
  "message": null,
  "answeredAt": "2025-01-15T10:30:00Z",
  "requestId": "a1b2c3d4-..."
}
```

Possible `status` values: `Answered`, `Expired`, `Cancelled`, `Failed`.

## Usage Examples

### In a Copilot CLI Session

Once configured, Copilot can automatically use these tools:

```
> Delete all log files older than 30 days from the production server

Copilot: I need your approval before proceeding with this deletion.
[Calling request_user_approval with title="Delete old production logs"...]

Waiting for your response on your mobile device...

✅ Approved! Proceeding with deletion.
```

### Programmatic Usage (Agent Code)

An agent could invoke MCP tools like this in its workflow:

```
1. Agent decides it needs to deploy to production
2. Agent calls request_user_approval(
     title="Production Deployment",
     message="Deploy v2.3.1 to prod. Changes: new payment flow, 3 bug fixes.",
     riskLevel="High",
     context='{"version":"2.3.1","changedFiles":15}'
   )
3. MCP server creates the request via Bridge API
4. Mobile user receives push notification
5. User reviews and approves on their phone
6. Agent receives the approval and proceeds
```

## Troubleshooting

| Issue | Solution |
|-------|----------|
| `BRIDGE_API_KEY environment variable is required` | Set the `BRIDGE_API_KEY` in the `env` block of your MCP config |
| MCP server can't connect to API | Verify `BRIDGE_API_URL` points to the running Bridge API |
| SSL certificate errors | Use `https://localhost:5001` and ensure the dev cert is trusted, or use HTTP for local dev |
| Tools not appearing | Restart your MCP client after updating the config file |
| Timeout waiting for response | Increase `timeoutSeconds` or check that the mobile app is connected |

## Security Notes

- **Never commit API keys** to source control. Use environment variables or a secrets manager.
- The `raab_` prefix on API keys is for identification only; the full key is hashed (SHA-256) before storage.
- API keys are shown only once at creation time. If lost, rotate the key via `POST /api/agentclients/{id}/rotate-key`.
