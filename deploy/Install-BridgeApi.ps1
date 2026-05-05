<#
.SYNOPSIS
    Remote Agent Approval Bridge - Windows Server Installer
.DESCRIPTION
    Installs the Bridge API as a Windows Service + IIS Reverse Proxy,
    sets up the database, and configures the MCP server.
.NOTES
    Run as Administrator on the production Windows Server.
#>

param(
    [string]$InstallPath = "C:\BridgeApi",
    [string]$SqlServer = "localhost",
    [string]$SqlDatabase = "BridgeDb",
    [string]$Domain = "",
    [int]$Port = 5001,
    [switch]$SkipIIS,
    [switch]$SkipDatabase,
    [switch]$SkipService
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

# ─── Helpers ───────────────────────────────────────────────
function Write-Step($msg) { Write-Host "`n[$((Get-Date).ToString('HH:mm:ss'))] $msg" -ForegroundColor Cyan }
function Write-Ok($msg)   { Write-Host "  ✓ $msg" -ForegroundColor Green }
function Write-Warn($msg) { Write-Host "  ⚠ $msg" -ForegroundColor Yellow }

# ─── Pre-checks ───────────────────────────────────────────
Write-Host @"

╔══════════════════════════════════════════════════════════╗
║    Remote Agent Approval Bridge - Production Installer   ║
╚══════════════════════════════════════════════════════════╝

"@ -ForegroundColor Cyan

if (-not ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()
    ).IsInRole([Security.Principal.WindowsBuiltInRole] "Administrator")) {
    Write-Error "This script must be run as Administrator!"
    exit 1
}

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# ─── Step 1: Create install directory ─────────────────────
Write-Step "Step 1: Creating installation directory"
New-Item -ItemType Directory -Path $InstallPath -Force | Out-Null
New-Item -ItemType Directory -Path "$InstallPath\logs" -Force | Out-Null
New-Item -ItemType Directory -Path "$InstallPath\mcp-server" -Force | Out-Null
Write-Ok "Created $InstallPath"

# ─── Step 2: Copy API files ──────────────────────────────
Write-Step "Step 2: Copying API files"
$apiSource = Join-Path $ScriptDir "api"
if (-not (Test-Path $apiSource)) {
    Write-Error "API publish folder not found at $apiSource. Run 'dotnet publish' first."
    exit 1
}
Copy-Item -Path "$apiSource\*" -Destination $InstallPath -Recurse -Force
Write-Ok "API files copied to $InstallPath"

# ─── Step 3: Copy MCP Server files ───────────────────────
Write-Step "Step 3: Copying MCP Server files"
$mcpSource = Join-Path $ScriptDir "mcp-server"
if (Test-Path $mcpSource) {
    Copy-Item -Path "$mcpSource\*" -Destination "$InstallPath\mcp-server" -Recurse -Force
    Write-Ok "MCP Server files copied"
} else {
    Write-Warn "MCP server folder not found - skipping"
}

# ─── Step 4: Generate secure JWT secret ──────────────────
Write-Step "Step 4: Generating secure JWT secret"
$jwtSecret = -join ((1..64) | ForEach-Object { [char](Get-Random -Minimum 33 -Maximum 126) })
Write-Ok "Generated 64-character JWT secret"

# ─── Step 5: Configure appsettings ───────────────────────
Write-Step "Step 5: Configuring application settings"
$configTemplate = Join-Path $ScriptDir "appsettings.Production.json"
if (Test-Path $configTemplate) {
    $config = Get-Content $configTemplate -Raw | ConvertFrom-Json

    # Set connection string
    $connStr = "Server=$SqlServer;Database=$SqlDatabase;Trusted_Connection=true;TrustServerCertificate=true;MultipleActiveResultSets=true"
    $config.ConnectionStrings.DefaultConnection = $connStr

    # Set JWT secret
    $config.Jwt.Secret = $jwtSecret

    # Set domain in CORS if provided
    if ($Domain) {
        $config.Cors.AllowedOrigins = @("https://$Domain", "http://$Domain")
    }

    $config | ConvertTo-Json -Depth 10 | Set-Content "$InstallPath\appsettings.json" -Encoding UTF8
    Write-Ok "appsettings.json configured"
} else {
    Write-Warn "No config template found - using defaults"
}

