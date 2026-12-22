param(
    [Parameter(Mandatory=$true)][string]$Editor,
    [ValidateSet('preview','build','film')][string]$Mode='preview'
)
# Windows, Unity 2022.3, D3D11. Run in an isolated project so BuildPlayer
# cannot change quality, render pipeline or enabled scenes in the book.
$ErrorActionPreference='Stop'
$repo=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$stage=Join-Path $repo 'tmp/MedusaTest'
foreach($folder in @('Assets/Showcase','Assets/Editor','ProjectSettings','Packages')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $stage $folder) | Out-Null
}
Copy-Item -LiteralPath "$repo/Packages/manifest.json" -Destination "$stage/Packages" -Force
Copy-Item -LiteralPath "$repo/ProjectSettings/ProjectVersion.txt" -Destination "$stage/ProjectSettings" -Force
Copy-Item -LiteralPath "$repo/Assets/ShaderLabCourse/Settings" -Destination "$stage/Assets" -Recurse -Force
Copy-Item -LiteralPath "$repo/Assets/ShaderLabCourse/Showcase/Medusa" -Destination "$stage/Assets/Showcase" -Recurse -Force
Copy-Item -LiteralPath "$PSScriptRoot/MedusaCheck.cs" -Destination "$stage/Assets/Editor" -Force
$log=Join-Path $stage 'test.log'
$arguments = '-batchmode -quit -projectPath "{0}" -buildTarget Win64 -force-d3d11 -logFile "{1}" -executeMethod MedusaCheck.Run -medusaMode {2}' -f $stage,$log,$Mode
$process=Start-Process -FilePath $Editor -ArgumentList $arguments -Wait -PassThru -WindowStyle Hidden
Select-String -LiteralPath $log -Pattern '^Medusa |error CS|Shader error|Compute shader error|Exception' | ForEach-Object { $_.Line }
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Quiet -Pattern '^Medusa render check')) {
    throw "Medusa test failed. See $log"
}
