# Erzeugt die Errling-Stimmen neu: Windows-Stimme Hedda sprechen lassen, dann formen.
$ErrorActionPreference = 'Stop'
$roh = Join-Path $env:TEMP 'errlings-stimmen'
New-Item -ItemType Directory -Force $roh | Out-Null
powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\sprich.ps1" $roh
python "$PSScriptRoot\formen.py" $roh (Join-Path $PSScriptRoot '..\..\unity\Assets\Errlings\Resources\Stimmen')
