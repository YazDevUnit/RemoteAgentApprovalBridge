#Requires -Version 5.1
<#
.SYNOPSIS
    Drops and recreates the BridgeDb database.
#>

$ErrorActionPreference = "Stop"
$SolutionRoot = Split-Path -Parent $PSScriptRoot

$ConnectionString = "Server=localhost,1433;Database=master;User Id=sa;Password=BridgeDb_2024!;TrustServerCertificate=True"

Write-Host "Resetting database..." -ForegroundColor Yellow

# Drop existing database
$dropSql = @"
IF EXISTS (SELECT name FROM sys.databases WHERE name = 'BridgeDb')
BEGIN
    ALTER DATABASE [BridgeDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [BridgeDb];
    PRINT 'Database BridgeDb dropped.';
END
ELSE
    PRINT 'Database BridgeDb does not exist, nothing to drop.';
"@

try {
    $conn = New-Object System.Data.SqlClient.SqlConnection($ConnectionString)
    $conn.Open()
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = $dropSql
    $cmd.ExecuteNonQuery() | Out-Null
    $conn.Close()
    Write-Host "  Database dropped." -ForegroundColor Green
} catch {
    Write-Error "Failed to drop database: $($_.Exception.Message)"
    exit 1
}

# Recreate via EF migrations
Write-Host "  Recreating database via EF migrations..."
Push-Location $SolutionRoot
try {
    dotnet ef database update --project src/Bridge.Api/Bridge.Api.csproj --startup-project src/Bridge.Api/Bridge.Api.csproj
    if ($LASTEXITCODE -ne 0) { Write-Error "EF migrations failed"; exit 1 }
} finally { Pop-Location }

Write-Host "`nDatabase reset complete." -ForegroundColor Green
Write-Host "Run scripts\setup-local.ps1 to re-seed test data."
