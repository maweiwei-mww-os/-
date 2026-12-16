$ErrorActionPreference = 'Stop'
$target = Join-Path $PSScriptRoot '..\..\Assets\ShaderLabCourse\Showcase\TidalEye\TradeWind\Resources\WindAtlas.png'
Add-Type -AssemblyName System.Drawing
$references = @('System.Drawing.Common','System.Drawing.Primitives','System.Runtime','System.ComponentModel.Primitives','System.Private.Windows.Core','System.Private.Windows.GdiPlus','System.Collections','System.Runtime.InteropServices') | Where-Object {Test-Path (Join-Path $PSHOME "$_.dll")}
$references += 'System.Numerics.Vectors'
Add-Type -Path (Join-Path $PSScriptRoot 'Engraver.cs') -ReferencedAssemblies $references
[Engraver]::Build($target)
