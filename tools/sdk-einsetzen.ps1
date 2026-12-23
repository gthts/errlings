# Kopiert die Tilt-Five-SDK-DLLs (passend zum installierten Treiber 1.4.x) in das Unity-Projekt.
# Das SDK 1.5-beta aus SDK\UnityPlugin wird vom Treiber 1.4.2 abgewiesen ("Incompatible client").
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$demo = 'C:\Program Files\TiltFive\Demos\Marbles\mARbles_Data'
$ziel = Join-Path $root 'unity\Assets\ThirdParty\TiltFive'
New-Item -ItemType Directory -Force "$ziel\x86_64" | Out-Null
Copy-Item "$demo\Managed\TiltFive.dll" $ziel -Force
Copy-Item "$demo\Plugins\x86_64\TiltFiveUnity.dll" "$ziel\x86_64" -Force
Write-Host "Tilt-Five-SDK eingesetzt: $ziel"
