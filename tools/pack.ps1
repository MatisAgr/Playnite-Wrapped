# Builds Release and packs it into dist\*.pext with Playnite's Toolbox (same file set as deploy.ps1).
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
dotnet build "$root\src\PlayniteWrapped" -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$out = "$root\src\PlayniteWrapped\bin\Release\net462"
$stage = "$root\obj\pack\PlayniteWrapped"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory $stage | Out-Null
Get-ChildItem $out -Exclude 'SQLNado.dll','Playnite.SDK.dll','Newtonsoft.Json.dll','*.pdb' | Copy-Item -Destination $stage -Recurse
New-Item -ItemType Directory "$root\dist" -Force | Out-Null
& "$env:LOCALAPPDATA\Playnite\Toolbox.exe" pack $stage "$root\dist"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Get-ChildItem "$root\dist\*.pext" | ForEach-Object { Write-Host "Paquet : $($_.Name) ($([math]::Round($_.Length / 1KB)) Ko)" }
