# Builds Release and packs it into dist\*.pext with Playnite's Toolbox (same file set as deploy.ps1).
param([string]$Toolbox = "$env:LOCALAPPDATA\Playnite\Toolbox.exe")
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (-not (Test-Path $Toolbox)) {
    Write-Error "Toolbox.exe not found at $Toolbox. Install Playnite or pass -Toolbox <path>."; exit 1
}
dotnet build "$root\src\PlayniteWrapped" -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$out = "$root\src\PlayniteWrapped\bin\Release\net462"
$stage = "$root\obj\pack\PlayniteWrapped"
if (Test-Path $stage) { Remove-Item $stage -Recurse -Force }
New-Item -ItemType Directory $stage | Out-Null
Get-ChildItem $out -Exclude 'SQLNado.dll','Playnite.SDK.dll','Newtonsoft.Json.dll','*.pdb' | Copy-Item -Destination $stage -Recurse
New-Item -ItemType Directory "$root\dist" -Force | Out-Null
& $Toolbox pack $stage "$root\dist"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Get-ChildItem "$root\dist\*.pext" | ForEach-Object { Write-Host "Package : $($_.Name) ($([math]::Round($_.Length / 1KB)) KB)" }
