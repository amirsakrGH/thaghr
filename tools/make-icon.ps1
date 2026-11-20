# Generates Assets/app.ico (16, 24, 32, 48, 256 px, PNG frames) from the gold-shield design.
# Run once from the project root: powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
Add-Type -AssemblyName System.Drawing
$sizes = 16, 24, 32, 48, 256
$frames = foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.ScaleTransform($s / 32.0, $s / 32.0)
    $navy = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(13, 22, 38))
    $gold = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(201, 169, 97))
    $g.FillEllipse($navy, 0, 0, 31.5, 31.5)
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddLine(16, 5, 25, 8); $p.AddLine(25, 8, 25, 16)
    $p.AddBezier(25, 16, 25, 22, 20, 25, 16, 27); $p.AddBezier(16, 27, 12, 25, 7, 22, 7, 16)
    $p.AddLine(7, 16, 7, 8); $p.CloseFigure()
    $g.FillPath($gold, $p)
    $g.FillEllipse($navy, 12, 11, 8, 8)
    $g.Dispose()
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    , $ms.ToArray()
}
$out = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter $out
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $b = if ($s -ge 256) { 0 } else { $s }
    $w.Write([byte]$b); $w.Write([byte]$b); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$frames[$i].Length); $w.Write([UInt32]$offset)
    $offset += $frames[$i].Length
}
foreach ($f in $frames) { $w.Write($f) }
$w.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $PSScriptRoot '..\Assets\app.ico'), $out.ToArray())
Write-Host "Assets\app.ico written"
