# Packt das Release als Portable-ZIP und Installer und stellt beides auf GitHub bereit.
#   tools\veroeffentlichen.ps1 [-NurPacken]
# Vorher: bauen, testen, committen und release-x.y.z taggen.
param([switch]$NurPacken)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root '..\werkzeuge'
$version = [regex]::Match((Get-Content "$root\unity\ProjectSettings\ProjectSettings.asset" -Raw), 'bundleVersion: (\S+)').Groups[1].Value
$tag = "release-$version"
$build = "$root\releases\$tag"
if (-not (Test-Path "$build\Errlings.exe")) { throw "Kein Bau in $build" }

$paket = "$root\releases\paket"
if (Test-Path $paket) { Remove-Item -Recurse -Force $paket }
New-Item -ItemType Directory "$paket\Errlings" | Out-Null
Get-ChildItem $build | Where-Object Name -notlike '*_BackUpThisFolder_*' | Copy-Item -Destination "$paket\Errlings" -Recurse
Compress-Archive "$paket\Errlings" "$paket\Errlings-portable.zip"
& "$tools\innosetup\ISCC.exe" /Qp "/DVersion=$version" "/DQuelle=$paket\Errlings" "/DZiel=$paket" "$PSScriptRoot\installer.iss"
if ($LASTEXITCODE -ne 0) { throw 'Installer nicht gebaut' }
if ($NurPacken) { Get-ChildItem $paket -File | Select-Object Name, Length; return }

$gh = "$tools\gh\bin\gh.exe"
git -C $root push origin main $tag
if ($LASTEXITCODE -ne 0) { throw 'Push fehlgeschlagen' }
$notes = "Errlings $version for Windows (64 bit).`n`n- **Errlings-Setup.exe**: installer, no administrator rights needed`n- **Errlings-portable.zip**: unpack anywhere and run Errlings.exe"
& $gh release create $tag "$paket\Errlings-Setup.exe" "$paket\Errlings-portable.zip" --repo gthts/errlings --title "Errlings $version" --notes $notes --latest
if ($LASTEXITCODE -ne 0) { throw 'Release nicht angelegt' }
