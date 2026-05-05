# Remote Agent Approval Bridge — Deployment Package

## What's Inside

| File / Folder | Description | Size |
|---|---|---|
| `api\` | Bridge API server (self-contained, no .NET needed) | ~115 MB |
| `mcp-server\` | MCP Server for Copilot CLI (self-contained) | ~76 MB |
| `Bridge.Mobile.apk` | Android mobile app | ~29 MB |
| `Install-BridgeApi.ps1` | Automated installer script | — |
| `appsettings.Production.json` | Production config template | — |
| `migrate.sql` | Database schema (idempotent SQL) | — |

---

## Quick Deployment (3 Steps)

### Step 1: Install the API Server

Copy this entire `deploy\` folder to your Windows Server, then run:

```powershell
# Run as Administrator
.\Install-BridgeApi.ps1 -SqlServer "localhost" -Port 5001
```

The installer will:
- Copy files to `C:\BridgeApi`
- Generate a secure JWT secret
- Create the database
- Register a Windows Service
- Open the firewall port

**Or do it manually:**
```powershell
# 1. Copy the api\ folder to C:\BridgeApi
# 2. Create the database
sqlcmd -S localhost -E -Q "CREATE DATABASE BridgeDb"
sqlcmd -S localhost -E -d BridgeDb -i migrate.sql

# 3. Edit C:\BridgeApi\appsettings.json (set JWT secret, connection string)
# 4. Run it
C:\BridgeApi\Bridge.Api.exe --urls "https://0.0.0.0:5001"
```

### Step 2: Install the Mobile App

1. Transfer `Bridge.Mobile.apk` to your Android phone
   - Email it, upload to Google Drive, or use `adb install Bridge.Mobile.apk`
2. Open the APK on your phone → Install (allow "unknown sources")
3. Open the app → go to **Settings** tab → set API URL to `https://YOUR-SERVER-IP:5001`
4. Go to **Login** → Register a new account
5. Done! Pending requests will appear in the **Requests** tab

### Step 3: Connect Copilot CLI Agent

**A. Create an agent client** (do this once):

```powershell
# Register (if you haven't)
$reg = Invoke-RestMethod -Uri "https://YOUR-SERVER:5001/api/auth/register" `
  -Method Post -ContentType "application/json" `
  -Body '{"username":"myuser","email":"me@example.com","password":"MyPass123!","displayName":"My Name"}'

# Login
$login = Invoke-RestMethod -Uri "https://YOUR-SERVER:5001/api/auth/login" `
  -Method Post -ContentType "application/json" `
  -Body '{"email":"me@example.com","password":"MyPass123!"}'

# Create agent client
$agent = Invoke-RestMethod -Uri "https://YOUR-SERVER:5001/api/agentclients" `
  -Method Post -ContentType "application/json" `
  -Headers @{ Authorization = "Bearer $($login.token)" } `
  -Body '{"name":"my-copilot-agent","description":"Copilot CLI"}'

# SAVE THIS KEY — it's shown only once!
Write-Host "API Key: $($agent.rawApiKey)"
```

**B. Configure MCP in GitHub Copilot CLI:**

Add to your MCP settings file (`~/.config/github-copilot/mcp.json` or VS Code `settings.json`):

```json
{
  "mcpServers": {
    "bridge-approval": {
      "command": "C:\\BridgeApi\\mcp-server\\Bridge.McpServer.exe",
      "env": {
        "BRIDGE_API_URL": "https://YOUR-SERVER:5001",
        "BRIDGE_API_KEY": "raab_YOUR_API_KEY_HERE"
      }
    }
  }
}
```

**C. Test it!** Ask Copilot CLI to do something that needs approval:
> "Delete all .tmp files in this directory — ask me for approval first using bridge-approval"

The request will appear on your phone. Approve it, and the agent continues.

---

## Available MCP Tools

| Tool | Description |
|---|---|
| `request_user_approval` | Ask user to approve/deny an action |
| `request_user_choice` | Ask user to pick from options |
| `request_free_text_instruction` | Ask user for free-form input |
| `notify_user` | Send a notification (no response needed) |
| `get_pending_requests` | List all pending requests |
| `cancel_request` | Cancel a pending request |

---

## Troubleshooting

| Issue | Fix |
|---|---|
| Phone can't connect | Make sure port 5001 is open in firewall, use server's LAN IP |
| SSL certificate error | For testing, the app accepts self-signed certs in Debug mode |
| API won't start | Check `C:\BridgeApi\logs\` and Windows Event Viewer |
| MCP server no response | Verify `BRIDGE_API_URL` and `BRIDGE_API_KEY` env vars |
| Database error | Re-run `sqlcmd -S localhost -E -d BridgeDb -i migrate.sql` |
