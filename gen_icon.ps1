# Генерация timeroff2.ico (PNG-внутри-ICO, тёмный квадрат + символ питания)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-IconBitmap([int]$size) {
    $bmp = New-Object System.Drawing.Bitmap($size, $size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    # скруглённый квадрат с градиентом
    $r = [int]($size * 0.20)
    $d = $r * 2
    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc(0, 0, $d, $d, 180, 90)
    $path.AddArc($size - $d, 0, $d, $d, 270, 90)
    $path.AddArc($size - $d, $size - $d, $d, $d, 0, 90)
    $path.AddArc(0, $size - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $rect = New-Object System.Drawing.Rectangle(0, 0, $size, $size)
    $c1 = [System.Drawing.Color]::FromArgb(255, 30, 37, 50)
    $c2 = [System.Drawing.Color]::FromArgb(255, 16, 20, 28)
    $brush = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $c1, $c2, [float]90)
    $g.FillPath($brush, $path)
    $brush.Dispose()
    $path.Dispose()

    # символ питания
    $penW = [float][math]::Max(2.0, $size * 0.07)
    $pen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 76, 125, 255), $penW)
    $pen.StartCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pen.EndCap = [System.Drawing.Drawing2D.LineCap]::Round
    $pad = [float]($size * 0.27)
    $arcRect = New-Object System.Drawing.RectangleF([float]$pad, [float]$pad, [float]($size - 2 * $pad), [float]($size - 2 * $pad))
    $g.DrawArc($pen, $arcRect, [float]300, [float]300)
    $cx = [float]($size / 2.0)
    $g.DrawLine($pen, $cx, [float]($size * 0.23), $cx, [float]($size * 0.52))
    $pen.Dispose()
    $g.Dispose()
    return $bmp
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$pngs = @()
foreach ($s in $sizes) {
    $bmp = New-IconBitmap $s
    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    $pngs += , @($s, $ms.ToArray())
    $bmp.Dispose()
    $ms.Dispose()
}

$outPath = Join-Path $PSScriptRoot 'timeroff2.ico'
$fs = [System.IO.File]::Create($outPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0)          # reserved
$bw.Write([UInt16]1)          # type: icon
$bw.Write([UInt16]$pngs.Count)
$offset = 6 + 16 * $pngs.Count
foreach ($p in $pngs) {
    $s = [int]$p[0]
    $data = [byte[]]$p[1]
    $w = if ($s -ge 256) { 0 } else { $s }
    $bw.Write([byte]$w)
    $bw.Write([byte]$w)
    $bw.Write([byte]0)        # colors
    $bw.Write([byte]0)        # reserved
    $bw.Write([UInt16]1)      # planes
    $bw.Write([UInt16]32)     # bit count
    $bw.Write([UInt32]$data.Length)
    $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($p in $pngs) { $bw.Write([byte[]]$p[1]) }
$bw.Close()
Write-Output ("ICO written: " + $outPath + " (" + (Get-Item $outPath).Length + " bytes)")