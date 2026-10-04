param(
    [string]$GamePath = 'E:\Steam\steamapps\common\StudentAge',
    [string]$PreviewImage = (Join-Path (Split-Path $PSScriptRoot -Parent) 'preview.jpg')
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'plugins\PengchengUniform\Textures'
$legacySource = Join-Path $root 'plugins\StudentEdgeTextureReplacer\Textures'
$dist = Join-Path $root 'dist'
$files = @(Get-ChildItem -LiteralPath $source -File -Recurse | Where-Object {
    $_.Extension -eq '.png' -or $_.Name -like '*skin_config.json'
})
$legacyFiles = @(Get-ChildItem -LiteralPath $legacySource -File -Recurse | Where-Object {
    $_.Extension -eq '.png' -or $_.Name -like '*skin_config.json'
})
if ($files.Count -eq 0 -or $legacyFiles.Count -eq 0) { throw 'New or legacy texture assets missing' }
# Git LFS pointers are not usable PNGs. Fail before creating a publishable package.
foreach ($file in (@($files) + @($legacyFiles)) | Where-Object Extension -eq '.png') {
    $stream = [IO.File]::OpenRead($file.FullName)
    try {
        $signature = New-Object byte[] 8
        if ($stream.Read($signature, 0, 8) -ne 8 -or [BitConverter]::ToString($signature) -ne '89-50-4E-47-0D-0A-1A-0A') {
            throw "Invalid PNG or Git LFS pointer: $($file.FullName). Run git lfs pull."
        }
    }
    finally { $stream.Dispose() }
}
function Copy-Textures([string]$destination, [string]$sourceRoot = $source, [object[]]$assets = $files) {
    foreach ($file in $assets) {
        $relative = $file.FullName.Substring($sourceRoot.Length).TrimStart('\', '/')
        $output = Join-Path $destination $relative
        New-Item -ItemType Directory -Force -Path (Split-Path $output -Parent) | Out-Null
        Copy-Item -LiteralPath $file.FullName -Destination $output
    }
}
function New-Package([string]$name) {
    $destination = Join-Path $dist $name
    if (Test-Path -LiteralPath $destination) { throw "Output exists: $destination. Move or remove this generated package before rebuilding." }
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    return $destination
}
if (-not (Test-Path -LiteralPath $PreviewImage)) { throw "Preview image missing: $PreviewImage" }
& (Join-Path $PSScriptRoot 'build.ps1') -GamePath $GamePath
$package = New-Package 'szuniformpack'
# The official 1.94 loader requires lowercase plugins directly under the Mod root.
Copy-Textures (Join-Path $package 'plugins\PengchengUniform\Textures')
Copy-Textures (Join-Path $package 'plugins\StudentEdgeTextureReplacer\Textures') $legacySource $legacyFiles
Copy-Item -LiteralPath (Join-Path $root 'build\PengchengUniform.dll') -Destination (Join-Path $package 'plugins')
Copy-Item -LiteralPath (Join-Path $root 'manifest.json') -Destination $package
Copy-Item -LiteralPath $PreviewImage -Destination (Join-Path $package 'preview.jpg')
Copy-Item -LiteralPath (Join-Path $root 'README.md') -Destination $package
New-Item -ItemType Directory -Path (Join-Path $package 'docs') | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'docs\LEGACY.md') -Destination (Join-Path $package 'docs')
Copy-Item -LiteralPath (Join-Path $root 'docs\WORKSHOP.bbcode') -Destination (Join-Path $package 'docs')
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $package
Write-Host "Mod content directory (new plugin + legacy textures): $package"
Write-Host "New assets: $($files.Count); preserved legacy assets: $($legacyFiles.Count). No legacy plugin DLL, BepInEx runtime, game DLLs or authoring scripts included."
