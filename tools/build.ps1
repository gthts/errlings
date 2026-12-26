# Baut das Spiel nach releases\<Name>\Errlings.exe.   tools\build.ps1 [-Name dev] [-Test [-MitSdk]]
# -MitSdk startet im Selbsttest auch das Tilt-Five-SDK. Nur verwenden, wenn keine Brille angesteckt ist!
param([string]$Name = 'dev', [switch]$Test, [switch]$MitSdk)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe'
if (-not (Test-Path "$root\unity\Assets\ThirdParty\TiltFive\Resources\pluginversion.txt")) { & "$PSScriptRoot\sdk-einsetzen.ps1" }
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
    $extra = if ($MitSdk) { '-mitbrillen' } else { '' }
    $t = Start-Process $exe -ArgumentList "$extra -selftest `"$out`" -screen-width 1280 -screen-height 720 -logFile `"$root\releases\selftest.log`"" -PassThru
    # Mit niedriger Priorität: Nebenher wird gespielt oder getestet. Darum auch die großzügige Frist.
    $t.PriorityClass = 'Idle'
    if (-not $t.WaitForExit(480000)) { $t.Kill(); throw 'Selbsttest hängt' }
    Get-Content "$out\selftest.txt" -Encoding utf8
}
