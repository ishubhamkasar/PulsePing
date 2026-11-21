[CmdletBinding()]
param(
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release",

    [ValidatePattern("^win-(x64|arm64)$")]
    [string]$Runtime = "win-x64",

    [ValidatePattern("^\d+\.\d+\.\d+([-.][0-9A-Za-z.-]+)?$")]
    [string]$Version,

    [switch]$LegacyUpdateBridge
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot ".."))
$projectPath = Join-Path $repositoryRoot "src\PulsePing.Native\PulsePing.Native.csproj"
$artifactsRoot = Join-Path $repositoryRoot "artifacts"
[xml]$projectMetadata = Get-Content -LiteralPath $projectPath -Raw
if (-not $Version) { $Version = [string]$projectMetadata.Project.PropertyGroup[0].Version }
$variant = if ($LegacyUpdateBridge) { 'legacy-bridge' } else { 'standalone' }
$runDirectory = Join-Path $artifactsRoot ("$variant/" + [guid]::NewGuid().ToString('N'))
$publishDirectory = Join-Path $runDirectory "publish-$Runtime"
$releaseName = if ($LegacyUpdateBridge) { "PulsePing-v$Version-$Runtime.exe" } else { 'NetPing.exe' }
$releasePath = Join-Path $runDirectory $releaseName

if (-not (Test-Path -LiteralPath $projectPath -PathType Leaf)) {
    throw "Project file not found: $projectPath"
}

if (Test-Path -LiteralPath $publishDirectory) {
    $resolvedPublish = [System.IO.Path]::GetFullPath($publishDirectory)
    $resolvedArtifacts = [System.IO.Path]::GetFullPath($artifactsRoot)
    $allowedPrefix = $resolvedArtifacts.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar

    if (-not $resolvedPublish.StartsWith($allowedPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Refusing to remove a publish directory outside the artifacts folder: $resolvedPublish"
    }

    Remove-Item -LiteralPath $resolvedPublish -Recurse -Force
}

New-Item -ItemType Directory -Path $publishDirectory -Force | Out-Null

dotnet publish $projectPath `
    --configuration $Configuration `
    --runtime $Runtime `
    --self-contained true `
    --output $publishDirectory `
    -p:Version=$Version `
    -p:DistributionChannel=Standalone `
    "-p:LegacyUpdateBridge=$($LegacyUpdateBridge.IsPresent.ToString().ToLowerInvariant())" `
    "-p:BaseIntermediateOutputPath=$runDirectory/obj/" `
    "-p:BaseOutputPath=$runDirectory/bin/" `
    -p:ContinuousIntegrationBuild=true

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE."
}

$publishedExecutable = Join-Path $publishDirectory "NetPing.exe"
if (-not (Test-Path -LiteralPath $publishedExecutable -PathType Leaf)) {
    throw "Published executable not found: $publishedExecutable"
}

Copy-Item -LiteralPath $publishedExecutable -Destination $releasePath -Force
$hash = Get-FileHash -LiteralPath $releasePath -Algorithm SHA256
[ordered]@{Version=$Version;Variant=$variant;Executable=$releasePath;Sha256=$hash.Hash} |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $runDirectory 'build-evidence.json')

Write-Host "Built unsigned release: $releasePath"
Write-Host "SHA-256: $($hash.Hash)"
