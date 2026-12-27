# Packt das Release als Portable-ZIP und Installer und stellt beides auf GitHub bereit.
#   tools\veroeffentlichen.ps1 [-NurPacken]
# Vorher: bauen, testen, committen und release-x.y.z taggen.
param([switch]$NurPacken)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$tools = Join-Path $root '..\werkzeuge'
$version = [regex]::Match((Get-Content "$root\unity\ProjectSettings\ProjectSettings.asset" -Raw), 'bundleVersion: (\S+)').Groups[1].Value
$tag = "release-$version"
$setup = "Errlings-$version-Setup.exe"
$zip = "Errlings-$version-portable.zip"
$build = "$root\releases\$tag"
if (-not (Test-Path "$build\Errlings.exe")) { throw "Kein Bau in $build" }

$paket = "$root\releases\paket"
if (Test-Path $paket) { Remove-Item -Recurse -Force $paket }
New-Item -ItemType Directory "$paket\Errlings" | Out-Null
Get-ChildItem $build | Where-Object Name -notlike '*_BackUpThisFolder_*' | Copy-Item -Destination "$paket\Errlings" -Recurse
Compress-Archive "$paket\Errlings" "$paket\$zip"
& "$tools\innosetup\ISCC.exe" /Qp "/DVersion=$version" "/DQuelle=$paket\Errlings" "/DZiel=$paket" "$PSScriptRoot\installer.iss"
if ($LASTEXITCODE -ne 0) { throw 'Installer nicht gebaut' }
if ($NurPacken) { Get-ChildItem $paket -File | Select-Object Name, Length; return }

$gh = "$tools\gh\bin\gh.exe"
git -C $root push origin main $tag
if ($LASTEXITCODE -ne 0) { throw 'Push fehlgeschlagen' }
$notes = "Errlings $version for Windows (64 bit).`n`n- **$setup**: installer, no administrator rights needed`n- **$zip**: unpack anywhere and run Errlings.exe"
& $gh release create $tag "$paket\$setup" "$paket\$zip" --repo gthts/errlings --title "Errlings $version" --notes $notes --latest
if ($LASTEXITCODE -ne 0) { throw 'Release nicht angelegt' }

# Die Dateinamen tragen die Version: Download-Links der Startseite nachziehen
$readme = "$root\README.md"
$alt = [IO.File]::ReadAllText($readme)
$neu = $alt -replace 'releases/(latest/download|download/release-[\d.]+)/Errlings-[\d.]*-?Setup\.exe', "releases/download/$tag/$setup"
$neu = $neu -replace 'releases/(latest/download|download/release-[\d.]+)/Errlings-[\d.]*-?portable\.zip', "releases/download/$tag/$zip"
if ($neu -ne $alt) {
    [IO.File]::WriteAllText($readme, $neu, (New-Object Text.UTF8Encoding $false))
    git -C $root commit -m "Download-Links auf $version" -- README.md
    git -C $root push origin main
    if ($LASTEXITCODE -ne 0) { throw 'README nicht gepusht' }
}
