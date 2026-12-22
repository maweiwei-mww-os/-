# Keep all film passes and test assets outside the playable game.
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$work = Join-Path $root 'tmp/LanternStudio'
$assets = Join-Path $work 'Assets'
$resources = Join-Path $assets 'Resources'
$game = Join-Path $root 'Assets/ShaderLabCourse'
foreach ($dir in @($resources,"$assets/Showcase","$work/Packages","$work/ProjectSettings","$work/Contact","$root/output/TradeWind/Chronicles")) {
    New-Item -ItemType Directory -Force -Path $dir | Out-Null
}
Copy-Item -LiteralPath "$root/ProjectSettings/ProjectVersion.txt" -Destination "$work/ProjectSettings" -Force
$manifest = "$root/tmp/CloudStudio/Packages/manifest.json"
if (!(Test-Path -LiteralPath $manifest)) { $manifest = "$root/Packages/manifest.json" }
Copy-Item -LiteralPath $manifest -Destination "$work/Packages" -Force
Copy-Item -LiteralPath "$game/Settings" -Destination $assets -Force -Recurse
Copy-Item -LiteralPath "$game/Showcase/TidalEye" -Destination "$assets/Showcase" -Force -Recurse
Copy-Item -LiteralPath "$PSScriptRoot/Chronicles.cs" -Destination $assets -Force
Copy-Item -LiteralPath "$PSScriptRoot/FilmGlass.shader" -Destination $resources -Force

# Instrument only the temporary shader. Keep the ray intersection, card art,
# interactive effects, holographic foil and all three game passes unchanged.
$plate = Get-Content -LiteralPath "$game/Showcase/TidalEye/TradeWind/Resources/TradeWind/Starfoil.shader" -Raw -Encoding UTF8
function Set-PlateHook([string]$needle,[string]$value) {
    if ($script:plate.IndexOf($needle) -lt 0 -or $script:plate.IndexOf($needle) -ne $script:plate.LastIndexOf($needle)) {
        throw "Expected one Starfoil marker for $needle"
    }
    $script:plate = $script:plate.Replace($needle,$value)
}
Set-PlateHook 'ShaderLabCourse/Showcase/Starfoil' 'Hidden/ChroniclePlate'
Set-PlateHook '_Artwork ("Front print"' '_Script ("Ring inscription",2D) = "black" {} _Artwork ("Front print"'
$plate=$plate.Replace('#include "../../','#include "../Showcase/TidalEye/TradeWind/')
Set-PlateHook 'sampler2D _SoftFocus;' 'sampler2D _SoftFocus; float4 _Framing; static float paperMask=0.;'
Set-PlateHook 'screen-float2(0.,.015)' 'screen-_Framing.xy'
Set-PlateHook 'if(cover<.001)' 'paperMask=max(cover,solid); if(cover<.001)'
Set-PlateHook 'return float4(rgb,1.);' 'return float4(rgb,paperMask);'
[IO.File]::WriteAllText("$resources/ChroniclePlate.shader",$plate,[Text.UTF8Encoding]::new($false))
