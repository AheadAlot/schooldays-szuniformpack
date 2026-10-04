param([string]$OutputPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'preview.jpg'))
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path $PSScriptRoot -Parent
$images = @(Get-ChildItem -LiteralPath (Join-Path $root 'plugins\PengchengUniform\Textures\role_full\role_chensisi') -Filter '*.png' | Sort-Object Name)
if ($images.Count -ne 3) { throw 'Expected three uniform styles for the preview' }
$bitmap = New-Object System.Drawing.Bitmap 960, 640
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)
$font = New-Object System.Drawing.Font 'Arial', 26, ([System.Drawing.FontStyle]::Bold)
$smallFont = New-Object System.Drawing.Font 'Arial', 15
try {
    $graphics.Clear([System.Drawing.Color]::FromArgb(24, 34, 50))
    $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $graphics.DrawString('PENGCHENG UNIFORMS', $font, [System.Drawing.Brushes]::White, 32, 18)
    for ($i = 0; $i -lt 3; $i++) {
        $image = [System.Drawing.Image]::FromFile($images[$i].FullName)
        try {
            $scale = [Math]::Min(290 / $image.Width, 510 / $image.Height)
            $width = [int]($image.Width * $scale)
            $height = [int]($image.Height * $scale)
            $graphics.DrawImage($image, [int]($i * 320 + (320 - $width) / 2), [int](80 + (510 - $height) / 2), $width, $height)
        }
        finally { $image.Dispose() }
    }
    $graphics.DrawString('StudentAge 1.94  |  BepInEx 5  |  3 uniform styles', $smallFont, [System.Drawing.Brushes]::LightSteelBlue, 32, 600)
    $bitmap.Save($OutputPath, [System.Drawing.Imaging.ImageFormat]::Jpeg)
}
finally { $smallFont.Dispose(); $font.Dispose(); $graphics.Dispose(); $bitmap.Dispose() }
Write-Host "Created preview from the pack's own artwork: $OutputPath"
