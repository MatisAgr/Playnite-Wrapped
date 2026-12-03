# Builds the plugin and installs it into the local Playnite. Playnite must be closed.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if (Get-Process Playnite.DesktopApp, Playnite.FullscreenApp -ErrorAction SilentlyContinue) {
    Write-Host 'Ferme Playnite avant de deployer.'; exit 1
}
dotnet build "$root\src\PlayniteWrapped" -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$out = "$root\src\PlayniteWrapped\bin\Release\net462"
$dest = "$env:APPDATA\Playnite\Extensions\PlayniteWrapped"
if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
New-Item -ItemType Directory $dest | Out-Null
# Playnite already ships these assemblies; shipping our copy would be redundant.
Get-ChildItem $out -Exclude 'SQLNado.dll','Playnite.SDK.dll','Newtonsoft.Json.dll','*.pdb' |
    Copy-Item -Destination $dest -Recurse
Write-Host "Installe dans $dest"
