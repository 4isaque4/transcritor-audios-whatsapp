param(
    [Parameter(Mandatory = $true)]
    [string]$PublishDir
)

$ErrorActionPreference = 'Stop'
$resolved = (Resolve-Path -LiteralPath $PublishDir).Path
$required = @(
    'WhatsAppAudioTranscriber.App.exe',
    'vendor\ffmpeg\ffmpeg.exe',
    'vendor\whisper\whisper-cli.exe',
    'vendor\whisper\whisper.dll',
    'vendor\models\ggml-large-v3-turbo-q5_0.bin',
    'vendor\diarization\segmentation\model.onnx',
    'vendor\diarization\embedding\3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx',
    'sherpa-onnx-c-api.dll',
    'onnxruntime.dll',
    'THIRD-PARTY-NOTICES.md'
)

foreach ($relative in $required) {
    $path = Join-Path $resolved $relative
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Missing package file: $relative"
    }
}

$privateArtifacts = Get-ChildItem -LiteralPath $resolved -Recurse -File |
    Where-Object {
        $_.FullName -match '\\Temp\\' -or
        $_.Name -match 'transcript' -or
        $_.Extension -eq '.ogg' -or
        $_.Extension -eq '.wav'
    }
if ($privateArtifacts) {
    throw "Package contains audio or transcript artifacts: $($privateArtifacts.FullName -join ', ')"
}

$model = Join-Path $resolved 'vendor\models\ggml-large-v3-turbo-q5_0.bin'
$modelHash = (Get-FileHash -LiteralPath $model -Algorithm SHA256).Hash
if ($modelHash -ne '394221709CD5AD1F40C46E6031CA61BCE88931E6E088C188294C6D5A55FFA7E2') {
    throw "Unexpected Whisper model hash: $modelHash"
}

$ffmpeg = Join-Path $resolved 'vendor\ffmpeg\ffmpeg.exe'
$ffmpegHash = (Get-FileHash -LiteralPath $ffmpeg -Algorithm SHA256).Hash
if ($ffmpegHash -ne '1326DDE4C84FF1F96FE6B8916C5BED29E163E9B5DCCF995F6F3DB069D143EC5E') {
    throw "Unexpected FFmpeg hash: $ffmpegHash"
}

Write-Output "Package verification passed: $resolved"