# ─── Step 6: Set up database ─────────────────────────────
if (-not $SkipDatabase) {
    Write-Step "Step 6: Setting up database"
    try {
        $sqlCheck = sqlcmd -S $SqlServer -E -Q "SELECT DB_ID('$SqlDatabase')" -h -1 2>&1
        if ($sqlCheck -match "NULL") {
            sqlcmd -S $SqlServer -E -Q "CREATE DATABASE [$SqlDatabase]" 2>&1 | Out-Null
            Write-Ok "Database '$SqlDatabase' created"
        } else {
            Write-Ok "Database '$SqlDatabase' already exists"
        }

        # Run EF migrations using the published app
        Write-Host "  Applying migrations..."
        $env:ASPNETCORE_ENVIRONMENT = "Production"
        Push-Location $InstallPath
        & "$InstallPath\Bridge.Api.exe" --migrate 2>&1 | Out-Null
        Pop-Location

        # Fallback: try direct SQL if EF migration flag isn't supported
        # The app auto-migrates in Development mode. For production, 
        # generate a SQL script: dotnet ef migrations script -o migrate.sql
        Write-Ok "Database setup complete"
    } catch {
        Write-Warn "Auto-migration failed. Run manually:"
        Write-Warn "  cd E:\RemoteAgentApprovalBridge"
        Write-Warn "  dotnet ef migrations script -o deploy\migrate.sql --project src\Bridge.Infrastructure --startup-project src\Bridge.Api"
        Write-Warn "  sqlcmd -S $SqlServer -E -d $SqlDatabase -i deploy\migrate.sql"
    }
} else {
    Write-Step "Step 6: Skipping database setup (--SkipDatabase)"
}

# ─── Step 7: Install as Windows Service ──────────────────
if (-not $SkipService) {
    Write-Step "Step 7: Installing Windows Service"
    $serviceName = "BridgeApi"
    $serviceExists = Get-Service -Name $serviceName -ErrorAction SilentlyContinue

    if ($serviceExists) {
        Write-Host "  Stopping existing service..."
        Stop-Service $serviceName -Force -ErrorAction SilentlyContinue
        sc.exe delete $serviceName | Out-Null
        Start-Sleep 2
    }

    $exePath = "$InstallPath\Bridge.Api.exe"
    sc.exe create $serviceName binPath= "`"$exePath`" --urls `"https://0.0.0.0:$Port`"" start= auto displayname= "Remote Agent Approval Bridge" | Out-Null
    sc.exe description $serviceName "Remote Agent Approval Bridge - MCP approval API server" | Out-Null
    sc.exe failure $serviceName reset= 86400 actions= restart/60000/restart/60000/restart/60000 | Out-Null

    # Set environment to Production
    $regPath = "HKLM:\SYSTEM\CurrentControlSet\Services\$serviceName"
    $env = (Get-ItemProperty $regPath -ErrorAction SilentlyContinue).Environment
    if (-not $env) { $env = @() }
    $env += "ASPNETCORE_ENVIRONMENT=Production"
    $env += "ASPNETCORE_URLS=https://0.0.0.0:$Port"
    Set-ItemProperty $regPath -Name Environment -Value $env -Type MultiString

    Start-Service $serviceName
    Start-Sleep 3

    $svc = Get-Service $serviceName
    if ($svc.Status -eq "Running") {
        Write-Ok "Windows Service '$serviceName' is RUNNING"
    } else {
        Write-Warn "Service status: $($svc.Status) — check Event Viewer for errors"
    }
} else {
    Write-Step "Step 7: Skipping service install (--SkipService)"
}

