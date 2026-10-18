param([string]$GamePath = 'E:\Steam\steamapps\common\StudentAge')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$managed = Join-Path $GamePath 'StudentAge_Data\Managed'
$core = Join-Path $GamePath 'BepInEx\core'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$temp = Join-Path $env:TEMP ('uniform-diagnostics-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null
try {
    Get-ChildItem $core -Filter '*.dll' | Copy-Item -Destination $temp
    foreach ($name in @('UnityEngine.dll', 'UnityEngine.CoreModule.dll', 'Newtonsoft.Json.dll')) {
        Copy-Item (Join-Path $managed $name) $temp
    }
    $refs = @(Get-ChildItem $managed -Filter '*.dll' | ForEach-Object { '/reference:' + $_.FullName })
    $refs += @("/reference:$core\BepInEx.dll", "/reference:$core\0Harmony.dll")
    $output = Join-Path $temp 'DiagnosticsTests.exe'
    & $csc /noconfig /nologo /target:exe /platform:x64 /codepage:65001 /nostdlib+ "/out:$output" @refs (Join-Path $root 'src\ConflictDiagnostics.cs') (Join-Path $root 'tests\ConflictDiagnosticsTests.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed' }
    & $output
    if ($LASTEXITCODE -ne 0) { throw 'Diagnostics tests failed' }
} finally {
    Remove-Item -LiteralPath $temp -Recurse -Force
}
