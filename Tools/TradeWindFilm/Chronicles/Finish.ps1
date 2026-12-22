[CmdletBinding()]
param([string]$Encoder='ffmpeg')
$ErrorActionPreference='Stop'
$dest=(Resolve-Path (Join-Path $PSScriptRoot '../../../output/TradeWind/Chronicles')).Path
$meta=Join-Path $PSScriptRoot 'Chapters.ffmeta'
Push-Location -LiteralPath $dest
try {
    $mix='[1:a]volume=1.23[foley];[0:a][foley]amix=inputs=2:duration=first:normalize=0,alimiter=limit=0.84:attack=4:release=80:level=false:latency=true'
    & $Encoder -v error -y -i Score.wav -i Foley.wav -filter_complex $mix -ar 48000 -c:a pcm_s24le Mix.wav
    if ($LASTEXITCODE) { throw 'Mixdown failed' }
    & $Encoder -v error -y -i Picture.mp4 -i Mix.wav -f ffmetadata -i $meta -map 0:v:0 -map 1:a:0 -map_metadata 2 -map_chapters 2 -c:v copy -c:a aac -b:a 320k -movflags +faststart Chronicles.mp4
    if ($LASTEXITCODE) { throw 'Mux failed' }
    & $Encoder -v error -y -ss 5.7 -i Chronicles.mp4 -frames:v 1 -q:v 1 Cover.jpg
    if ($LASTEXITCODE) { throw 'Cover failed' }
    & $Encoder -v error -xerror -i Chronicles.mp4 -map 0:v -map 0:a -f null -
    if ($LASTEXITCODE) { throw 'Decode failed' }
    Get-Item -LiteralPath 'Chronicles.mp4','Cover.jpg','Score.wav' | Select-Object FullName,Length
} finally { Pop-Location }
