# Baut das Spiel nach releases\<Name>\Errlings.exe.   tools\build.ps1 [-Name dev] [-Test]
param([string]$Name = 'dev', [switch]$Test)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
if (-not (Test-Path "$root\unity\Assets\ThirdParty\TiltFive\TiltFive.dll")) { & "$PSScriptRoot\sdk-einsetzen.ps1" }
$exe = "$root\releases\$Name\Errlings.exe"
$log = "$root\releases\build-$Name.log"
New-Item -ItemType Directory -Force (Split-Path $exe) | Out-Null
$p = Start-Process $unity -ArgumentList "-batchmode -projectPath `"$root\unity`" -executeMethod Errlings.EditorTools.Build.Run -out `"$exe`" -logFile `"$log`"" -PassThru -Wait
if ($p.ExitCode -ne 0) {
    Get-Content $log | Select-String -Pattern 'error CS|Exception|License|BUILD ' | Select-Object -First 30
    throw "Build fehlgeschlagen, siehe $log"
}
Write-Host "Gebaut: $exe"
if ($Test) {
    $out = "$root\releases\selftest"
    Remove-Item -Recurse -Force $out -ErrorAction SilentlyContinue
    $t = Start-Process $exe -ArgumentList "-selftest `"$out`" -screen-width 1280 -screen-height 720 -logFile `"$root\releases\selftest.log`"" -PassThru
    if (-not $t.WaitForExit(240000)) { $t.Kill(); throw 'Selbsttest hängt' }
    Get-Content "$out\selftest.txt" -Encoding utf8
}
