[CmdletBinding()]
param([string]$EditorPath, [switch]$Postcards, [switch]$Check, [switch]$Candidate)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).ProviderPath
$stage = Join-Path $project 'tmp\HorizonStudio'
$player = Join-Path $project 'output\TradeWind\StormIsles\TradeWind.exe'
if ($Candidate) { $player = Join-Path $stage 'Candidate\TradeWind.exe' }
if (Get-Process -Name TradeWind -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $player }) {
    throw 'Exit the running Trade Wind player before rebuilding its files.'
}
if (!$EditorPath) {
    $version = (Get-Content -LiteralPath (Join-Path $project 'ProjectSettings\ProjectVersion.txt') -TotalCount 1) -replace '^m_EditorVersion:\s*', ''
    $EditorPath = @("D:\unityeditor2\$version\Editor\Unity.exe", "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor\Unity.exe") |
        Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
}
if (!$EditorPath) { throw 'Specify the path to Unity.exe with -EditorPath.' }
if (!(Test-Path -LiteralPath (Join-Path $project 'Library\PackageCache'))) {
    throw 'Open the source project once to populate Library/PackageCache.'
}
& (Join-Path $project 'Tools\TradeWindFilm\Stage.ps1') -Unified
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'StudioBuild.cs') -Destination (Join-Path $stage 'Assets\Editor\StudioBuild.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'GalleryCapture.cs') -Destination (Join-Path $stage 'Assets\GalleryCapture.cs') -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'VoyageCheck.cs') -Destination (Join-Path $stage 'Assets\VoyageCheck.cs') -Force
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
try {
    $env:TEMP = Join-Path $stage 'Scratch'
    $env:TMP = $env:TEMP
    $argsEditor = '-batchmode -quit -projectPath "{0}" -buildTarget Win64 -force-d3d11 -executeMethod StudioBuild.Build -logFile "{0}\editor.log"' -f $stage
    if ($Candidate) { $argsEditor += ' -tradeWindCandidate' }
    $build = Start-Process -FilePath $EditorPath -ArgumentList $argsEditor -WindowStyle Hidden -PassThru -Wait
    if ($build.ExitCode -ne 0 -or !(Select-String -LiteralPath (Join-Path $stage 'editor.log') -Pattern 'ATLAS BUILD Succeeded errors=0' -Quiet)) {
        throw "Build failed. Check $stage\editor.log"
    }
    Write-Output $player
    if ($Check) {
        $checkArgs = '-batchmode -force-d3d11 -noaudio -screen-fullscreen 0 -screen-width 1600 -screen-height 900 -voyage-check -logFile "{0}\gamecheck.log"' -f $stage
        $run = Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) -ArgumentList $checkArgs -WindowStyle Hidden -PassThru -Wait
        if ($run.ExitCode -ne 0 -or !(Select-String -LiteralPath (Join-Path $stage 'gamecheck.log') -Pattern 'VOYAGE CHECK PASSED' -Quiet)) {
            throw "Play test failed. Check $stage\gamecheck.log"
        }
    }
    if ($Postcards) {
        $argsView = '-batchmode -force-d3d11 -noaudio -screen-fullscreen 0 -screen-width 1920 -screen-height 1080 -nologos -postcards -logFile "{0}\view.log"' -f $stage
        $viewer = Start-Process -FilePath $player -WorkingDirectory (Split-Path -Parent $player) -ArgumentList $argsView -WindowStyle Hidden -PassThru -Wait
        if ($viewer.ExitCode -ne 0 -or !(Select-String -LiteralPath (Join-Path $stage 'view.log') -Pattern 'ATLAS POSTCARDS 120' -Quiet)) {
            throw "Frame check failed. Check $stage\view.log"
        }
    }
}
finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
}
