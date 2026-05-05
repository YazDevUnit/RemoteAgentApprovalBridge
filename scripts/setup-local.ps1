#Requires -Version 5.1
<#
.SYNOPSIS
    Local development environment setup for Remote Agent Approval Bridge.
.DESCRIPTION
    Checks prerequisites, restores packages, builds the solution,
    verifies SQL Server connectivity, runs EF migrations, and seeds test data.
#>

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$SolutionRoot = Split-Path -Parent $PSScriptRoot

function Write-Step { param([string]$Message) Write-Host "`n==> $Message" -ForegroundColor Cyan }

# --- 1. Check .NET 9 SDK ---
Write-Step "Checking .NET 9 SDK"
$dotnetVersion = & dotnet --version 2>$null
if (-not $dotnetVersion -or -not $dotnetVersion.StartsWith("9.")) {
    Write-Error ".NET 9 SDK is required but was not found. Installed version: $dotnetVersion"
    exit 1
}
Write-Host "  Found .NET SDK $dotnetVersion"

# --- 2. Restore NuGet packages ---
Write-Step "Restoring NuGet packages"
Push-Location $SolutionRoot
try {
    dotnet restore
    if ($LASTEXITCODE -ne 0) { Write-Error "dotnet restore failed"; exit 1 }
} finally { Pop-Location }

# --- 3. Build solution ---
Write-Step "Building solution"
Push-Location $SolutionRoot
try {
    dotnet build -c Debug --no-restore
    if ($LASTEXITCODE -ne 0) { Write-Error "dotnet build failed"; exit 1 }
} finally { Pop-Location }

# --- 4. Check SQL Server connectivity ---
Write-Step "Checking SQL Server connectivity"
$ConnectionString = "Server=localhost,1433;Database=master;User Id=sa;Password=BridgeDb_2024!;TrustServerCertificate=True;Connect Timeout=5"
$maxRetries = 5
$connected = $false
for ($i = 1; $i -le $maxRetries; $i++) {
    try {
        $conn = New-Object System.Data.SqlClient.SqlConnection($ConnectionString)
        $conn.Open()
        $conn.Close()
        $connected = $true
        Write-Host "  SQL Server is reachable."
        break
    } catch {
        Write-Host "  Attempt $i/$maxRetries - SQL Server not ready: $($_.Exception.Message)"
        Start-Sleep -Seconds 3
    }
}
if (-not $connected) {
    Write-Warning "Could not connect to SQL Server. Ensure it is running (e.g. docker compose up sqlserver)."
    Write-Warning "Skipping migrations and seed steps."
    exit 0
}

# --- 5. Run EF migrations ---
Write-Step "Running EF migrations"
Push-Location $SolutionRoot
try {
    dotnet ef database update --project src/Bridge.Api/Bridge.Api.csproj --startup-project src/Bridge.Api/Bridge.Api.csproj
    if ($LASTEXITCODE -ne 0) { Write-Error "EF migrations failed"; exit 1 }
} finally { Pop-Location }

# --- 6. Seed test data ---
Write-Step "Seeding test data"
$SeedConnectionString = "Server=localhost,1433;Database=BridgeDb;User Id=sa;Password=BridgeDb_2024!;TrustServerCertificate=True"
$seedSql = @"
-- Create default admin user (password: Admin123!)
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Email = 'admin@bridge.local')
BEGIN
    INSERT INTO dbo.Users (Id, Email, PasswordHash, DisplayName, Role, CreatedAt, IsActive)
    VALUES (
        NEWID(),
        'admin@bridge.local',
        -- BCrypt hash of 'Admin123!'
        '`$2a`$11`$K3rZpHgr5FGKl5Zp0QbOXO8W5Hb0wEqGvFJnR1lY6UzKm9pVcW3Ym',
        'Admin',
        'Administrator',
        GETUTCDATE(),
        1
    );
    PRINT 'Seeded admin user: admin@bridge.local / Admin123!';
END
ELSE
    PRINT 'Admin user already exists.';

-- Create test agent client
IF NOT EXISTS (SELECT 1 FROM dbo.AgentClients WHERE Name = 'TestAgent')
BEGIN
    INSERT INTO dbo.AgentClients (Id, Name, ApiKey, Description, IsActive, CreatedAt)
    VALUES (
        NEWID(),
        'TestAgent',
        'test-agent-key-00000000-0000-0000-0000-000000000001',
        'Default test agent client for local development',
        1,
        GETUTCDATE()
    );
    PRINT 'Seeded test agent client: TestAgent';
END
ELSE
    PRINT 'Test agent client already exists.';
"@

try {
    $conn = New-Object System.Data.SqlClient.SqlConnection($SeedConnectionString)
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $seedSql
    $cmd.ExecuteNonQuery() | Out-Null
    $conn.Close()
    Write-Host "  Seed data applied successfully."
} catch {
    Write-Warning "Seeding failed: $($_.Exception.Message)"
    Write-Warning "This may be expected if the schema differs. Review and adjust the seed SQL."
}

Write-Step "Setup complete!"
Write-Host "  Admin user : admin@bridge.local / Admin123!"
Write-Host "  Agent key  : test-agent-key-00000000-0000-0000-0000-000000000001"
Write-Host ""
