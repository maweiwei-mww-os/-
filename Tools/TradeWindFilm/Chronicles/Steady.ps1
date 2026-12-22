[CmdletBinding()]
param([string]$Encoder='ffmpeg',[switch]$AudioOnly,[switch]$PortraitOnly)
$ErrorActionPreference='Stop'
$base=(Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$source=Join-Path $base 'tmp/LanternStudio/AKindOfHope.mp3'
$meta=Join-Path $PSScriptRoot 'Steady.ffmeta'
$dest=Join-Path $base 'output/TradeWind/Chronicles'
Push-Location -LiteralPath $dest
try {
    if (!$PortraitOnly) {
        if (!(Test-Path -LiteralPath $source -PathType Leaf)) {
            throw 'Get the full mix from https://www.scottbuckley.com.au/library/a-kind-of-hope/ and save it to tmp/LanternStudio/AKindOfHope.mp3'
        }
        if ((Get-FileHash -LiteralPath $source).Hash -ne 'D0DC554C0DB9EA208B4F59E4F0C1B4446AA7EF622C7BFEFFCA278130A46C51F1') {
            throw 'The music source has changed. Check attribution and cue times before rendering.'
        }
        $edit="atrim=start=87.7:duration=96,asetpts=PTS-STARTPTS,aresample=48000,afade=t=in:st=0:d=1.38:curve=hsin,afade=t=out:st=91.6:d=4.4:curve=hsin,volume='1.25+0.33*clip((42-t)/14,0,1)':eval=frame,alimiter=limit=0.77:attack=4:release=96:level=false:latency=true"
        $attribution=@'
'A Kind Of Hope' by Scott Buckley - released under CC-BY 4.0. www.scottbuckley.com.au
https://www.scottbuckley.com.au/library/a-kind-of-hope/
https://creativecommons.org/licenses/by/4.0/
Music excerpt edited for length, fades and level.
'@
        [IO.File]::WriteAllText((Join-Path $dest 'Music-Credit.txt'),$attribution,[Text.UTF8Encoding]::new($false))
        & $Encoder -hide_banner -loglevel error -y -i $source -af $edit -map_metadata -1 -metadata "comment=$attribution" -c:a aac -b:a 288k -ar 48000 StarfoilMix.m4a
        if ($LASTEXITCODE) {throw 'Music edit failed'}
        if ($AudioOnly) {return}
        & $Encoder -hide_banner -loglevel error -y -i StarfoilPicture.mp4 -i StarfoilMix.m4a -f ffmetadata -i $meta -map 0:v -map 1:a -map_metadata 2 -map_chapters 2 -c copy -movflags +faststart Starfoil.mp4
        if ($LASTEXITCODE) {throw 'Master mux failed'}
        & $Encoder -hide_banner -loglevel error -y -ss 1.32 -i Starfoil.mp4 -frames:v 1 -q:v 1 Starfoil.jpg
        if ($LASTEXITCODE) {throw 'Cover failed'}
    }
    # The exact same 1440 rows of the master. Remove the empty wings once,
    # without a moving crop or a change to the card's size.
    & $Encoder -hide_banner -loglevel error -y -i Starfoil.mp4 -map 0:v:0 -map 0:a:0 -map_metadata 0 -map_chapters 0 -vf crop=1080:1440:740:0 -threads 6 -c:v libx264 -preset veryfast -crf 19 -g 120 -c:a copy -movflags +faststart Starfoil-Vertical.mp4
    if ($LASTEXITCODE) {throw 'Portrait encoding failed'}
    Get-Item -LiteralPath 'Starfoil.mp4','Starfoil-Vertical.mp4','Music-Credit.txt' | Select-Object Name,Length
} finally { Pop-Location }
