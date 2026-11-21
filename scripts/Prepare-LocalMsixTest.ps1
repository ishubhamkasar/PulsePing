[CmdletBinding()]
param([Parameter(Mandatory)][string]$Candidate, [Parameter(Mandatory)][string]$Baseline,
      [Parameter(Mandatory)][string]$SignTool)
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$output = Join-Path $root ('artifacts/local-msix-test/' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $output -Force | Out-Null
$keyDirectory = Join-Path ([IO.Path]::GetTempPath()) ('NetPing-signing-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $keyDirectory | Out-Null
$pfxPath = Join-Path $keyDirectory 'development.pfx'
$rsa = [Security.Cryptography.RSA]::Create(2048)
try {
    $identity = Get-Content (Join-Path $root 'packaging/Store/identity.json') -Raw | ConvertFrom-Json
    $request = [Security.Cryptography.X509Certificates.CertificateRequest]::new(
        $identity.Publisher, $rsa, [Security.Cryptography.HashAlgorithmName]::SHA256,
        [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $request.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509BasicConstraintsExtension]::new($false,$false,0,$true))
    $request.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509KeyUsageExtension]::new([Security.Cryptography.X509Certificates.X509KeyUsageFlags]::DigitalSignature,$true))
    $eku = [Security.Cryptography.OidCollection]::new()
    $null = $eku.Add([Security.Cryptography.Oid]::new('1.3.6.1.5.5.7.3.3'))
    $request.CertificateExtensions.Add([Security.Cryptography.X509Certificates.X509EnhancedKeyUsageExtension]::new($eku,$true))
    $cert = $request.CreateSelfSigned([DateTimeOffset]::UtcNow.AddMinutes(-5),[DateTimeOffset]::UtcNow.AddDays(7))
    $password = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
    [IO.File]::WriteAllBytes($pfxPath,$cert.Export([Security.Cryptography.X509Certificates.X509ContentType]::Pfx,$password))
    $publicCertificate = Join-Path $output 'NetPing-development.cer'
    [IO.File]::WriteAllBytes($publicCertificate,$cert.Export([Security.Cryptography.X509Certificates.X509ContentType]::Cert))
    $packages = @()
    foreach ($entry in @(@{Source=$Baseline;Name='PulsePing-baseline.msix'},@{Source=$Candidate;Name='NetPing-candidate.msix'})) {
        $destination = Join-Path $output $entry.Name
        Copy-Item -LiteralPath $entry.Source -Destination $destination
        & $SignTool sign /fd SHA256 /a /f $pfxPath /p $password $destination
        if ($LASTEXITCODE -ne 0) { throw 'Development package signing failed.' }
        $packages += @{Path=$destination;Source=[IO.Path]::GetFullPath($entry.Source);Sha256=(Get-FileHash $destination).Hash}
    }
    $evidence = [ordered]@{Purpose='Local development testing only; not Store upload';Certificate=$publicCertificate;Thumbprint=$cert.Thumbprint;Subject=$cert.Subject;Expires=$cert.NotAfter.ToUniversalTime().ToString('o');Trusted=$false;Packages=$packages}
    $evidence | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $output 'test-evidence.json')
    $evidence | ConvertTo-Json -Depth 5
} finally {
    # Only our exact temporary private-key file; no Windows certificate store was modified.
    if (Test-Path -LiteralPath $pfxPath) { Remove-Item -LiteralPath $pfxPath -Force }
    Remove-Item -LiteralPath $keyDirectory -ErrorAction SilentlyContinue
    $rsa.Dispose()
    if ($cert) { $cert.Dispose() }
    $password = $null
}
