# Baut die Simulation samt Tests ohne Unity und führt sie aus.  tools\test.ps1 [balance|oekonomie]
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$csc = Join-Path $root '..\werkzeuge\roslyn\tasks\net472\csc.exe'
$fw = (Get-ChildItem 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App' -Directory | Where-Object Name -like '8.*' | Select-Object -Last 1).FullName
$out = Join-Path $root 'tests\out'
New-Item -ItemType Directory -Force $out | Out-Null
$sources = @(Get-ChildItem (Join-Path $root 'unity\Assets\Errlings\Sim'), (Join-Path $root 'unity\Assets\Errlings\Logic') -Recurse -Filter *.cs) + @(Get-ChildItem (Join-Path $root 'tests') -Filter *.cs)
$refs = Get-ChildItem $fw -Filter *.dll | Where-Object { $_.Name -match '^(System\.Private\.CoreLib|System\.Runtime|System\.Console|System\.Collections|System\.Linq|netstandard)\.dll$' }
$arguments = @('-noconfig', '-nologo', '-nostdlib', '-optimize', '-debug:portable', '-langversion:9', '-target:exe', "-out:$out\ErrlingsTests.dll")
$arguments += $refs | ForEach-Object { "-reference:$($_.FullName)" }
$arguments += $sources | ForEach-Object { $_.FullName }
& $csc @arguments
if ($LASTEXITCODE -ne 0) { exit 1 }
$version = Split-Path $fw -Leaf
Set-Content "$out\ErrlingsTests.runtimeconfig.json" "{`"runtimeOptions`":{`"tfm`":`"net8.0`",`"framework`":{`"name`":`"Microsoft.NETCore.App`",`"version`":`"$version`"}}}" -Encoding ascii
dotnet "$out\ErrlingsTests.dll" @args
exit $LASTEXITCODE

