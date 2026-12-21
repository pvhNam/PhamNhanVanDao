# Run in PowerShell 7 on Windows after editing the poem, then run PixelTrial.
# Only these rasterized lines of text are needed to rebuild the wall on other platforms.
$ErrorActionPreference = 'Stop'
$columns = @(
    '太初一氣開天','乾坤自此分明','北冥深處藏鯤','一躍扶搖九霄',
    '星河倒映滄海','月落萬川歸一','八門封鎖虛空','天書萬象歸元',
    '閉門一念換世','玄筆落墨成山','青龍鎮守東方','白虎長嘯西山',
    '朱雀振翅南天','玄武負圖北海','雷動萬法俱寂','水擊三千里外'
)
if ($columns.Count -ne 16 -or $columns.Where({$_.Length -ne 6}).Count) { throw 'Expected 16 lines of six characters each' }
$Verses = $columns -join ''
Add-Type -AssemblyName System.Drawing
$font = [Drawing.FontFamily]::new('STKaiti')
$cell = [Drawing.Bitmap]::new(48, 48)
$canvas = [Drawing.Graphics]::FromImage($cell)
$canvas.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
$pen = [Drawing.Pen]::new([Drawing.Color]::White, 0.8)
$pen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
$alpha = [byte[]]::new(48 * 48 * $Verses.Length)
$index = 0
foreach ($letter in $Verses.ToCharArray()) {
    $canvas.Clear([Drawing.Color]::Black)
    $shape = [Drawing.Drawing2D.GraphicsPath]::new()
    $shape.AddString([string]$letter, $font, 0, 46, [Drawing.PointF]::Empty, [Drawing.StringFormat]::GenericTypographic)
    $box = $shape.GetBounds()
    $canvas.ResetTransform()
    $canvas.TranslateTransform(24 - $box.X - $box.Width/2, 24 - $box.Y - $box.Height/2)
    $canvas.FillPath([Drawing.Brushes]::White, $shape)
    $canvas.DrawPath($pen, $shape)
    $shape.Dispose()
    for ($y = 0; $y -lt 48; $y++) {
        for ($x = 0; $x -lt 48; $x++) {
            $alpha[$index++] = $cell.GetPixel($x,$y).R
        }
    }
}
$canvas.Dispose()
$font.Dispose()
$pen.Dispose()
$cell.Dispose()
$mask = [IO.File]::Create((Join-Path $PSScriptRoot 'ScriptureLines.deflate'))
try {
    $pack = [IO.Compression.DeflateStream]::new($mask,[IO.Compression.CompressionLevel]::Optimal)
    try { $pack.Write($alpha,0,$alpha.Length) } finally { $pack.Dispose() }
} finally { $mask.Dispose() }
