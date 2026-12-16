param([switch]$Check)
$ErrorActionPreference='Stop'
$project=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).ProviderPath
$stage=Join-Path $project 'tmp\StormTrial'
$assets=Join-Path $stage 'Assets'
$game=Join-Path $assets 'Showcase\TidalEye'
$film=Join-Path $project 'Tools\TradeWindFilm'
& (Join-Path $film 'Stage.ps1') -Storm -LegacyProof:$Check
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'BuildStorm.cs') -Destination (Join-Path $assets 'Editor\BuildStorm.cs') -Force
# Exclude the snapshot driver from normal players.
$proof=Join-Path $assets 'StormProof.cs'
if(!$Check) {
    foreach($source in @($proof,(Join-Path $assets 'FilmCanvas.cs'),(Join-Path $game 'TradeWind\Resources\InkFilm.shader'))){
        if(Test-Path -LiteralPath $source -PathType Leaf){
            $file=(Resolve-Path -LiteralPath $source).ProviderPath
            if(!$file.StartsWith($assets+'\',[StringComparison]::OrdinalIgnoreCase)){throw "Unexpected staging file"}
            Move-Item -LiteralPath $file -Destination (Join-Path $stage 'Scratch') -Force
        }
    }
    return
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'StormProof.cs') -Destination $proof -Force
Copy-Item -LiteralPath (Join-Path $film 'FilmCanvas.cs') -Destination $assets -Force
Copy-Item -LiteralPath (Join-Path $film 'InkFilm.shader') -Destination (Join-Path $game 'TradeWind\Resources') -Force
function Set-StageToken([string]$path,[string]$find,[string]$replace){
    $f=Join-Path $game $path
    $s=Get-Content -Raw -LiteralPath $f
    if(!$s.Contains($find)){throw "Missing $find in $path"}
    Set-Content -LiteralPath $f -Value ($s.Replace($find,$replace)) -Encoding utf8
}
Set-StageToken 'TidalEye.cs' 'public sealed class TidalEye' 'public sealed partial class TidalEye'
Set-StageToken 'TidalEye.cs' 'void LateUpdate()' 'void UnusedUpdate()'
Set-StageToken 'TidalEye.cs' 'void OnGUI()' 'void UnusedOnGUI()'
Set-StageToken 'TidalEye.shader' '_ProjectionParams.x' '-1.'
Set-StageToken 'TradeWind\SailingPanel.cs' 'GUIUtility.' 'FilmCanvas.'
Set-StageToken 'TradeWind\SailingPanel.cs' 'GUI.' 'FilmCanvas.'
