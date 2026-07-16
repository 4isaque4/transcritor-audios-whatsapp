param(
    [Parameter(Mandatory = $true)]
    [string]$PublishDir
)

$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $PublishDir).Path
$installRoot = Join-Path $env:LOCALAPPDATA 'Programs\WhatsAppAudioTranscriber'
New-Item -ItemType Directory -Force -Path $installRoot | Out-Null
Copy-Item -Path (Join-Path $source '*') -Destination $installRoot -Recurse -Force

$shortcutDir = Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'
$shortcutPath = Join-Path $shortcutDir 'Transcritor do WhatsApp.lnk'
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = Join-Path $installRoot 'WhatsAppAudioTranscriber.App.exe'
$shortcut.WorkingDirectory = $installRoot
$shortcut.Description = 'Transcreve audios do WhatsApp localmente com Ctrl+Alt+T'
$shortcut.Save()

Write-Output "Installed: $installRoot"
Write-Output "Shortcut: $shortcutPath"
