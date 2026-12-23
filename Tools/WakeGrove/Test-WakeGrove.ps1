param(
    [string]$Editor = 'D:\unityeditor2\2022.3.60f1c1\Editor\Unity.exe',
    [ValidateSet('warmup', 'preview', 'build', 'film', 'final')][string]$Mode = 'preview',
    [string]$Encoder
)

# Test a copy so no scenes, player settings or build settings change in the working project.
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$stage = Join-Path $repo 'tmp/GroveTestStudio'
$source = Join-Path $repo 'Assets/ShaderLabCourse/Showcase/WakeGrove'
$Editor = (Resolve-Path -LiteralPath $Editor).Path
$Mode = $Mode.ToLowerInvariant()
if ($Mode -ne 'warmup' -and !(Test-Path -LiteralPath "$source/WakeGrove.unity" -PathType Leaf)) {
    throw 'Missing WakeGrove.unity'
}
if ($Mode -in 'film', 'final') {
    if (!$Encoder) {
        $Encoder = (Get-Command ffmpeg.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
        if (!$Encoder) {
            $Encoder = (Get-ChildItem -Path "$env:APPDATA/Python/Python*/site-packages/imageio_ffmpeg/binaries/ffmpeg*.exe" -File -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
        }
    }
    if (!$Encoder -or !(Test-Path -LiteralPath $Encoder -PathType Leaf)) {
        throw 'Supply -Encoder with the path to ffmpeg.exe to record the film.'
    }
    $Encoder = (Resolve-Path -LiteralPath $Encoder).Path
}
foreach ($dir in @('Assets/Showcase', 'Assets/Editor', 'Packages', 'ProjectSettings')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $stage $dir) | Out-Null
}

# Reuse the checkout's resolved URP packages, avoiding a fresh registry download.
$manifest = Get-Content -Raw -LiteralPath "$repo/Packages/manifest.json" | ConvertFrom-Json
$lockPath = "$repo/Packages/packages-lock.json"
if (Test-Path -LiteralPath $lockPath) {
    $lock = Get-Content -Raw -LiteralPath $lockPath | ConvertFrom-Json
    foreach ($name in @('com.unity.ide.rider', 'com.unity.recorder', 'com.unity.timeline')) {
        $manifest.dependencies.PSObject.Properties.Remove($name)
    }
    foreach ($package in $lock.dependencies.PSObject.Properties) {
        $name = $package.Name
        if ($name -match '^com\.unity\.(modules\.|ide\.|ext\.|timeline$|recorder$)') { continue }
        $cache = Join-Path $repo "Library/PackageCache/$name@$($package.Value.version)"
        if (Test-Path -LiteralPath "$cache/package.json" -PathType Leaf) {
            $manifest.dependencies | Add-Member -MemberType NoteProperty -Name $name -Value ("file:" + $cache.Replace('\','/')) -Force
        }
    }
}
$json = $manifest | ConvertTo-Json -Depth 8
[System.IO.File]::WriteAllText("$stage/Packages/manifest.json", $json, [System.Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath "$repo/ProjectSettings/ProjectVersion.txt" -Destination "$stage/ProjectSettings" -Force
Copy-Item -LiteralPath "$repo/Assets/ShaderLabCourse/Settings" -Destination "$stage/Assets" -Recurse -Force

$log = Join-Path $stage 'test.log'
$argsLine = '-batchmode -quit -projectPath "{0}" -buildTarget Win64 -force-d3d11 -logFile "{1}"' -f $stage,$log
if ($Mode -ne 'warmup') {
    Copy-Item -LiteralPath $source -Destination "$stage/Assets/Showcase" -Recurse -Force
    Copy-Item -LiteralPath "$PSScriptRoot/GroveCheck.cs" -Destination "$stage/Assets/Editor" -Force
    $argsLine += ' -executeMethod GroveCheck.Run -groveMode {0}' -f $Mode
    if ($Mode -in 'film', 'final') { $argsLine += ' -groveEncoder "{0}"' -f $Encoder }
}
$process = Start-Process -FilePath $Editor -ArgumentList $argsLine -WindowStyle Hidden -PassThru
try {
    if (!$process.HasExited) { $process.PriorityClass = [System.Diagnostics.ProcessPriorityClass]::BelowNormal }
} catch { Write-Warning 'Unity priority could not be lowered.' }
$process.WaitForExit()
Select-String -LiteralPath $log -Pattern '^Grove |error CS|Shader error|^[\w.]*Exception:' | ForEach-Object { $_.Line }
if ($process.ExitCode -ne 0 -or ($Mode -ne 'warmup' -and !(Select-String -LiteralPath $log -Quiet -Pattern "^Grove passed $Mode$"))) {
    throw "WakeGrove check failed. See $log"
}
