param(
    [string]$OutputPath = (Join-Path $PSScriptRoot '..\src\Scena.Desktop\Brand\Scena.ico')
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

function New-RoundedRectanglePath {
    param(
        [float]$X,
        [float]$Y,
        [float]$Width,
        [float]$Height,
        [float]$Radius
    )

    $diameter = $Radius * 2
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $path.AddArc($X, $Y, $diameter, $diameter, 180, 90)
    $path.AddArc($X + $Width - $diameter, $Y, $diameter, $diameter, 270, 90)
    $path.AddArc($X + $Width - $diameter, $Y + $Height - $diameter, $diameter, $diameter, 0, 90)
    $path.AddArc($X, $Y + $Height - $diameter, $diameter, $diameter, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-ScenaPng {
    param([int]$Size)

    $bitmap = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
    $graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.Clear([System.Drawing.Color]::Transparent)

    $scale = $Size / 64.0
    $backgroundPath = New-RoundedRectanglePath (3 * $scale) (3 * $scale) (58 * $scale) (58 * $scale) (15 * $scale)
    $gradient = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.PointF]::new(3 * $scale, 3 * $scale),
        [System.Drawing.PointF]::new(61 * $scale, 61 * $scale),
        [System.Drawing.Color]::FromArgb(255, 103, 80, 243),
        [System.Drawing.Color]::FromArgb(255, 24, 184, 201))
    $graphics.FillPath($gradient, $backgroundPath)

    $markBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 248, 250, 255))
    $segments = @(
        @(16, 14, 32, 9, 4.5),
        @(14, 18, 9, 17, 4.5),
        @(16, 27, 32, 9, 4.5),
        @(41, 31, 9, 19, 4.5),
        @(16, 43, 32, 9, 4.5)
    )

    foreach ($segment in $segments) {
        $segmentPath = New-RoundedRectanglePath `
            ($segment[0] * $scale) `
            ($segment[1] * $scale) `
            ($segment[2] * $scale) `
            ($segment[3] * $scale) `
            ($segment[4] * $scale)
        $graphics.FillPath($markBrush, $segmentPath)
        $segmentPath.Dispose()
    }

    $stream = [System.IO.MemoryStream]::new()
    $bitmap.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $stream.ToArray()

    $stream.Dispose()
    $markBrush.Dispose()
    $gradient.Dispose()
    $backgroundPath.Dispose()
    $graphics.Dispose()
    $bitmap.Dispose()
    return $bytes
}

$sizes = @(16, 24, 32, 48, 64, 128, 256)
$images = @($sizes | ForEach-Object { New-ScenaPng $_ })
$destination = [System.IO.Path]::GetFullPath($OutputPath)
$destinationDirectory = [System.IO.Path]::GetDirectoryName($destination)
[System.IO.Directory]::CreateDirectory($destinationDirectory) | Out-Null

$file = [System.IO.File]::Create($destination)
$writer = [System.IO.BinaryWriter]::new($file)
$writer.Write([uint16]0)
$writer.Write([uint16]1)
$writer.Write([uint16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
for ($index = 0; $index -lt $sizes.Count; $index++) {
    $size = $sizes[$index]
    $encodedSize = if ($size -eq 256) { 0 } else { $size }
    $writer.Write([byte]$encodedSize)
    $writer.Write([byte]$encodedSize)
    $writer.Write([byte]0)
    $writer.Write([byte]0)
    $writer.Write([uint16]1)
    $writer.Write([uint16]32)
    $writer.Write([uint32]$images[$index].Length)
    $writer.Write([uint32]$offset)
    $offset += $images[$index].Length
}

foreach ($image in $images) {
    $writer.Write($image)
}

$writer.Dispose()
$file.Dispose()
Write-Host "Icône Scena générée : $destination"
