[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$EditorPath
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).ProviderPath
$game = Join-Path $project 'Assets\ShaderLabCourse\Showcase\TidalEye'
$assemblies = Join-Path $project 'Library\ScriptAssemblies'

if ($EditorPath) {
    $item = Get-Item -LiteralPath $EditorPath
    $candidates = if ($item.PSIsContainer) {
        @($item.FullName, (Join-Path $item.FullName 'Editor'))
    } else {
        @($item.DirectoryName)
    }
} else {
    $settings = Join-Path $project 'ProjectSettings\ProjectVersion.txt'
    $version = (Get-Content -LiteralPath $settings -TotalCount 1) -replace '^m_EditorVersion:\s*', ''
    $candidates = @(
        "D:\unityeditor2\$version\Editor"
        "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor"
    )
}

$found = $false
foreach ($directory in $candidates) {
    $data = Join-Path $directory 'Data'
    $dotnet = Join-Path $data 'NetCoreRuntime\dotnet.exe'
    $compiler = Join-Path $data 'DotNetSdkRoslyn\csc.dll'
    if ((Test-Path -LiteralPath $dotnet -PathType Leaf) -and (Test-Path -LiteralPath $compiler -PathType Leaf)) {
        $found = $true
        break
    }
}
if (-not $found) {
    throw 'Unity Roslyn not found. Supply -EditorPath pointing to the Unity 2022.3 Editor directory.'
}
if (-not (Test-Path -LiteralPath (Join-Path $assemblies 'Unity.RenderPipelines.Universal.Runtime.dll') -PathType Leaf)) {
    throw 'Missing URP binaries. Import the project in Unity before running the standalone check.'
}

$sources = @(Get-ChildItem -LiteralPath $game -Recurse -File -Filter '*.cs' | Sort-Object FullName)
if (-not $sources.Count) { throw "No C# sources under $game" }

# Use Unity's own .NET Standard surface. Exclude stale Assembly-CSharp binaries from the project.
$references = @(
    Get-Item -LiteralPath (Join-Path $data 'NetStandard\ref\2.1.0\netstandard.dll')
    Get-ChildItem -LiteralPath (Join-Path $data 'NetStandard\compat\2.1.0\shims') -File -Recurse -Filter '*.dll'
    Get-ChildItem -LiteralPath (Join-Path $data 'Managed\UnityEngine') -File -Filter 'Unity*.dll'
    Get-ChildItem -LiteralPath $assemblies -File -Filter 'Unity*.dll'
)

# A response file avoids the Windows process argument length limit as chapters are added.
$base = Join-Path $PSScriptRoot ('CompileGame-' + [guid]::NewGuid().ToString('N'))
$response = "$base.rsp"
$binary = "$base.dll"
try {
    $options = @(
        '-nologo'
        '-nostdlib+'
        '-target:library'
        '-langversion:9.0'
        '-define:UNITY_EDITOR,UNITY_EDITOR_WIN,UNITY_STANDALONE_WIN,UNITY_2022_3_OR_NEWER,NET_STANDARD_2_1'
        '-out:"' + $binary + '"'
        foreach ($dll in $references) { '-r:"' + $dll.FullName + '"' }
        foreach ($source in $sources) { '"' + $source.FullName + '"' }
    )
    [System.IO.File]::WriteAllLines($response, [string[]]$options, [System.Text.Encoding]::UTF8)
    & $dotnet $compiler -noconfig "@$response"
    if ($LASTEXITCODE -ne 0) { throw "Game compilation failed with exit code $LASTEXITCODE." }
    if (-not (Test-Path -LiteralPath $binary -PathType Leaf)) { throw 'Compiler produced no assembly.' }
    Write-Output "PASS. Unity Roslyn compiled $($sources.Count) TidalEye C# files."
} finally {
    foreach ($file in @($response, $binary)) {
        if (Test-Path -LiteralPath $file -PathType Leaf) { Remove-Item -LiteralPath $file -Force }
    }
}
