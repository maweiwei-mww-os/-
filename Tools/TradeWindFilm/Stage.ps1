param([switch]$Warmup,[switch]$Storm,[Alias('Exhibit')][switch]$Unified,[switch]$LegacyProof)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).ProviderPath
$stage = Join-Path $project 'tmp\TideReel'
if($Storm) { $stage = Join-Path $project 'tmp\StormTrial' }
if($Unified) { $stage = Join-Path $project 'tmp\HorizonStudio' }
$source = Join-Path $project 'Assets\ShaderLabCourse'
$game = Join-Path $stage 'Assets\Showcase\TidalEye'
foreach($dir in @('Assets\Showcase','Assets\Editor','Packages','ProjectSettings','Shots','Scratch')){
    New-Item -ItemType Directory -Force -Path (Join-Path $stage $dir) | Out-Null
}
Copy-Item -LiteralPath (Join-Path $source 'Showcase\TidalEye') -Destination (Join-Path $stage 'Assets\Showcase') -Recurse -Force
if(!$Unified -and (!$Storm -or $LegacyProof)) {
    # Old recordings depend on the original mode controller and pre-exhibition shaders.
    foreach($entry in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'Classic') -Force) {
        Copy-Item -LiteralPath $entry.FullName -Destination $game -Recurse -Force
    }
}
Copy-Item -LiteralPath (Join-Path $source 'Settings') -Destination (Join-Path $stage 'Assets') -Recurse -Force
Copy-Item -LiteralPath (Join-Path $project 'ProjectSettings\ProjectVersion.txt') -Destination (Join-Path $stage 'ProjectSettings') -Force
$deps=[ordered]@{}
$packages = Join-Path $project 'Library\PackageCache'
foreach($item in Get-ChildItem $packages -Directory) {
    $name=$item.Name.Split('@')[0]
    if ($name -match '^com\.unity\.modules\.') { $deps[$name]='1.0.0' }
    elseif ($name -notmatch '(recorder|timeline|rider|ext.nunit)') {
        $deps[$name]='file:'+$item.FullName.Replace('\','/')
    }
}
@{dependencies=$deps} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $stage 'Packages\manifest.json') -Encoding utf8
if($Warmup -or $Storm -or $Unified) {return}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FilmEpilogue.cs') -Destination (Join-Path $game 'TradeWind') -Force
foreach($file in Get-ChildItem $game -File -Recurse -Filter '*.cs'){
    $s=Get-Content -Raw -LiteralPath $file.FullName
    $s=$s.Replace('Time.unscaledDeltaTime','(1f/30)').Replace('Time.unscaledTime','ReelInput.Clock')
    if($file.Name -eq 'Voyage.cs') { $s=$s.Replace('internal sealed class Voyage','internal sealed partial class Voyage') }
    $s=$s.Replace('Application.isFocused','true').Replace('new TideJourney(Application.IsPlaying(gameObject))','new TideJourney(false)').Replace('public sealed class TidalEye','public sealed partial class TidalEye')
    if($file.Name -eq 'TidalEye.cs') {
        $s=$s.Replace('void OnGUI()','void UnusedOnGUI()')
        $s=$s.Replace('if (!view || !skyShader) return;','if (!view || !skyShader || !includeFrame) return;')
        $s=$s.Replace('void LateUpdate()','void AdvanceGame()').Replace('panel.Draw(voyage,paused,chart,hideHud,journey,score);','FilmOverlay();')
    }
    if($file.Name -eq 'TideOverlay.cs') { $s=$s.Replace('Skip();','') }
    if($file.Name -eq 'SailingPanel.cs') { $s=$s.Replace('GUIUtility.','FilmCanvas.').Replace('GUI.','FilmCanvas.') }
    if($s -match '\bInput\.') {$s="using Input=ReelInput;"+[Environment]::NewLine+$s}
    Set-Content -LiteralPath $file.FullName -Value $s -Encoding utf8
}
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'BuildFilm.cs') -Destination (Join-Path $stage 'Assets\Editor') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Reel.cs') -Destination (Join-Path $stage 'Assets') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FilmCanvas.cs') -Destination (Join-Path $stage 'Assets') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'InkFilm.shader') -Destination (Join-Path $game 'TradeWind\Resources') -Force
$material = Join-Path $game 'TidalEye.shader'
(Get-Content -Raw -LiteralPath $material).Replace('_ProjectionParams.x','-1.') | Set-Content -LiteralPath $material -Encoding utf8
