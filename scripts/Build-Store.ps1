[CmdletBinding()]
param(
    [string]$IdentityPath,
    [string]$MakeAppxPath,
    [string]$MakePriPath,
    [switch]$PayloadOnly
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$project = Join-Path $root 'src/PulsePing.Native/PulsePing.Native.csproj'
[xml]$projectXml = Get-Content -LiteralPath $project -Raw
$version = [version]([string]$projectXml.Project.PropertyGroup[0].Version)
$packageVersion = '{0}.{1}.{2}.0' -f $version.Major, $version.Minor, $version.Build
if (-not $PayloadOnly) {
    if (-not $IdentityPath) { throw 'IdentityPath is required. Copy the exact identity from Partner Center Product identity; do not invent values. Use -PayloadOnly while awaiting authentication.' }
    $identity = Get-Content -LiteralPath $IdentityPath -Raw | ConvertFrom-Json
    foreach ($field in 'Name','Publisher','PublisherDisplayName','VerifiedFrom','VerifiedOn') {
        if (-not $identity.PSObject.Properties[$field] -or [string]::IsNullOrWhiteSpace($identity.$field)) {
            throw "Verified identity field missing: $field"
        }
    }
    if ($identity.Name -notmatch '^[A-Za-z0-9.-]{3,50}$' -or $identity.Publisher -notmatch '^CN=') { throw 'Invalid Partner Center identity format.' }
    if (-not $MakeAppxPath) {
        $kit = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10/bin'
        $MakeAppxPath = Get-ChildItem -Path "$kit/*/x64/makeappx.exe" -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
    }
    if (-not $MakeAppxPath -or -not (Test-Path -LiteralPath $MakeAppxPath -PathType Leaf)) { throw 'Windows SDK MakeAppx.exe is required. Supply -MakeAppxPath or install the Windows SDK packaging tools.' }
    if (-not $MakePriPath) { $MakePriPath = Join-Path (Split-Path $MakeAppxPath) 'makepri.exe' }
    if (-not (Test-Path -LiteralPath $MakePriPath)) { throw 'MakePri.exe is required for scale-qualified icons.' }
}
# Fresh output and intermediate trees prevent stale standalone/Store binaries being mixed.
$run = Join-Path $root ('artifacts/store/' + [guid]::NewGuid().ToString('N'))
$payload = Join-Path $run 'payload'
New-Item -ItemType Directory -Path $payload -Force | Out-Null
dotnet publish $project -c Release -r win-x64 --self-contained true -o $payload `
    -p:DistributionChannel=Store -p:PublishSingleFile=false -p:PublishTrimmed=false `
    -p:IncludeNativeLibrariesForSelfExtract=false -p:ContinuousIntegrationBuild=true `
    "-p:BaseIntermediateOutputPath=$run/obj/" "-p:BaseOutputPath=$run/bin/"
if ($LASTEXITCODE -ne 0) { throw "Store publish failed: $LASTEXITCODE" }
foreach ($file in 'PulsePing.exe','PulsePing.dll','coreclr.dll','System.Windows.Forms.dll','System.Drawing.Common.dll') {
    if (-not (Test-Path -LiteralPath (Join-Path $payload $file))) { throw "Self-contained payload missing $file" }
}
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $payload
Copy-Item -LiteralPath (Join-Path $root 'PRIVACY.md') -Destination $payload
if ($PayloadOnly) {
    Write-Host "Store development payload: $payload"
    Write-Host 'No MSIX created: identity and packaging validation still required.'
    return
}
Copy-Item -LiteralPath (Join-Path $root 'packaging/Store/Assets') -Destination $payload -Recurse
[xml]$manifest = Get-Content -LiteralPath (Join-Path $root 'packaging/Store/AppxManifest.xml') -Raw
$manifest.Package.Identity.SetAttribute('Name', [string]$identity.Name)
$manifest.Package.Identity.SetAttribute('Publisher', [string]$identity.Publisher)
$manifest.Package.Identity.SetAttribute('Version', $packageVersion)
$manifest.Package.Properties.PublisherDisplayName = [string]$identity.PublisherDisplayName
$manifest.Save((Join-Path $payload 'AppxManifest.xml'))
$priConfig = Join-Path $run 'priconfig.xml'
& $MakePriPath createconfig /cf $priConfig /dq en-US /pv 10.0.0 /o
if ($LASTEXITCODE -ne 0) { throw 'MakePRI configuration failed.' }
& $MakePriPath new /pr $payload /cf $priConfig /mn (Join-Path $payload 'AppxManifest.xml') /of (Join-Path $payload 'resources.pri') /o
if ($LASTEXITCODE -ne 0) { throw 'MakePRI resource indexing failed.' }
$package = Join-Path $run "PulsePing_${packageVersion}_x64.msix"
# Keep MakeAppx semantic validation enabled: never pass /nv.
& $MakeAppxPath pack /d $payload /p $package
if ($LASTEXITCODE -ne 0) { throw "MakeAppx validation/pack failed: $LASTEXITCODE" }
$unpacked = Join-Path $run 'unpacked'
& $MakeAppxPath unpack /p $package /d $unpacked
if ($LASTEXITCODE -ne 0) { throw "MakeAppx unpack failed: $LASTEXITCODE" }
[xml]$actual = Get-Content -LiteralPath (Join-Path $unpacked 'AppxManifest.xml') -Raw
if ($actual.Package.Identity.Name -cne $identity.Name -or $actual.Package.Identity.Publisher -cne $identity.Publisher -or $actual.Package.Identity.Version -ne $packageVersion) {
    throw 'Packaged identity/version does not match the verified inputs.'
}
@{
    Package = $package; Sha256 = (Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash
    Identity = $identity; Version = $packageVersion; Channel = 'Store'; CandidateOnly = $true
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $run 'package-evidence.json')
Write-Host "Unsigned development MSIX: $package"
Write-Host 'Not installed, signed, certified or approved for release. No certificates were created or trusted.'
