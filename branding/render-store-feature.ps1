Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$bitmap = [Drawing.Bitmap]::new(1024, 500)
$graphics = [Drawing.Graphics]::FromImage($bitmap)
$icon = [Drawing.Image]::FromFile((Join-Path $PSScriptRoot 'brain-keyboard-icon-1024.png'))
$title = [Drawing.Font]::new('Segoe UI', 64, [Drawing.FontStyle]::Bold, [Drawing.GraphicsUnit]::Pixel)
$subtitle = [Drawing.Font]::new('Segoe UI', 27, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
$caption = [Drawing.Font]::new('Segoe UI', 21, [Drawing.FontStyle]::Regular, [Drawing.GraphicsUnit]::Pixel)
$white = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#F5F7FC'))
$mint = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#75F0C2'))
$muted = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#BCC9DF'))
try {
    $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.TextRenderingHint = [Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $graphics.Clear([Drawing.ColorTranslator]::FromHtml('#101A31'))
    $graphics.FillRectangle($mint, 64, 76, 56, 5)
    $graphics.DrawString("Brain`nKeyboard", $title, $white, [single]58, [single]100)
    $graphics.DrawString('Myanmar + English', $subtitle, $mint, [single]64, [single]286)
    $graphics.DrawString('Offline voice typing', $caption, $muted, [single]64, [single]355)
    $graphics.DrawString('Translation tools', $caption, $muted, [single]64, [single]388)
    $graphics.DrawImage($icon, 642, 98, 320, 320)
    $bitmap.Save((Join-Path $PSScriptRoot 'brain-keyboard-play-feature.png'), [Drawing.Imaging.ImageFormat]::Png)
} finally {
    $graphics.Dispose(); $bitmap.Dispose(); $icon.Dispose(); $title.Dispose(); $subtitle.Dispose()
    $caption.Dispose(); $white.Dispose(); $mint.Dispose(); $muted.Dispose()
}
