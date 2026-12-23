param(
    [Parameter(Mandatory = $true)][string]$Editor,
    [ValidateSet('preview', 'build')][string]$Mode = 'preview',
    [string]$Encoder
)

# Build from a copy so that the source project's scene and player settings stay intact.
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$stage = Join-Path $repo 'tmp/KobeTestStudio'
$source = Join-Path $repo 'Assets/ShaderLabCourse/Showcase/KobeStudio'
if (!(Test-Path -LiteralPath "$source/KobeStudio.unity" -PathType Leaf)) {
    throw 'Missing KobeStudio.unity'
}
foreach ($model in 4,5,6) {
    foreach ($zone in 'Rear','Tread','Panel','Deck','Rubber') {
        if (!(Test-Path -LiteralPath "$source/Resources/Study/$zone$model.bytes" -PathType Leaf)) {
            throw 'Run Tools/KobeStudio/Prepare-Study.ps1 before capturing the multi-view material study.'
        }
    }
}
foreach ($dir in @('Assets/Showcase', 'Assets/Editor', 'Packages', 'ProjectSettings')) {
    New-Item -ItemType Directory -Force -Path (Join-Path $stage $dir) | Out-Null
}

# Use the exact URP packages already installed in this checkout when available.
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
Copy-Item -LiteralPath $source -Destination "$stage/Assets/Showcase" -Recurse -Force
Copy-Item -LiteralPath "$PSScriptRoot/KobeCheck.cs" -Destination "$stage/Assets/Editor" -Force

$log = Join-Path $stage 'test.log'
$argsLine = '-batchmode -quit -projectPath "{0}" -buildTarget Win64 -force-d3d11 -logFile "{1}" -executeMethod KobeCheck.Run -kobeMode {2}' -f $stage,$log,$Mode
if ($Encoder) {
    $fullEncoder=(Resolve-Path -LiteralPath $Encoder).Path
    $argsLine+=' -kobeEncoder "'+$fullEncoder+'"'
}
$process = Start-Process -FilePath $Editor -ArgumentList $argsLine -WindowStyle Hidden -PassThru
try {
    if (!$process.HasExited) { $process.PriorityClass = [System.Diagnostics.ProcessPriorityClass]::BelowNormal }
} catch { Write-Warning 'Unity priority could not be lowered.' }
$process.WaitForExit()
Select-String -LiteralPath $log -Pattern '^Kobe |error CS|Shader error|Exception' | ForEach-Object { $_.Line }
if ($process.ExitCode -ne 0 -or !(Select-String -LiteralPath $log -Quiet -Pattern "^Kobe passed $Mode$")) {
    throw "KobeStudio check failed. See $log"
}
Copy-Item -LiteralPath "$PSScriptRoot/Compare.html" -Destination "$repo/output/KobeStudio/Compare.html" -Force
