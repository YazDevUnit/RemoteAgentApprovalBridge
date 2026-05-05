#Requires -Version 5.1
<#
.SYNOPSIS
    Runs all tests in the solution.
#>

$ErrorActionPreference = "Stop"
$SolutionRoot = Split-Path -Parent $PSScriptRoot

Write-Host "Running all tests..." -ForegroundColor Cyan
Write-Host ""

Push-Location $SolutionRoot
try {
    dotnet test --verbosity normal
    if ($LASTEXITCODE -ne 0) {
        Write-Error "One or more tests failed."
        exit 1
    }
    Write-Host "`nAll tests passed." -ForegroundColor Green
} finally { Pop-Location }
