param(
    [Parameter(Mandatory=$true)][string]$Editor,
    [ValidateSet('preview','build','film','final')][string]$Mode='preview'
)

# Import and build in a separate project, leaving the open book and its player settings alone.
$ErrorActionPreference='Stop'
$repo=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$stage=Join-Path $repo 'tmp/DewloomStudio'
$source=Join-Path $repo 'Assets/ShaderLabCourse/Showcase/Dewloom'
if (!(Test-Path -LiteralPath "$source/Dewloom.unity" -PathType Leaf)) {
    throw 'Missing Dewloom.unity'
}
foreach ($dir in @('Assets/Showcase','Assets/Editor','Packages','ProjectSettings')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $stage $dir) | Out-Null
}
$manifest=Join-Path $repo 'tmp/CloudStudio/Packages/manifest.json'
if (!(Test-Path -LiteralPath $manifest -PathType Leaf)) { $manifest=Join-Path $repo 'Packages/manifest.json' }
Copy-Item -LiteralPath $manifest -Destination "$stage/Packages" -Force
Copy-Item -LiteralPath "$repo/ProjectSettings/ProjectVersion.txt" -Destination "$stage/ProjectSettings" -Force
Copy-Item -LiteralPath "$repo/Assets/ShaderLabCourse/Settings" -Destination "$stage/Assets" -Recurse -Force
Copy-Item -LiteralPath $source -Destination "$stage/Assets/Showcase" -Recurse -Force
Copy-Item -LiteralPath "$PSScriptRoot/DewloomCheck.cs" -Destination "$stage/Assets/Editor" -Force

$log=Join-Path $stage 'test.log'
$argsLine='-batchmode -quit -projectPath "{0}" -buildTarget Win64 -force-d3d11 -logFile "{1}" -executeMethod DewloomCheck.Run -dewloomMode {2}' -f $stage,$log,$Mode
$process=Start-Process -FilePath $Editor -ArgumentList $argsLine -WindowStyle Hidden -PassThru
try {
    if (!$process.HasExited) { $process.PriorityClass=[System.Diagnostics.ProcessPriorityClass]::BelowNormal }
} catch { Write-Warning 'Unity priority could not be lowered.' }
$process.WaitForExit()
Select-String -LiteralPath $log -Pattern '^Dewloom |error CS|Shader error|Exception' | ForEach-Object { $_.Line }
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Quiet -Pattern "^Dewloom passed $Mode$")) {
    throw "Dewloom check failed. See $log"
}
