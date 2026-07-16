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

$desktopDir = [Environment]::GetFolderPath('Desktop')
$dropShortcutName = 'Transcrever ' + [char]0x00E1 + 'udio.lnk'
$dropShortcutPath = Join-Path $desktopDir $dropShortcutName
$badShortcutName = 'Transcrever ' + [char]0x00C3 + [char]0x00A1 + 'udio.lnk'
$badShortcutPath = Join-Path $desktopDir $badShortcutName
if (Test-Path -LiteralPath $badShortcutPath) {
    Remove-Item -LiteralPath $badShortcutPath -Force
}
$dropShortcut = $shell.CreateShortcut($dropShortcutPath)
$dropShortcut.TargetPath = Join-Path $installRoot 'WhatsAppAudioTranscriber.App.exe'
$dropShortcut.WorkingDirectory = $installRoot
$dropShortcut.IconLocation = Join-Path $installRoot 'WhatsAppAudioTranscriber.App.exe'
$dropShortcut.Description = 'Arraste um ou mais arquivos de audio para transcrever e separar as vozes localmente'
$dropShortcut.Save()

Write-Output "Installed: $installRoot"
Write-Output "Shortcut: $shortcutPath"
Write-Output "Drop shortcut: $dropShortcutPath"
