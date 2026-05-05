#Requires -Version 5.1
<#
.SYNOPSIS
    Runs the MCP server with required environment variables.
#>

$ErrorActionPreference = "Stop"
$SolutionRoot = Split-Path -Parent $PSScriptRoot
$ProjectPath = Join-Path $SolutionRoot "src\Bridge.Mcp\Bridge.Mcp.csproj"

if (-not (Test-Path $ProjectPath)) {
    Write-Error "MCP project not found at $ProjectPath"
    exit 1
}

# Set environment variables for the MCP server
$env:BRIDGE_API_BASE_URL = "https://localhost:5001"
$env:BRIDGE_MCP_TRANSPORT = "stdio"
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ConnectionStrings__DefaultConnection = "Server=localhost,1433;Database=BridgeDb;User Id=sa;Password=BridgeDb_2024!;TrustServerCertificate=True"

Write-Host "Starting MCP Server..." -ForegroundColor Cyan
Write-Host "  Project   : $ProjectPath"
Write-Host "  API URL   : $env:BRIDGE_API_BASE_URL"
Write-Host "  Transport : $env:BRIDGE_MCP_TRANSPORT"
Write-Host ""

dotnet run --project $ProjectPath
