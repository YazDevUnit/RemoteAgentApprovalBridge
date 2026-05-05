# Setup Guide

## Prerequisites

| Tool | Version | Required |
|------|---------|----------|
| .NET SDK | 9.0+ | ✅ |
| SQL Server | 2019+ or Docker image | ✅ |
| Docker Desktop | Latest | Optional (recommended) |
| Visual Studio / Rider / VS Code | Latest | Optional |

## Option A: Local Development Setup

### 1. Clone the Repository

```bash
git clone <repo-url>
cd RemoteAgentApprovalBridge
```

### 2. Restore Dependencies

```bash
dotnet restore
```

### 3. Start SQL Server

**Using Docker (recommended):**

```bash
cd docker
docker compose up -d sqlserver
```

This starts SQL Server 2022 on port `1433` with:
- Username: `sa`
- Password: `BridgeDb_2024!`

**Using local SQL Server:**

Ensure your SQL Server instance is running and note the connection string.

### 4. Configure the API

Edit `src/Bridge.Api/appsettings.Development.json` or set environment variables:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=BridgeDb;User Id=sa;Password=BridgeDb_2024!;TrustServerCertificate=True"
  },
  "Jwt": {
    "Secret": "YourSuperSecretKeyThatIsAtLeast32Characters!",
    "Issuer": "BridgeApi",
    "Audience": "BridgeApp",
    "ExpirationMinutes": 1440
  },
  "Cors": {
    "AllowedOrigins": ["http://localhost:3000", "https://localhost:3000"]
  }
}
```

### 5. Run Database Migrations

In Development mode, migrations run automatically on startup. To run manually:

```bash
cd src/Bridge.Api
dotnet ef database update --project ../Bridge.Infrastructure
```

### 6. Start the API

```bash
cd src/Bridge.Api
dotnet run
```

The API starts at:
- **HTTPS**: `https://localhost:5001`
- **Swagger UI**: `https://localhost:5001/swagger`
- **Health check**: `https://localhost:5001/health`

### 7. Initial Setup (Register + Create Agent)

```bash
# 1. Register a user
curl -k -X POST https://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"displayName":"Alice","email":"alice@example.com","password":"P@ssw0rd!"}'

# 2. Login to get a JWT
curl -k -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"alice@example.com","password":"P@ssw0rd!"}'
# Response: { "token": "eyJ...", "expiresAt": "...", "userId": "...", "displayName": "Alice" }

# 3. Create an agent client (save the rawApiKey!)
curl -k -X POST https://localhost:5001/api/agentclients \
  -H "Authorization: Bearer <jwt-from-step-2>" \
  -H "Content-Type: application/json" \
  -d '{"name":"My Copilot Agent","machineName":"WORKSTATION-01"}'
# Response includes "rawApiKey": "raab_..." — save this, it's shown only once!
```

### 8. Start the MCP Server

```bash
# Set environment variables
set BRIDGE_API_URL=https://localhost:5001
set BRIDGE_API_KEY=raab_<your-api-key>

# Run the MCP server
cd src/Bridge.McpServer
dotnet run
```

The MCP server communicates via stdio and is typically launched by an MCP client (e.g., GitHub Copilot CLI).

## Option B: Docker Compose (Full Stack)

### 1. Build and Run Everything

```bash
cd docker
docker compose up --build -d
```

This starts:
- **SQL Server** on port `1433`
- **Bridge API** on port `5001` (mapped from container port `8080`)

### 2. Verify

```bash
# Health check
curl http://localhost:5001/health

# Swagger UI
# Open http://localhost:5001/swagger in your browser
```

### 3. View Logs

```bash
docker compose logs -f bridge-api
docker compose logs -f sqlserver
```

### 4. Stop Everything

```bash
docker compose down

# To also remove the database volume:
docker compose down -v
```

## Building from Source

### Build All Projects

```bash
dotnet build
```

### Build in Release Mode

```bash
dotnet build -c Release
```

### Publish the API

```bash
dotnet publish src/Bridge.Api/Bridge.Api.csproj -c Release -o ./publish
```

### Publish the MCP Server

```bash
dotnet publish src/Bridge.McpServer/Bridge.McpServer.csproj -c Release -o ./publish-mcp
```

## Environment Variables

| Variable | Default | Description |
|----------|---------|-------------|
| `ConnectionStrings__DefaultConnection` | (from appsettings) | SQL Server connection string |
| `Jwt__Secret` | (from appsettings) | JWT signing secret (min 32 chars) |
| `Jwt__Issuer` | `BridgeApi` | JWT issuer |
| `Jwt__Audience` | `BridgeApp` | JWT audience |
| `Jwt__ExpirationMinutes` | `1440` | JWT token lifetime |
| `ASPNETCORE_ENVIRONMENT` | `Production` | `Development` enables Swagger + auto-migrate |
| `BRIDGE_API_URL` | `https://localhost:5001` | MCP Server: Bridge API base URL |
| `BRIDGE_API_KEY` | (required) | MCP Server: Agent client API key |
| `Cors__AllowedOrigins__0` | `http://localhost:3000` | CORS allowed origin |

## IDE Setup

### Visual Studio 2022+

1. Open `RemoteAgentApprovalBridge.sln`
2. Set `Bridge.Api` as the startup project
3. Press F5 to run with debugging

### JetBrains Rider

1. Open the solution file
2. Select the `Bridge.Api` run configuration
3. Run or debug

### VS Code

1. Open the root folder
2. Install the C# Dev Kit extension
3. The `.vscode/launch.json` (if present) will have the API launch config
4. Alternatively, use the terminal: `cd src/Bridge.Api && dotnet run`

## Verifying the Installation

After starting the API, run through this checklist:

- [ ] `https://localhost:5001/health` returns `Healthy`
- [ ] `https://localhost:5001/swagger` loads the Swagger UI
- [ ] You can register a user via `POST /api/auth/register`
- [ ] You can login and receive a JWT via `POST /api/auth/login`
- [ ] You can create an agent client and receive an API key
- [ ] The MCP server starts without errors when given `BRIDGE_API_KEY`