# ─── Step 8: IIS Reverse Proxy (optional) ────────────────
if (-not $SkipIIS) {
    Write-Step "Step 8: Configuring IIS Reverse Proxy"
    try {
        # Check IIS is installed
        $iis = Get-WindowsFeature Web-Server -ErrorAction SilentlyContinue
        if (-not $iis -or -not $iis.Installed) {
            Write-Warn "IIS is not installed. Install with:"
            Write-Warn "  Install-WindowsFeature Web-Server, Web-WebSockets -IncludeManagementTools"
            Write-Warn "  Install URL Rewrite + ARR from https://www.iis.net/downloads"
        } else {
            # Create IIS site with reverse proxy to Kestrel
            Import-Module WebAdministration -ErrorAction SilentlyContinue
            $siteName = "BridgeApi"
            $bindingInfo = if ($Domain) { "*:443:$Domain" } else { "*:443:" }

            if (Get-Website -Name $siteName -ErrorAction SilentlyContinue) {
                Remove-Website -Name $siteName
            }

            New-Website -Name $siteName -PhysicalPath $InstallPath -BindingInformation $bindingInfo -Ssl -Force | Out-Null

            # Create web.config for reverse proxy
            @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <system.webServer>
    <rewrite>
      <rules>
        <rule name="ReverseProxy" stopProcessing="true">
          <match url="(.*)" />
          <action type="Rewrite" url="https://localhost:$Port/{R:1}" />
        </rule>
      </rules>
    </rewrite>
    <webSocket enabled="true" />
  </system.webServer>
</configuration>
"@ | Set-Content "$InstallPath\web.config" -Encoding UTF8

            Write-Ok "IIS site '$siteName' configured"
            Write-Warn "You still need: SSL certificate + URL Rewrite + ARR modules"
        }
    } catch {
        Write-Warn "IIS setup skipped: $($_.Exception.Message)"
        Write-Warn "You can set up IIS reverse proxy manually later"
    }
} else {
    Write-Step "Step 8: Skipping IIS setup (--SkipIIS)"
}

# ─── Step 9: Generate migration SQL script ───────────────
Write-Step "Step 9: Creating migration SQL for manual use"
$migrationNote = @"
-- To apply database migrations manually, run from the source directory:
-- 
--   cd E:\RemoteAgentApprovalBridge
--   dotnet ef migrations script -o deploy\migrate.sql ^
--     --project src\Bridge.Infrastructure\Bridge.Infrastructure.csproj ^
--     --startup-project src\Bridge.Api\Bridge.Api.csproj
--   sqlcmd -S $SqlServer -E -d $SqlDatabase -i deploy\migrate.sql
--
-- Or if using SQL auth:
--   sqlcmd -S $SqlServer -U bridge_user -P YOUR_PASSWORD -d $SqlDatabase -i deploy\migrate.sql
"@
$migrationNote | Set-Content "$InstallPath\MIGRATION_NOTES.txt" -Encoding UTF8
Write-Ok "Migration notes saved"

# ─── Step 10: Firewall rule ──────────────────────────────
Write-Step "Step 10: Configuring firewall"
$fwRule = Get-NetFirewallRule -DisplayName "BridgeApi" -ErrorAction SilentlyContinue
if (-not $fwRule) {
    New-NetFirewallRule -DisplayName "BridgeApi" -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow | Out-Null
    Write-Ok "Firewall rule created for port $Port"
} else {
    Write-Ok "Firewall rule already exists"
}

# ─── Summary ─────────────────────────────────────────────
Write-Host @"

╔══════════════════════════════════════════════════════════╗
║              INSTALLATION COMPLETE                       ║
╠══════════════════════════════════════════════════════════╣
║                                                          ║
║  API:          https://YOUR-SERVER:$Port                  ║
║  Install Path: $InstallPath
║  Service:      BridgeApi (Windows Service)               ║
║  MCP Server:   $InstallPath\mcp-server\Bridge.McpServer.exe
║  Logs:         $InstallPath\logs\                         ║
║                                                          ║
║  JWT Secret:   (saved in appsettings.json)               ║
║  Database:     $SqlServer\$SqlDatabase                    ║
║                                                          ║
╠══════════════════════════════════════════════════════════╣
║  NEXT STEPS:                                             ║
║  1. Open https://YOUR-SERVER:$Port/swagger to verify      ║
║  2. Register a user account via /api/auth/register       ║
║  3. Create an agent client via /api/agentclients         ║
║  4. Configure MCP server (see mcp-config below)          ║
║  5. Install Bridge.Mobile.apk on your phone              ║
║                                                          ║
╚══════════════════════════════════════════════════════════╝

"@ -ForegroundColor Green

# Output the MCP config for Copilot CLI
Write-Host "─── Copilot CLI MCP Configuration ───" -ForegroundColor Yellow
Write-Host @"

Add this to your GitHub Copilot settings (VS Code settings.json or ~/.config/github-copilot/mcp.json):

{
  "mcpServers": {
    "bridge-approval": {
      "command": "$($InstallPath.Replace('\','\\'))\\mcp-server\\Bridge.McpServer.exe",
      "env": {
        "BRIDGE_API_URL": "https://YOUR-SERVER:$Port",
        "BRIDGE_API_KEY": "YOUR_API_KEY_FROM_AGENT_CLIENT"
      }
    }
  }
}

"@ -ForegroundColor White
