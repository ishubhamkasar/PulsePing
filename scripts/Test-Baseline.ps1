[CmdletBinding()]
param([switch]$KnownDefects)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Push-Location $repositoryRoot
try {
    if ($KnownDefects) {
        dotnet run --project tests/PulsePing.RegressionChecks/Checks.csproj -- --known-defects
        $result = $LASTEXITCODE
    } else {
        dotnet run --project tests/PulsePing.UpdateChecks/Checks.csproj
        if ($LASTEXITCODE -ne 0) { throw 'Original updater checks failed.' }
        dotnet run --project tests/NetPing.RecoveryChecks/Checks.csproj
        if ($LASTEXITCODE -ne 0) { throw 'Update recovery checks failed.' }
        dotnet run --project tests/PulsePing.RegressionChecks/Checks.csproj
        $result = $LASTEXITCODE
    }
    if ($result -ne 0) { throw "Test suite failed with exit code $result. See individual FAIL results above." }
} finally {
    Pop-Location
}
