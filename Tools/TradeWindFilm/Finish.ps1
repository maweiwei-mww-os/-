param([Parameter(Mandatory=$true)][string]$Encoder, [switch]$Compact)
$ErrorActionPreference='Stop'
$project=(Resolve-Path (Join-Path $PSScriptRoot '..\..')).ProviderPath
$stage=Join-Path $project 'tmp\TideReel'
$folder=Join-Path $project 'output\TradeWind\Film'
$movie=Join-Path $folder 'TradeWind-TideGates.mp4'
$picture=Join-Path $stage 'Shots\Reel0.mp4'
$music=Join-Path $folder 'TideVoyage.wav'
$meta=Join-Path $PSScriptRoot 'chapters.ffmeta'
if (!(Select-String -LiteralPath (Join-Path $stage 'master.log') -Pattern 'TIDE END frames=3840 result=0 rooms=3 stars=5' -Quiet)) {
    throw 'Incomplete gameplay. Inspect master.log.'
}
& $Encoder -hide_banner -loglevel warning -y -i $picture -i $music -f ffmetadata -i $meta -map 0:v:0 -map 1:a:0 -map_metadata 2 -map_chapters 2 -c:v copy -c:a aac -b:a 288k -ar 48000 -movflags +faststart $movie
if($LASTEXITCODE -ne 0) { throw 'Could not mux film' }
& $Encoder -v error -xerror -i $movie -map 0:v:0 -map 0:a:0 -f null -
if($LASTEXITCODE -ne 0) { throw 'Final decode verification failed' }
Get-Item -LiteralPath $movie | Format-Table FullName,Length
if($Compact) {
    $small=Join-Path $folder 'TradeWind-1080p.mp4'
    & $Encoder -hide_banner -loglevel error -y -i $movie -map 0:v:0 -map 0:a:0 -map_metadata 0 -map_chapters 0 -c:v libx264 -preset fast -crf 20 -threads 8 -maxrate 13M -bufsize 26M -pix_fmt yuv420p -g 60 -c:a copy -movflags +faststart $small
    if($LASTEXITCODE -ne 0) { throw 'Compact encode failed' }
    & $Encoder -v error -xerror -i $small -map 0:v:0 -map 0:a:0 -f null -
    if($LASTEXITCODE -ne 0) { throw 'Compact decode verification failed' }
    Get-Item -LiteralPath $small | Format-Table FullName,Length
}
