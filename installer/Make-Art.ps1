param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force -Path $Destination | Out-Null

function New-MonitorIcon([int]$Size) {
    $image = New-Object Drawing.Bitmap $Size,$Size
    $g = [Drawing.Graphics]::FromImage($image)
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $tile = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#203C33'))
    $stroke = New-Object Drawing.Pen ([Drawing.ColorTranslator]::FromHtml('#A1E3C0')),5
    try {
        $g.SmoothingMode = 'AntiAlias'
        $g.ScaleTransform($Size / 64.0, $Size / 64.0)
        $path.AddArc(2,2,20,20,180,90); $path.AddArc(42,2,20,20,270,90)
        $path.AddArc(42,42,20,20,0,90); $path.AddArc(2,42,20,20,90,90); $path.CloseFigure()
        $g.FillPath($tile,$path)
        $stroke.LineJoin = 'Round'; $stroke.StartCap = 'Round'; $stroke.EndCap = 'Round'
        [Drawing.PointF[]]$points = @([Drawing.PointF]::new(11,34),[Drawing.PointF]::new(21,34),
            [Drawing.PointF]::new(27,18),[Drawing.PointF]::new(35,47),[Drawing.PointF]::new(42,29),[Drawing.PointF]::new(53,29))
        $g.DrawLines($stroke,$points)
    } finally { $g.Dispose(); $path.Dispose(); $tile.Dispose(); $stroke.Dispose() }
    return $image
}

$sizes = @(16,24,32,48,64,128,256)
$frames = foreach ($size in $sizes) {
    $image = New-MonitorIcon $size
    $ms = New-Object IO.MemoryStream
    $w = New-Object IO.BinaryWriter $ms
    try {
        $maskStride = 4 * [int][Math]::Ceiling($size / 32.0)
        $w.Write([int]40); $w.Write([int]$size); $w.Write([int]($size * 2))
        $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([int]0); $w.Write([int]($size*$size*4))
        1..4 | ForEach-Object { $w.Write([int]0) }
        for ($y=$size-1; $y -ge 0; $y--) {
            for ($x=0; $x -lt $size; $x++) { $w.Write([int]$image.GetPixel($x,$y).ToArgb()) }
        }
        $w.Write((New-Object byte[] ($maskStride*$size)))
        [pscustomobject]@{ Size=$size; Data=$ms.ToArray() }
    } finally { $image.Dispose(); $w.Dispose(); $ms.Dispose() }
}
$icon = New-Object IO.BinaryWriter ([IO.File]::Create((Join-Path $Destination 'Monitor.ico')))
try {
    $icon.Write([uint16]0); $icon.Write([uint16]1); $icon.Write([uint16]$frames.Count)
    $offset = 6 + 16 * $frames.Count
    foreach ($frame in $frames) {
        $icon.Write([byte]($frame.Size % 256)); $icon.Write([byte]($frame.Size % 256))
        $icon.Write([uint16]0); $icon.Write([uint16]1); $icon.Write([uint16]32)
        $icon.Write([int]$frame.Data.Length); $icon.Write([int]$offset)
        $offset += $frame.Data.Length
    }
    foreach ($frame in $frames) { $icon.Write([byte[]]$frame.Data) }
} finally { $icon.Dispose() }

$panel = New-Object Drawing.Bitmap 328,628,([Drawing.Imaging.PixelFormat]::Format24bppRgb)
$g = [Drawing.Graphics]::FromImage($panel)
$mark = New-MonitorIcon 176
$brand = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot 'branding\nsis-header.bmp'))
$font = New-Object Drawing.Font 'Segoe UI',32,([Drawing.FontStyle]::Regular),([Drawing.GraphicsUnit]::Pixel)
$text = New-Object Drawing.SolidBrush ([Drawing.ColorTranslator]::FromHtml('#202936'))
$format = New-Object Drawing.StringFormat
try {
    $g.Clear([Drawing.Color]::White)
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $g.DrawImageUnscaled($mark,76,80)
    $format.Alignment = 'Center'
    $g.DrawString('Chepio Monitor',$font,$text,([Drawing.RectangleF]::new(0,280,328,80)),$format)
    $g.DrawImageUnscaled($brand,14,493)
    $panel.Save((Join-Path $Destination 'sidebar.bmp'),[Drawing.Imaging.ImageFormat]::Bmp)
} finally { $g.Dispose(); $panel.Dispose(); $mark.Dispose(); $brand.Dispose(); $font.Dispose(); $text.Dispose(); $format.Dispose() }
