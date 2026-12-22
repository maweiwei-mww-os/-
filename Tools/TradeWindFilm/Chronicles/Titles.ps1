[CmdletBinding()]
param(
    [string]$Destination = (Join-Path $PSScriptRoot '../../../tmp/LanternStudio/Assets/Resources')
)

# Rasterize the title mattes at twice delivery size. No font files are bundled.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$null = New-Item -ItemType Directory -Path $Destination -Force
$Destination = (Resolve-Path -LiteralPath $Destination).Path
$cn = [Drawing.FontFamily]::new('STZhongsong')
$en = [Drawing.FontFamily]::new('Baskerville Old Face')
$white = [Drawing.Brushes]::White
$format = [Drawing.Imaging.PixelFormat]::Format32bppArgb
$type = [Drawing.StringFormat]::GenericTypographic

# Work on the coverage mask. Edge highlights follow the actual lettering,
# including the counters and the tiny cuts in the ornaments.
if (-not ('ChronicleLeaf' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
public static class ChronicleLeaf {
    static byte Clip(double c) { return (byte)Math.Min(255,Math.Max(0,c)); }
    public static void Gild(byte[] p, int width) {
        int row = width*4;
        var a = (byte[])p.Clone();
        var rng = new Random(41);
        for(int i = row*3; i < p.Length-row*3; i+=4) {
            int k=i+3;
            if(a[k]==0) continue;
            double x=(i/4)%width, y=i/row;
            double relief=(a[k+row+4]-a[k-row-4])*.153 + (a[k+2*row]-a[k-2*row])*.064;
            double u=y+.062*x+6*Math.Sin(.007*x);
            double gleam=Math.Cos(.024*u-3.1)+.36*Math.Cos(.040*u-.7);
            double f=gleam*14+relief+15*(rng.NextDouble()-.5)+3*Math.Sin(.072*x+.038*y);
            if(y>435) f+=8;
            p[i+2]=Clip(234+f*.83);
            p[i+1]=Clip(201+f*1.20);
            p[i]=Clip(141+f*1.65);
        }
    }
}
'@
}

function Add-Lettering([string]$text, $family, [float]$size, [float]$advance, [float]$centerY) {
    $line = [Drawing.Drawing2D.GraphicsPath]::new([Drawing.Drawing2D.FillMode]::Winding)
    $x = 0.
    foreach ($letter in $text.ToCharArray()) {
        if ($letter -eq ' ') { $x += .54*$size; continue }
        $glyph = [Drawing.Drawing2D.GraphicsPath]::new()
        $glyph.AddString([string]$letter,$family,0,$size,[Drawing.PointF]::new($x,0),$type)
        $bounds = $glyph.GetBounds()
        $line.AddPath($glyph,$false)
        $glyph.Dispose()
        # Keep all letters on a common baseline when tracking the capitals.
        $x += if ($family -eq $cn) { $advance } else { $bounds.Width + $advance }
    }
    $box = $line.GetBounds()
    $offset = [Drawing.Drawing2D.Matrix]::new()
    $offset.Translate((800-$box.X-.5*$box.Width),($centerY-$box.Y-.5*$box.Height))
    $line.Transform($offset)
    $g.FillPath($white,$line)
    if ($family -eq $en) {
        $pen = [Drawing.Pen]::new([Drawing.Color]::White,1.15)
        $g.DrawPath($pen,$line)
        $pen.Dispose()
    }
    $line.Dispose()
    $offset.Dispose()
}

function Add-Lozenge([float]$x,[float]$y,[float]$w,[float]$h) {
    $g.FillPolygon($white,[Drawing.PointF[]]@(
        [Drawing.PointF]::new(($x-$w),$y), [Drawing.PointF]::new($x,($y-$h)),
        [Drawing.PointF]::new(($x+$w),$y), [Drawing.PointF]::new($x,($y+$h))))
}

function Add-Filigree([int]$variant) {
    $restore = $g.Save()
    $g.TranslateTransform(800,395)
    $ink = [Drawing.Pen]::new([Drawing.Color]::White,2.75)
    foreach ($side in -1,1) {
        $state = $g.Save()
        $g.ScaleTransform($side,1)
        Add-Lozenge 390 0 306 2.3
        Add-Lozenge 128 0 30 4.7
        Add-Lozenge 80 0 8 7
        if ($variant -eq 0) {
            # Two unfurling leaves either side of the evening star.
            $g.DrawBezier($ink,9,0,34,-25,44,-6,70,0)
            $g.DrawBezier($ink,9,0,28,4,48,12,70,0)
            $g.DrawBezier($ink,19,10,31,18,51,13,63,6)
            $g.DrawBezier($ink,12,-9,23,-13,22,-21,29,-26)
            $g.DrawBezier($ink,29,-26,17,-25,12,-17,12,-9)
            Add-Lozenge 34 0 10 2.6
        } elseif ($variant -eq 1) {
            $g.DrawEllipse($ink,4,-18,36,36)
            $g.DrawBezier($ink,42,0,49,-7,53,-8,63,0)
            $g.DrawBezier($ink,42,0,49,7,53,8,63,0)
        } else {
            $g.DrawBezier($ink,5,0,18,-21,38,-17,68,0)
            $g.DrawBezier($ink,5,0,18,21,38,17,68,0)
            $g.DrawBezier($ink,16,-17,26,-24,44,-22,81,0)
            Add-Lozenge 31 0 17 3.8
        }
        $g.Restore($state)
    }
    if ($variant -eq 1) { $g.DrawEllipse($ink,-25,-25,50,50) }
    if ($variant -eq 0) { Add-Lozenge 0 0 23 6 }
    Add-Lozenge 0 0 7 31
    Add-Lozenge 0 40 3.5 3.5
    $ink.Dispose()
    $g.Restore($restore)
}

$zh = @('中土诸族','权力之戒','暗影降临')
$latin = @('MIDDLE-EARTH','THE RINGS OF POWER','THE GATHERING DARK')
try {
    foreach ($n in 0..2) {
        $plate = [Drawing.Bitmap]::new(3200,1200,$format)
        $g = [Drawing.Graphics]::FromImage($plate)
        $g.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
        $g.ScaleTransform(2,2)
        Add-Lettering $zh[$n] $cn 259 336 202
        Add-Lettering $latin[$n] $en 72 16 500
        Add-Filigree $n
        $g.Dispose()
        $output = [Drawing.Bitmap]::new(1600,600,$format)
        $brush = [Drawing.Graphics]::FromImage($output)
        $brush.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $brush.PixelOffsetMode = [Drawing.Drawing2D.PixelOffsetMode]::Half
        $box = [Drawing.Rectangle]::new(0,0,1600,600)
        $brush.DrawImage($plate,$box)
        $brush.Dispose()
        $plate.Dispose()
        $data = $output.LockBits($box,[Drawing.Imaging.ImageLockMode]::ReadWrite,$format)
        try {
            $pixels = [byte[]]::new($data.Stride*600)
            [Runtime.InteropServices.Marshal]::Copy($data.Scan0,$pixels,0,$pixels.Length)
            [ChronicleLeaf]::Gild($pixels,1600)
            [Runtime.InteropServices.Marshal]::Copy($pixels,0,$data.Scan0,$pixels.Length)
        } finally { $output.UnlockBits($data) }
        $filename = Join-Path $Destination "ChronicleTitle$n.png"
        $output.Save($filename,[Drawing.Imaging.ImageFormat]::Png)
        $output.Dispose()
        Write-Output $filename
    }
} finally {
    $cn.Dispose()
    $en.Dispose()
    $type.Dispose()
}
