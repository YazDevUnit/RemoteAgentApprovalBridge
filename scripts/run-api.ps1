#Requires -Version 5.1
<#
.SYNOPSIS
    Runs the Bridge API project with dotnet run.
#>

$ErrorActionPreference = "Stop"
$SolutionRoot = Split-Path -Parent $PSScriptRoot
$ProjectPath = Join-Path $SolutionRoot "src\Bridge.Api\Bridge.Api.csproj"

if (-not (Test-Path $ProjectPath)) {
    Write-Error "Project not found at $ProjectPath"
    exit 1
}

Write-Host "Starting Bridge API..." -ForegroundColor Cyan
Write-Host "  Project : $ProjectPath"
Write-Host "  URL     : https://localhost:5001"
Write-Host ""

dotnet run --project $ProjectPath --launch-profile "https"
