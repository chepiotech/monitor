param([Parameter(Mandatory=$true)][string]$Destination)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
$master = [Drawing.Image]::FromFile((Join-Path (Split-Path $PSScriptRoot -Parent) 'Monitor Icon'))

function New-MonitorIcon([int]$Size) {
    $image = New-Object Drawing.Bitmap $Size,$Size,([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($image)
    $attributes = New-Object Drawing.Imaging.ImageAttributes
    try {
        $g.CompositingMode = 'SourceCopy'
        $g.InterpolationMode = 'HighQualityBicubic'
        $g.PixelOffsetMode = 'HighQuality'
        $attributes.SetWrapMode([Drawing.Drawing2D.WrapMode]::TileFlipXY)
        $scale = $Size / [Math]::Max($master.Width,$master.Height)
        $width = [int][Math]::Round($master.Width*$scale); $height = [int][Math]::Round($master.Height*$scale)
        $bounds = [Drawing.Rectangle]::new([int](($Size-$width)/2),[int](($Size-$height)/2),$width,$height)
        $g.DrawImage($master,$bounds,0,0,$master.Width,$master.Height,[Drawing.GraphicsUnit]::Pixel,$attributes)
    } finally { $g.Dispose(); $attributes.Dispose() }
    return $image
}

$sizes = @(16,20,24,32,40,48,64,128,256)
$frames = foreach ($size in $sizes) {
    $image = New-MonitorIcon $size
    $ms = New-Object IO.MemoryStream
    $w = New-Object IO.BinaryWriter $ms
    try {
        $maskStride = 4 * [int][Math]::Ceiling($size / 32.0)
        $w.Write([int]40); $w.Write([int]$size); $w.Write([int]($size * 2))
        $w.Write([uint16]1); $w.Write([uint16]32); $w.Write([int]0); $w.Write([int]($size*$size*4))
        1..4 | ForEach-Object { $w.Write([int]0) }
        $mask = New-Object byte[] ($maskStride*$size)
        for ($y=$size-1; $y -ge 0; $y--) {
            for ($x=0; $x -lt $size; $x++) {
                $pixel = $image.GetPixel($x,$y)
                $w.Write([int]$pixel.ToArgb())
                if ($pixel.A -eq 0) {
                    $at = ($size-1-$y)*$maskStride + ($x -shr 3)
                    $mask[$at] = $mask[$at] -bor (128 -shr ($x % 8))
                }
            }
        }
        $w.Write($mask)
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
} finally { $g.Dispose(); $panel.Dispose(); $mark.Dispose(); $brand.Dispose(); $font.Dispose(); $text.Dispose(); $format.Dispose(); $master.Dispose() }
