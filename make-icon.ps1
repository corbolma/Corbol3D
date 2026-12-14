# Genera corbol3d.ico (multi-risoluzione, PNG interni) e un'anteprima icon-preview.png
# Disegno: fondo ardesia come le altre app Corbol, cubo arancione in assonometria con gli strati di stampa.
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$dir = Split-Path -Parent $MyInvocation.MyCommand.Path

function New-RoundRect([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

function P([double]$x, [double]$y) { return New-Object System.Drawing.PointF ([float]$x), ([float]$y) }

function New-IconBitmap([int]$s) {
    $bmp = New-Object System.Drawing.Bitmap $s, $s, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'
    $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([System.Drawing.Color]::Transparent)

    $m = [Math]::Max(0.5, $s * 0.03)
    $w = $s - 2 * $m
    $rect = New-Object System.Drawing.RectangleF $m, $m, $w, $w
    $bg = New-RoundRect $m $m $w $w ($s * 0.22)

    # Sfondo: gradiente grigio ardesia (scuro in basso), come CorbolImg
    $grad = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect,
        ([System.Drawing.Color]::FromArgb(255, 30, 41, 59)),
        ([System.Drawing.Color]::FromArgb(255, 51, 65, 85)), 45.0
    $g.FillPath($grad, $bg)
    $hl = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect,
        ([System.Drawing.Color]::FromArgb(60, 255, 255, 255)),
        ([System.Drawing.Color]::FromArgb(0, 255, 255, 255)), 90.0
    $g.FillPath($hl, $bg)

    # Cubo in assonometria isometrica
    $cx = $s / 2.0; $cy = $s * 0.54; $a = $s * 0.31; $k = 0.866 * $a
    $top   = [System.Drawing.PointF[]]@((P $cx ($cy - $a)), (P ($cx + $k) ($cy - $a / 2)), (P $cx $cy), (P ($cx - $k) ($cy - $a / 2)))
    $left  = [System.Drawing.PointF[]]@((P ($cx - $k) ($cy - $a / 2)), (P $cx $cy), (P $cx ($cy + $a)), (P ($cx - $k) ($cy + $a / 2)))
    $right = [System.Drawing.PointF[]]@((P $cx $cy), (P ($cx + $k) ($cy - $a / 2)), (P ($cx + $k) ($cy + $a / 2)), (P $cx ($cy + $a)))
    $g.FillPolygon((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 190, 92))), $top)
    $g.FillPolygon((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 255, 140, 40))), $left)
    $g.FillPolygon((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(255, 200, 88, 10))), $right)

    # Strati di stampa sulle facce laterali (solo dove si vedono)
    if ($s -ge 24) {
        $n = if ($s -ge 64) { 5 } else { 3 }
        $pen = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(70, 60, 20, 0)), ([Math]::Max(1.0, $s * 0.018))
        for ($i = 1; $i -le $n; $i++) {
            $f = $a * $i / ($n + 1)
            $g.DrawLine($pen, (P ($cx - $k) ($cy - $a / 2 + $f)), (P $cx ($cy + $f)))
            $g.DrawLine($pen, (P $cx ($cy + $f)), (P ($cx + $k) ($cy - $a / 2 + $f)))
        }
    }

    # Spigoli chiari
    $edge = New-Object System.Drawing.Pen ([System.Drawing.Color]::FromArgb(150, 255, 240, 220)), ([Math]::Max(1.0, $s * 0.02))
    $edge.LineJoin = 'Round'
    $g.DrawLine($edge, (P $cx $cy), (P $cx ($cy + $a)))
    $g.DrawLine($edge, (P ($cx - $k) ($cy - $a / 2)), (P $cx $cy))
    $g.DrawLine($edge, (P $cx $cy), (P ($cx + $k) ($cy - $a / 2)))

    $g.Dispose()
    return $bmp
}

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$pngs = @()
foreach ($s in $sizes) {
    $b = New-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $b.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , $ms.ToArray()
    $b.Dispose()
}

# Scrive il file .ico
$out = New-Object System.IO.MemoryStream
$bw = New-Object System.IO.BinaryWriter $out
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $d = $pngs[$i]
    $bw.Write([byte]($s % 256)); $bw.Write([byte]($s % 256))
    $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$d.Length); $bw.Write([UInt32]$offset)
    $offset += $d.Length
}
foreach ($d in $pngs) { $bw.Write($d) }
$bw.Flush()
[System.IO.File]::WriteAllBytes((Join-Path $dir 'corbol3d.ico'), $out.ToArray())

# Anteprima: tutte le dimensioni affiancate su sfondo chiaro e scuro
$pw = 20; foreach ($s in $sizes) { $pw += $s + 20 }
$prev = New-Object System.Drawing.Bitmap $pw, 620
$pg = [System.Drawing.Graphics]::FromImage($prev)
$pg.Clear([System.Drawing.Color]::FromArgb(245, 245, 245))
$pg.FillRectangle((New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(32, 32, 32))), 0, 310, $pw, 310)
$x = 20
foreach ($s in $sizes) {
    $b = New-IconBitmap $s
    $pg.DrawImage($b, $x, 290 - $s); $pg.DrawImage($b, $x, 600 - $s)
    $x += $s + 20; $b.Dispose()
}
$prev.Save((Join-Path $dir 'icon-preview.png'), [System.Drawing.Imaging.ImageFormat]::Png)
Write-Output "Creati corbol3d.ico e icon-preview.png"
