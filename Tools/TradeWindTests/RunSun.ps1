#requires -Version 7.0
[CmdletBinding()]
param([string]$EditorPath)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).ProviderPath
$game = Join-Path $project 'Assets\ShaderLabCourse\Showcase\TidalEye\TradeWind'
if ($EditorPath) {
    $item = Get-Item -LiteralPath $EditorPath
    $folders = if ($item.PSIsContainer) { @($item.FullName,(Join-Path $item.FullName 'Editor')) } else { @($item.DirectoryName) }
} else {
    $version = (Get-Content -LiteralPath (Join-Path $project 'ProjectSettings\ProjectVersion.txt') -TotalCount 1) -replace '^m_EditorVersion:\s*',''
    $folders = @("D:\unityeditor2\$version\Editor", "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor")
}
$core = $folders | ForEach-Object { Join-Path $_ 'Data\Managed\UnityEngine\UnityEngine.CoreModule.dll' } |
    Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
if (!$core) { throw 'UnityEngine.CoreModule.dll not found. Supply -EditorPath with the Unity editor directory.' }

# Compile in memory in a fresh pwsh process with Unity vector/math functions.
# No scene, asset imports or PlayerPrefs writes.
[Reflection.Assembly]::LoadFrom($core) | Out-Null
$files = @(Join-Path $game 'SunRun.cs')
$files += Join-Path $game 'SunWild.cs'
$files += Join-Path $game 'CourierMotion.cs'
$files += Join-Path $PSScriptRoot 'SunTests.cs'
Add-Type -Path $files -ReferencedAssemblies $core,"$PSHOME\ref\netstandard.dll","$PSHOME\ref\System.Collections.dll","$PSHOME\ref\System.Console.dll"
[SunTests]::Run()

