param(
    [string]$ReferenceRoot,
    [switch]$FetchReference
)
# Authoring only. Nothing in the scene or the Windows player needs network access.
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$source = Join-Path $repo 'Assets/ShaderLabCourse/Showcase/KobeStudio'
$work = Join-Path $repo 'tmp/KobeReferences'
if (!$ReferenceRoot) { $ReferenceRoot = Join-Path $work 'views' }
New-Item -ItemType Directory -Force -Path $work | Out-Null
if ($FetchReference) { New-Item -ItemType Directory -Force -Path $ReferenceRoot | Out-Null }

$views = [ordered]@{}
$nike = 'https://static.nike.com/a/images/w_1440'
$i = 0
foreach ($guid in @('bf497e7d-e6a9-494b-93e6-c1eb987f63d0','9dbf7eab-3542-40bc-83bb-51d85118867f',
    '2e60f805-af7a-4f72-80a3-c2d7ededbc1d','8076c144-657d-4b7f-9dee-2cea9853f219','7a3a7f21-b121-44c0-87fb-a87b4970ec6d')) {
    $views["4-$i.jpg"] = "$nike/$guid/kobe-4-protro-philly-fq3545-400-release-date.jpg"
    $i++
}
foreach ($index in 1,2,3,5,7) {
    $number = @{1='03';2='04';3='05';5='06';7='07'}[$index]
    $views["5-$index.jpg"] = "https://www.nicekicks.com/files/2025/06/Caitlin-Clark-x-Nike-Kobe-5-Protro-PE-Indiana-Fever-IM3207-400-$number.jpg"
}
$i = 0
foreach ($guid in @('090187af-6d2f-4463-ab97-f7330f5533ee','86464991-a85a-4363-96dd-0db91fe33b9c',
    'd6a29fd3-d845-401e-b522-42a775475714','defa4686-0d58-4859-b10b-1f966349ed45','4452609f-a051-44f1-9792-1a14d9532220')) {
    $views["6-$i.jpg"] = "$nike/$guid/kobe-6-protro-reverse-fv4921-600-release-date.jpg"
    $i++
}

Add-Type -AssemblyName System.Drawing
foreach ($entry in $views.GetEnumerator()) {
    $file = Join-Path $ReferenceRoot $entry.Key
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) {
        if (!$FetchReference) { throw "Missing $file. Supply the gallery views or run Prepare-Study.ps1 -FetchReference." }
        Write-Host "Reading gallery view $($entry.Key)"
        Invoke-WebRequest -Uri $entry.Value -UseBasicParsing -OutFile $file -TimeoutSec 45
    }
    $pic = [Drawing.Image]::FromFile([IO.Path]::GetFullPath($file))
    try {
        $size = if ($entry.Key.StartsWith('5-')) { 1080 } else { 1440 }
        if ($pic.Width -ne $size -or $pic.Height -ne $size) { throw "Expected $size x $size for $file" }
    } finally { $pic.Dispose() }
}
$csc = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$compilerOutput = Join-Path $work 'Bake.exe'
& $csc /nologo /r:System.Drawing.dll /optimize+ "/out:$compilerOutput" (Join-Path $PSScriptRoot 'SampleMaps.cs') (Join-Path $source 'Planform.cs')
if ($LASTEXITCODE -ne 0) { throw 'Could not compile the material sampler' }
& "$work/Bake.exe" $ReferenceRoot "$source/Resources/Study"
if ($LASTEXITCODE -ne 0) { throw 'Could not bake the studio materials' }
