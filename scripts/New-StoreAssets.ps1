# Render the repository's existing icon; no new branding or generated artwork.
[CmdletBinding()]
param()
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$destination = Join-Path $root 'packaging/Store/Assets'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$icon = [Drawing.Icon]::new((Join-Path $root 'src/PulsePing.Native/pulseping.ico'), 256, 256)
$source = $icon.ToBitmap()
try {
    $sizes = @{ StoreLogo = 50; Square44x44Logo = 44; Square150x150Logo = 150 }
    foreach ($name in $sizes.Keys) {
        $size = $sizes[$name]
        $bitmap = [Drawing.Bitmap]::new($size, $size)
        $graphics = [Drawing.Graphics]::FromImage($bitmap)
        try {
            $graphics.Clear([Drawing.Color]::Transparent)
            $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $graphics.DrawImage($source, 0, 0, $size, $size)
            $bitmap.Save((Join-Path $destination "$name.png"), [Drawing.Imaging.ImageFormat]::Png)
        }
        finally { $graphics.Dispose(); $bitmap.Dispose() }
    }
}
finally { $source.Dispose(); $icon.Dispose() }
