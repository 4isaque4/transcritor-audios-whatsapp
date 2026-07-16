$ErrorActionPreference = 'Stop'

$repository = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$segmentation = Join-Path $repository 'vendor\diarization\segmentation\model.onnx'
$embedding = Join-Path $repository 'vendor\diarization\embedding\3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx'
$segmentationUrl = 'https://github.com/k2-fsa/sherpa-onnx/releases/download/speaker-segmentation-models/sherpa-onnx-pyannote-segmentation-3-0.tar.bz2'
$embeddingUrl = 'https://github.com/k2-fsa/sherpa-onnx/releases/download/speaker-recongition-models/3dspeaker_speech_eres2net_base_sv_zh-cn_3dspeaker_16k.onnx'

New-Item -ItemType Directory -Force -Path (Split-Path $segmentation), (Split-Path $embedding) | Out-Null

$scratchRoot = Join-Path $repository 'scratch'
$job = Join-Path $scratchRoot ('diarization-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force -Path $job | Out-Null

try {
    if (-not (Test-Path -LiteralPath $segmentation -PathType Leaf) -or (Get-Item $segmentation).Length -eq 0) {
        $archive = Join-Path $job 'segmentation.tar.bz2'
        Invoke-WebRequest -Uri $segmentationUrl -OutFile $archive
        & tar.exe -xf $archive -C $job
        if ($LASTEXITCODE -ne 0) { throw 'Nao foi possivel extrair o modelo de segmentacao.' }
        $model = Get-ChildItem -LiteralPath $job -Recurse -Filter 'model.onnx' -File |
            Where-Object { $_.FullName -notlike '*embedding*' } |
            Select-Object -First 1
        if ($null -eq $model) { throw 'O modelo de segmentacao nao foi encontrado no pacote.' }
        Copy-Item -LiteralPath $model.FullName -Destination $segmentation -Force
    }

    if (-not (Test-Path -LiteralPath $embedding -PathType Leaf) -or (Get-Item $embedding).Length -eq 0) {
        Invoke-WebRequest -Uri $embeddingUrl -OutFile $embedding
    }

    foreach ($path in @($segmentation, $embedding)) {
        if (-not (Test-Path -LiteralPath $path -PathType Leaf) -or (Get-Item $path).Length -eq 0) {
            throw "Modelo ausente ou vazio: $path"
        }
    }

    Write-Output "Segmentation: $segmentation"
    Write-Output "Embedding: $embedding"
}
finally {
    $resolvedJob = [IO.Path]::GetFullPath($job)
    $resolvedScratch = [IO.Path]::GetFullPath($scratchRoot) + [IO.Path]::DirectorySeparatorChar
    if ($resolvedJob.StartsWith($resolvedScratch, [StringComparison]::OrdinalIgnoreCase) -and (Test-Path -LiteralPath $resolvedJob)) {
        Remove-Item -LiteralPath $resolvedJob -Recurse -Force
    }
}
