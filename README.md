# Remote Agent Approval Bridge

A **human-in-the-loop** approval system that lets AI agents request real-time decisions from users via their mobile devices. Built with ASP.NET Core 9, SignalR, and the Model Context Protocol (MCP).

## Why?

Autonomous AI agents sometimes need human judgment—before deleting resources, deploying to production, or choosing between ambiguous options. This bridge gives agents a structured way to **pause, ask, and wait** for a human response delivered through a mobile app.

## Key Features

| Feature | Description |
|---------|-------------|
| **MCP Integration** | Six purpose-built MCP tools that any MCP-compatible AI agent can call |
| **Real-time Push** | SignalR hub pushes requests to connected mobile clients instantly |
| **Dual Auth** | JWT bearer tokens for mobile users; API key (`X-Api-Key`) for agents |
| **Request Types** | Approval, Choice, Free-text, and Notification |
| **Risk Levels** | Low → Medium → High → Critical, with visual priority on mobile |
| **Audit Trail** | Every action is logged to the `AuditLogs` table |
| **Auto-expiry** | Background service expires unanswered requests after timeout |

## Architecture at a Glance

```
┌─────────────┐   MCP (stdio)   ┌──────────────┐  HTTP + API Key  ┌──────────────┐
│  AI Agent   │ ◄─────────────► │  MCP Server  │ ───────────────► │  Bridge API  │
│ (Copilot,   │                 │  (Bridge.    │                  │  (ASP.NET    │
│  Claude…)   │                 │   McpServer) │                  │   Core 9)    │
└─────────────┘                 └──────────────┘                  └──────┬───────┘
                                                                        │
                                                        SignalR + JWT   │  SQL Server
                                                                        │
                                                                  ┌─────▼───────┐
                                                                  │ Mobile App  │
                                                                  │ (.NET MAUI) │
                                                                  └─────────────┘
```

## Quick Start

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [SQL Server](https://www.microsoft.com/sql-server) (or Docker)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (optional)

### 1. Clone & Restore

```bash
git clone <repo-url>
cd RemoteAgentApprovalBridge
dotnet restore
```

### 2. Start SQL Server (Docker)

```bash
cd docker
docker compose up -d sqlserver
```

### 3. Run the API

```bash
cd src/Bridge.Api
dotnet run
```

The API starts at `https://localhost:5001` with Swagger UI at `/swagger`.

### 4. Register a User & Agent

```bash
# Register
curl -X POST https://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"displayName":"Alice","email":"alice@example.com","password":"P@ssw0rd!"}'

# Login (returns JWT)
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"alice@example.com","password":"P@ssw0rd!"}'

# Create an agent client (returns API key)
curl -X POST https://localhost:5001/api/agentclients \
  -H "Authorization: Bearer <jwt>" \
  -H "Content-Type: application/json" \
  -d '{"name":"My Copilot Agent","machineName":"WORKSTATION-01"}'
```

### 5. Configure the MCP Server

Set environment variables and add to your MCP client config:

```json
{
  "mcpServers": {
    "approval-bridge": {
      "command": "dotnet",
      "args": ["run", "--project", "src/Bridge.McpServer"],
      "env": {
        "BRIDGE_API_URL": "https://localhost:5001",
        "BRIDGE_API_KEY": "raab_<your-api-key>"
      }
    }
  }
}
```

## Project Structure

```
RemoteAgentApprovalBridge/
├── src/
│   ├── Bridge.Domain/          # Entities, enums, constants (zero dependencies)
│   ├── Bridge.Application/     # Services, DTOs, interfaces
│   ├── Bridge.Infrastructure/  # EF Core, repositories, JWT/API key services
│   ├── Bridge.Api/             # Controllers, SignalR hub, auth handlers
│   └── Bridge.McpServer/       # MCP tool definitions, Bridge API HTTP client
├── tests/
│   ├── Bridge.Api.Tests/
│   ├── Bridge.Application.Tests/
│   └── Bridge.McpServer.Tests/
├── docker/
│   ├── Dockerfile
│   └── docker-compose.yml
└── docs/                       # Full documentation
```

## MCP Tools

| Tool | Description |
|------|-------------|
| `request_user_approval` | Ask for explicit yes/no/conditional approval |
| `request_user_choice` | Present multiple options for user selection |
| `request_free_text_instruction` | Collect free-form text input from the user |
| `notify_user` | Send a one-way notification (no response expected) |
| `get_pending_requests` | List all pending requests (debugging/recovery) |
| `cancel_request` | Cancel a pending request by ID |

## Documentation

| Document | Description |
|----------|-------------|
| [Architecture](docs/architecture.md) | System design, Mermaid diagrams, layer responsibilities |
| [Setup Guide](docs/setup.md) | Local and Docker setup instructions |
| [Copilot MCP Config](docs/copilot-mcp-config.md) | GitHub Copilot CLI MCP integration guide |
| [API Reference](docs/api-reference.md) | All endpoints with request/response examples |
| [Security](docs/security.md) | Auth model, API key management, audit logging |
| [Mobile App](docs/mobile-app.md) | Mobile app design, screens, and SignalR integration |
| [Database](docs/database.md) | Schema, migrations, and seed data |
| [Testing](docs/testing.md) | Testing strategy and how to run tests |
| [Troubleshooting](docs/troubleshooting.md) | Common issues and solutions |

## License

See [LICENSE](LICENSE) for details.
