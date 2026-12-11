# Zeichnet icon.png (256x256) fuer Thunderstore: grosser Stern mit "10", drei Eigenschafts-Symbole, Name.
# Aufruf: powershell -ExecutionPolicy Bypass -File tools\make_mod_icon.ps1
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$S = 256
$bmp = New-Object Drawing.Bitmap $S, $S
$g = [Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAliasGridFit'; $g.InterpolationMode = 'HighQualityBicubic'

# Hintergrund: dunkler Verlauf mit Rand
$rect = New-Object Drawing.Rectangle 0, 0, $S, $S
$bg = New-Object Drawing.Drawing2D.LinearGradientBrush($rect, [Drawing.Color]::FromArgb(255, 38, 30, 48), [Drawing.Color]::FromArgb(255, 14, 12, 18), 90)
$g.FillRectangle($bg, $rect)
$g.DrawRectangle((New-Object Drawing.Pen([Drawing.Color]::FromArgb(255, 180, 80, 255), 6)), 3, 3, $S - 7, $S - 7)

# Grosser Stern (violett = 9-10 Sterne)
function StarPts($cx, $cy, $ro, $ri) { $p = @(); for ($i = 0; $i -lt 10; $i++) { $a = -[Math]::PI / 2 + $i * [Math]::PI / 5; $r = if ($i % 2 -eq 0) { $ro } else { $ri }; $p += New-Object Drawing.PointF(($cx + $r * [Math]::Cos($a)), ($cy + $r * [Math]::Sin($a))) }; , $p }
$pts = StarPts 128 100 88 38
$glow = New-Object Drawing.Drawing2D.GraphicsPath; $glow.AddPolygon($pts)
$pen = New-Object Drawing.Pen([Drawing.Color]::FromArgb(255, 30, 15, 40), 10); $pen.LineJoin = 'Round'
$g.DrawPath($pen, $glow)
$sb = New-Object Drawing.Drawing2D.LinearGradientBrush((New-Object Drawing.Rectangle 40, 12, 176, 176), [Drawing.Color]::FromArgb(255, 225, 160, 255), [Drawing.Color]::FromArgb(255, 140, 50, 230), 90)
$g.FillPath($sb, $glow)
$f = New-Object Drawing.Font('Segoe UI Black', 40, [Drawing.FontStyle]::Bold, [Drawing.GraphicsUnit]::Pixel)
$sf = New-Object Drawing.StringFormat; $sf.Alignment = 'Center'; $sf.LineAlignment = 'Center'
$g.DrawString('10', $f, (New-Object Drawing.SolidBrush([Drawing.Color]::FromArgb(160, 30, 10, 40))), 130, 110, $sf)
$g.DrawString('10', $f, [Drawing.Brushes]::White, 128, 108, $sf)

# Drei Eigenschafts-Symbole unten
$icons = 'Fiery', 'Explosive', 'Vampiric'
for ($i = 0; $i -lt 3; $i++) {
    $img = [Drawing.Image]::FromFile((Join-Path $root "Icons\Affix_$($icons[$i]).png"))
    $g.DrawImage($img, 46 + $i * 58, 172, 48, 48); $img.Dispose()
}

# Name
$f2 = New-Object Drawing.Font('Segoe UI', 22, [Drawing.FontStyle]::Bold, [Drawing.GraphicsUnit]::Pixel)
$g.DrawString("VIKING'S STARLEVEL", $f2, (New-Object Drawing.SolidBrush([Drawing.Color]::FromArgb(255, 255, 200, 50))), 128, 236, $sf)

$bmp.Save((Join-Path $root 'icon.png'), [Drawing.Imaging.ImageFormat]::Png)
$g.Dispose(); $bmp.Dispose()
"OK icon.png"
