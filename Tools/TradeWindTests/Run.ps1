[CmdletBinding()]
param(
    [Parameter(Position = 0)]
    [string]$EditorPath
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..')).ProviderPath
$board = Join-Path $project 'Assets\ShaderLabCourse\Showcase\TidalEye\TradeWind\TideBoard.cs'
$tests = Join-Path $PSScriptRoot 'BoardTests.cs'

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
    $runtime = Join-Path $directory 'Data\MonoBleedingEdge'
    $mono = Join-Path $runtime 'bin\mono.exe'
    $mcs = Join-Path $runtime 'lib\mono\4.5\mcs.exe'
    if ((Test-Path -LiteralPath $mono -PathType Leaf) -and (Test-Path -LiteralPath $mcs -PathType Leaf)) {
        $found = $true
        break
    }
}
if (-not $found) {
    throw 'Unity Mono not found. Supply -EditorPath pointing to the Unity 2022.3 Editor directory.'
}

# Keep the short-lived binary beside the tests, never in Assets or the system temp folder.
$binary = Join-Path $PSScriptRoot ('BoardTests-' + [guid]::NewGuid().ToString('N') + '.exe')
try {
    & $mono $mcs -nologo -langversion:latest -warnaserror+ "-out:$binary" $board $tests
    if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE." }
    & $mono $binary
    if ($LASTEXITCODE -ne 0) { throw "Board tests failed with exit code $LASTEXITCODE." }
} finally {
    if (Test-Path -LiteralPath $binary -PathType Leaf) { Remove-Item -LiteralPath $binary -Force }
}
