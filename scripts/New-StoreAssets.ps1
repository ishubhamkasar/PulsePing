# Resize owner-approved artwork without changing its design.
[CmdletBinding()]
param()
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$destination = Join-Path $root 'packaging/Store/Assets'
New-Item -ItemType Directory -Path $destination -Force | Out-Null
$source = [Drawing.Image]::FromFile((Join-Path $root 'packaging/Store/Branding/AppLogo.png'))
function Write-Logo([int]$size, [string]$path) {
    $bitmap = [Drawing.Bitmap]::new($size, $size)
    $graphics = [Drawing.Graphics]::FromImage($bitmap)
    $attributes = [Drawing.Imaging.ImageAttributes]::new()
    try {
        $graphics.Clear([Drawing.Color]::Transparent)
        $graphics.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $attributes.SetWrapMode([Drawing.Drawing2D.WrapMode]::TileFlipXY)
        $graphics.DrawImage($source, [Drawing.Rectangle]::new(0,0,$size,$size), 0,0,$source.Width,$source.Height,[Drawing.GraphicsUnit]::Pixel,$attributes)
        $bitmap.Save($path, [Drawing.Imaging.ImageFormat]::Png)
    } finally { $attributes.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
}
try {
    foreach ($entry in @{StoreLogo=50; Square44x44Logo=44; Square150x150Logo=150}.GetEnumerator()) {
        Write-Logo $entry.Value (Join-Path $destination "$($entry.Key).png")
        foreach ($scale in 100,125,150,200,400) {
            Write-Logo ([int][Math]::Ceiling($entry.Value * $scale / 100)) (Join-Path $destination "$($entry.Key).scale-$scale.png")
        }
    }
    foreach ($size in 16,20,24,30,32,36,40,44,48,60,64,72,80,96,256) {
        foreach ($suffix in '', '_altform-unplated', '_altform-lightunplated') {
            Write-Logo $size (Join-Path $destination "Square44x44Logo.targetsize-$size$suffix.png")
        }
    }
    # ICO directory plus PNG-compressed frames for modern Windows.
    $sizes = @(16,20,24,32,40,48,64,96,128,256)
    $frames = @($sizes | ForEach-Object {
        $temp = Join-Path $destination "Square44x44Logo.targetsize-$_.png"
        if (-not (Test-Path -LiteralPath $temp)) { Write-Logo $_ $temp }
        ,([IO.File]::ReadAllBytes($temp))
    })
    $stream = [IO.File]::Create((Join-Path $root 'src/PulsePing.Native/pulseping.ico'))
    $writer = [IO.BinaryWriter]::new($stream)
    try {
        $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
        $offset = 6 + 16 * $sizes.Count
        for ($i=0; $i -lt $sizes.Count; $i++) {
            $dimension = if ($sizes[$i] -eq 256) { 0 } else { $sizes[$i] }
            $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
            $writer.Write([byte]0); $writer.Write([byte]0)
            $writer.Write([uint16]1); $writer.Write([uint16]32)
            $writer.Write([uint32]$frames[$i].Length); $writer.Write([uint32]$offset)
            $offset += $frames[$i].Length
        }
        foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
    } finally { $writer.Dispose(); $stream.Dispose() }
} finally { $source.Dispose() }
