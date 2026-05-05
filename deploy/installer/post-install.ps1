<#
.SYNOPSIS
    Post-installation script run by the Inno Setup installer.
.DESCRIPTION
    Configures appsettings.json, creates the database, installs the Windows Service,
    and opens the firewall port.
#>
param(
    [string]$InstallDir,
    [string]$SqlServer = "localhost",
    [string]$SqlDatabase = "BridgeDb",
    [int]$Port = 5001,
    [string]$InstallService = "1",
    [string]$SetupDb = "1"
)

$ErrorActionPreference = "Stop"
$logFile = Join-Path $InstallDir "logs\install.log"
New-Item -ItemType Directory -Path (Join-Path $InstallDir "logs") -Force | Out-Null

function Log($msg) {
    $ts = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
    "$ts  $msg" | Out-File $logFile -Append -Encoding UTF8
}

try {
    Log "=== Bridge API Post-Install Started ==="
    Log "InstallDir: $InstallDir"
    Log "SqlServer: $SqlServer"
    Log "SqlDatabase: $SqlDatabase"
    Log "Port: $Port"

    # ─── 1. Generate JWT Secret ────────────────────────────
    Log "Generating JWT secret..."
    $chars = 'abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*'
    $jwtSecret = -join (1..64 | ForEach-Object { $chars[(Get-Random -Maximum $chars.Length)] })

    # ─── 2. Configure appsettings.json ─────────────────────
    Log "Writing appsettings.json..."
    $configPath = Join-Path $InstallDir "appsettings.json"
    $prodConfigPath = Join-Path $InstallDir "appsettings.Production.json"

    if (Test-Path $prodConfigPath) {
        $config = Get-Content $prodConfigPath -Raw | ConvertFrom-Json
    } elseif (Test-Path $configPath) {
        $config = Get-Content $configPath -Raw | ConvertFrom-Json
    } else {
        Log "ERROR: No config template found"
        exit 1
    }

    $connStr = "Server=$SqlServer;Database=$SqlDatabase;Trusted_Connection=true;TrustServerCertificate=true;MultipleActiveResultSets=true"
    $config.ConnectionStrings.DefaultConnection = $connStr
    $config.Jwt.Secret = $jwtSecret

    $config | ConvertTo-Json -Depth 10 | Set-Content $configPath -Encoding UTF8
    Log "appsettings.json configured"

    # ─── 3. Create Database ────────────────────────────────
    if ($SetupDb -eq "1") {
        Log "Setting up database..."

        $sqlcmd = Get-Command sqlcmd -ErrorAction SilentlyContinue
        if ($sqlcmd) {
            # Check if database exists
            $dbCheck = sqlcmd -S $SqlServer -E -Q "SELECT DB_ID('$SqlDatabase')" -h -1 2>&1
            if ($dbCheck -match "NULL" -or -not $dbCheck) {
                sqlcmd -S $SqlServer -E -Q "CREATE DATABASE [$SqlDatabase]" 2>&1 | Out-Null
                Log "Database '$SqlDatabase' created"
            } else {
                Log "Database '$SqlDatabase' already exists"
            }

            # Apply migrations
            $migrateSql = Join-Path $InstallDir "migrate.sql"
            if (Test-Path $migrateSql) {
                sqlcmd -S $SqlServer -E -d $SqlDatabase -i $migrateSql 2>&1 | Out-Null
                Log "Migrations applied from migrate.sql"
            } else {
                Log "WARNING: migrate.sql not found - skipping migrations"
            }
        } else {
            Log "WARNING: sqlcmd not found. Install SQL Server command line tools or apply migrate.sql manually."
        }
    } else {
        Log "Skipping database setup (user opted out)"
    }

    # ─── 4. Install Windows Service ────────────────────────
    if ($InstallService -eq "1") {
        Log "Installing Windows Service..."
        $serviceName = "BridgeApi"
        $exePath = Join-Path $InstallDir "Bridge.Api.exe"

        # Stop and delete existing service
        $existing = Get-Service -Name $serviceName -ErrorAction SilentlyContinue
        if ($existing) {
            Stop-Service $serviceName -Force -ErrorAction SilentlyContinue
            Start-Sleep 2
            sc.exe delete $serviceName 2>&1 | Out-Null
            Start-Sleep 2
            Log "Removed existing service"
        }

        # Create new service
        sc.exe create $serviceName binPath= "`"$exePath`"" start= auto displayname= "Remote Agent Approval Bridge" 2>&1 | Out-Null
        sc.exe description $serviceName "Remote Agent Approval Bridge - Human-in-the-loop approval API for AI agents" 2>&1 | Out-Null
        sc.exe failure $serviceName reset= 86400 actions= restart/60000/restart/60000/restart/60000 2>&1 | Out-Null

        # Set environment variables for the service
        $regPath = "HKLM:\SYSTEM\CurrentControlSet\Services\$serviceName"
        $envVars = @(
            "ASPNETCORE_ENVIRONMENT=Production",
            "ASPNETCORE_URLS=https://0.0.0.0:$Port"
        )
        Set-ItemProperty $regPath -Name Environment -Value $envVars -Type MultiString

        # Start service
        Start-Service $serviceName -ErrorAction SilentlyContinue
        Start-Sleep 3

        $svc = Get-Service $serviceName -ErrorAction SilentlyContinue
        if ($svc -and $svc.Status -eq "Running") {
            Log "Service '$serviceName' is RUNNING on port $Port"
        } else {
            Log "WARNING: Service status: $($svc.Status). Check Event Viewer."
        }
    } else {
        Log "Skipping service installation (user opted out)"
    }

    # ─── 5. Firewall Rule ─────────────────────────────────
    Log "Configuring firewall..."
    $fwRule = Get-NetFirewallRule -DisplayName "BridgeApi" -ErrorAction SilentlyContinue
    if (-not $fwRule) {
        New-NetFirewallRule -DisplayName "BridgeApi" -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow -Description "Remote Agent Approval Bridge API" | Out-Null
        Log "Firewall rule created for port $Port"
    } else {
        Log "Firewall rule already exists"
    }

    # ─── 6. Save install info ─────────────────────────────
    @{
        InstalledAt = (Get-Date).ToString("o")
        Version = "1.0.0"
        Port = $Port
        SqlServer = $SqlServer
        Database = $SqlDatabase
        ServiceName = "BridgeApi"
    } | ConvertTo-Json | Set-Content (Join-Path $InstallDir "install-info.json") -Encoding UTF8

    Log "=== Post-Install COMPLETE ==="

} catch {
    Log "ERROR: $($_.Exception.Message)"
    Log $_.ScriptStackTrace
    # Don't throw — let installer finish
}
