# Dev loop: closes Playnite cleanly, installs the plugin, starts Playnite again.
& "$env:LOCALAPPDATA\Playnite\Playnite.DesktopApp.exe" --shutdown
$i = 0
while ((Get-Process Playnite.DesktopApp -ErrorAction SilentlyContinue) -and $i -lt 40) { Start-Sleep -Milliseconds 500; $i++ }
& "$PSScriptRoot\deploy.ps1"
if ($LASTEXITCODE -eq 0) { Start-Process "$env:LOCALAPPDATA\Playnite\Playnite.DesktopApp.exe" }
