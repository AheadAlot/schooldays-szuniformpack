param(
    [string]$GamePath = 'E:\Steam\steamapps\common\StudentAge',
    [string]$OutputDirectory = (Join-Path (Split-Path $PSScriptRoot -Parent) 'build')
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GamePath 'StudentAge_Data\Managed'
$core = Join-Path $GamePath 'BepInEx\core'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
foreach ($path in @($csc, "$core\BepInEx.dll", "$core\0Harmony.dll", "$managed\Assembly-CSharp.dll")) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Required build dependency not found: $path" }
}
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$output = Join-Path $OutputDirectory 'PengchengUniform.dll'
$references = @(Get-ChildItem -LiteralPath $managed -Filter '*.dll' | ForEach-Object { '/reference:' + $_.FullName })
$references += @("/reference:$core\BepInEx.dll", "/reference:$core\0Harmony.dll")
$sources = @(Get-ChildItem -LiteralPath (Join-Path (Split-Path $PSScriptRoot -Parent) 'src') -Filter '*.cs' | ForEach-Object { $_.FullName })
& $csc /noconfig /nologo /target:library /platform:anycpu /codepage:65001 /optimize+ /nostdlib+ "/out:$output" @references @sources
if ($LASTEXITCODE -ne 0) { throw "Plugin compilation failed (exit $LASTEXITCODE)" }
Write-Host "Built AnyCPU BepInEx 5 plugin: $output"
