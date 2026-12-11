# Zeichnet die 16 Eigenschafts-Symbole und den einfaerbbaren Stern fuer Viking's Starlevel.
# Ausgabe: Icons\Affix_<Name>.png (128x128), Icons\Star.png (64x64, weiss -> wird im Spiel eingefaerbt),
#          Icons\preview_affixes.png (Uebersicht mit Namen).
# Aufruf:  powershell -ExecutionPolicy Bypass -File tools\make_affix_icons.ps1
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'Icons'
New-Item -ItemType Directory -Force $out | Out-Null

function C($r, $g, $b, $a = 255) { [Drawing.Color]::FromArgb($a, $r, $g, $b) }
function P([double[]]$xy) { $pts = @(); for ($i = 0; $i -lt $xy.Length; $i += 2) { $pts += New-Object Drawing.PointF($xy[$i], $xy[$i + 1]) }; , $pts }

$S = 128
$dark = C 24 20 17
$outline = C 15 12 10

function New-Canvas {
    $bmp = New-Object Drawing.Bitmap $S, $S
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'
    $g.Clear([Drawing.Color]::Transparent)
    return $bmp, $g
}

# runde Plakette: dunkle Flaeche, Ring in der Farbe der Eigenschaft
function Draw-Badge($g, $col) {
    $g.FillEllipse((New-Object Drawing.SolidBrush (C 0 0 0 110)), 6, 9, 118, 118)
    $g.FillEllipse((New-Object Drawing.SolidBrush $dark), 6, 6, 116, 116)
    $g.DrawEllipse((New-Object Drawing.Pen($col, 7)), 10, 10, 108, 108)
    $g.DrawEllipse((New-Object Drawing.Pen((C 255 255 255 40), 2)), 16, 16, 96, 96)
}

# Flaeche mit dunklem Rand
function Fill-Shape($g, $path, $col) {
    $pen = New-Object Drawing.Pen($outline, 6); $pen.LineJoin = 'Round'
    $g.DrawPath($pen, $path)
    $g.FillPath((New-Object Drawing.SolidBrush $col), $path)
}
function Poly($xy) { $p = New-Object Drawing.Drawing2D.GraphicsPath; $p.AddPolygon((P $xy)); $p }
function Line($g, $col, $w, $x1, $y1, $x2, $y2) {
    $po = New-Object Drawing.Pen($outline, ($w + 5)); $po.StartCap = 'Round'; $po.EndCap = 'Round'
    $pc = New-Object Drawing.Pen($col, $w); $pc.StartCap = 'Round'; $pc.EndCap = 'Round'
    $g.DrawLine($po, $x1, $y1, $x2, $y2); $g.DrawLine($pc, $x1, $y1, $x2, $y2)
}
function Arc($g, $col, $w, $x, $y, $wd, $ht, $start, $sweep) {
    $po = New-Object Drawing.Pen($outline, ($w + 5)); $po.StartCap = 'Round'; $po.EndCap = 'Round'
    $pc = New-Object Drawing.Pen($col, $w); $pc.StartCap = 'Round'; $pc.EndCap = 'Round'
    $g.DrawArc($po, $x, $y, $wd, $ht, $start, $sweep); $g.DrawArc($pc, $x, $y, $wd, $ht, $start, $sweep)
}
function ShieldPath { $p = New-Object Drawing.Drawing2D.GraphicsPath
    $p.AddLine(64, 30, 94, 40); $p.AddBezier(94, 40, 94, 72, 84, 88, 64, 100); $p.AddBezier(64, 100, 44, 88, 34, 72, 34, 40); $p.CloseFigure(); $p }
function DropPath($cx, $top, $r) { $p = New-Object Drawing.Drawing2D.GraphicsPath
    $p.AddBezier($cx, $top, ($cx + $r * 0.4), ($top + $r * 0.9), ($cx + $r), ($top + $r * 1.4), ($cx + $r), ($top + $r * 1.9))
    $p.AddArc(($cx - $r), ($top + $r * 0.9), (2 * $r), (2 * $r), 0, 180)
    $p.AddBezier(($cx - $r), ($top + $r * 1.9), ($cx - $r), ($top + $r * 1.4), ($cx - $r * 0.4), ($top + $r * 0.9), $cx, $top); $p.CloseFigure(); $p }

$icons = [ordered]@{
    Fiery        = @{ de = 'Feurig';         col = (C 255 120 30) }
    Frozen       = @{ de = 'Eisig';          col = (C 120 200 255) }
    Toxic        = @{ de = 'Giftig';         col = (C 110 230 70) }
    Shocking     = @{ de = 'Blitzend';       col = (C 190 120 255) }
    Regenerating = @{ de = 'Regenerierend';  col = (C 80 220 120) }
    Shielded     = @{ de = ("Gesch$([char]0xFC)tzt");      col = (C 200 205 215) }
    Reflecting   = @{ de = 'Spiegelnd';      col = (C 240 240 250) }
    Unstoppable  = @{ de = 'Unaufhaltsam';   col = (C 170 120 80) }
    Swift        = @{ de = 'Flink';          col = (C 255 220 60) }
    Berserker    = @{ de = 'Berserker';      col = (C 235 50 40) }
    Vampiric     = @{ de = 'Blutsaugend';    col = (C 180 20 40) }
    Draining     = @{ de = 'Zehrend';        col = (C 185 230 50) }
    Crushing     = @{ de = 'Durchschlagend'; col = (C 210 120 50) }
    Explosive    = @{ de = 'Explosiv';       col = (C 255 200 50) }
    Summoner     = @{ de = ("Rudelf$([char]0xFC)hrer");    col = (C 235 225 205) }
    Blinking     = @{ de = 'Springend';      col = (C 170 110 255) }
}

function Draw-Glyph($g, $name, $col) {
    switch ($name) {
        'Fiery' {
            $p = New-Object Drawing.Drawing2D.GraphicsPath
            $p.AddBezier(64, 26, 70, 44, 92, 54, 90, 78); $p.AddBezier(90, 78, 89, 94, 76, 102, 64, 102)
            $p.AddBezier(64, 102, 50, 102, 38, 92, 38, 76); $p.AddBezier(38, 76, 38, 62, 48, 56, 50, 46)
            $p.AddBezier(50, 46, 56, 54, 58, 60, 58, 64); $p.AddBezier(58, 64, 62, 52, 66, 40, 64, 26); $p.CloseFigure()
            Fill-Shape $g $p $col
            $q = New-Object Drawing.Drawing2D.GraphicsPath
            $q.AddBezier(64, 62, 70, 72, 78, 78, 76, 88); $q.AddBezier(76, 88, 74, 96, 54, 96, 52, 88); $q.AddBezier(52, 88, 52, 80, 60, 74, 64, 62); $q.CloseFigure()
            $g.FillPath((New-Object Drawing.SolidBrush (C 255 230 120)), $q)
        }
        'Frozen' {
            foreach ($a in 0, 60, 120) {
                $r = [Math]::PI * $a / 180; $dx = [Math]::Sin($r) * 36; $dy = [Math]::Cos($r) * 36
                Line $g $col 7 (64 - $dx) (64 - $dy) (64 + $dx) (64 + $dy)
                foreach ($s in 1, -1) {
                    $bx = 64 + $s * $dx * 0.62; $by = 64 + $s * $dy * 0.62
                    foreach ($t in 1, -1) {
                        $r2 = $r + $t * [Math]::PI / 4 * $s; $ex = $bx + $s * [Math]::Sin($r2) * 13; $ey = $by + $s * [Math]::Cos($r2) * 13
                        Line $g $col 5 $bx $by $ex $ey
                    }
                }
            }
        }
        'Toxic' {
            Fill-Shape $g (DropPath 60 26 24) $col
            $g.FillEllipse((New-Object Drawing.SolidBrush (C 220 255 200)), 48, 62, 9, 14)
            foreach ($b in @(@(86, 40, 14), @(94, 62, 9), @(30, 46, 10))) {
                $g.DrawEllipse((New-Object Drawing.Pen($outline, 6)), $b[0], $b[1], $b[2], $b[2])
                $g.FillEllipse((New-Object Drawing.SolidBrush $col), $b[0], $b[1], $b[2], $b[2])
            }
        }
        'Shocking' { Fill-Shape $g (Poly @(72, 24, 40, 70, 60, 70, 50, 104, 90, 54, 68, 54, 82, 24)) $col }
        'Regenerating' {
            $p = New-Object Drawing.Drawing2D.GraphicsPath
            $p.AddBezier(64, 100, 30, 76, 26, 56, 32, 46); $p.AddBezier(32, 46, 40, 30, 60, 32, 64, 46)
            $p.AddBezier(64, 46, 68, 32, 88, 30, 96, 46); $p.AddBezier(96, 46, 102, 56, 98, 76, 64, 100); $p.CloseFigure()
            Fill-Shape $g $p $col
            Line $g (C 255 255 255) 7 64 52 64 82; Line $g (C 255 255 255) 7 49 67 79 67
        }
        'Shielded' {
            Fill-Shape $g (ShieldPath) $col
            Line $g (C 120 125 140) 5 64 38 64 92; Line $g (C 120 125 140) 5 40 56 88 56
        }
        'Reflecting' {
            Fill-Shape $g (ShieldPath) (C 150 155 170)
            Arc $g $col 7 46 46 36 36 200 250
            Fill-Shape $g (Poly @(38, 58, 52, 50, 50, 68)) $col
        }
        'Unstoppable' {
            Fill-Shape $g (Poly @(30, 46, 98, 46, 98, 56, 84, 62, 84, 74, 94, 84, 94, 94, 34, 94, 34, 84, 44, 74, 44, 62, 30, 56)) $col
            Line $g (C 230 200 160) 4 36 50 92 50
        }
        'Swift' {
            Fill-Shape $g (Poly @(30, 36, 56, 64, 30, 92, 44, 92, 70, 64, 44, 36)) $col
            Fill-Shape $g (Poly @(58, 36, 84, 64, 58, 92, 72, 92, 98, 64, 72, 36)) $col
        }
        'Berserker' {
            Line $g (C 150 100 60) 7 36 98 90 34; Line $g (C 150 100 60) 7 92 98 38 34
            Fill-Shape $g (Poly @(82, 26, 104, 36, 96, 52, 86, 44)) $col
            Fill-Shape $g (Poly @(46, 26, 24, 36, 32, 52, 42, 44)) $col
        }
        'Vampiric' {
            Arc $g $col 7 30 28 68 52 200 140
            Fill-Shape $g (Poly @(42, 54, 54, 54, 48, 84)) (C 245 245 245)
            Fill-Shape $g (Poly @(74, 54, 86, 54, 80, 84)) (C 245 245 245)
            Fill-Shape $g (DropPath 80 84 7) $col
        }
        'Draining' {
            $g.DrawRectangle((New-Object Drawing.Pen($outline, 8)), 30, 74, 68, 18)
            $g.DrawRectangle((New-Object Drawing.Pen($col, 4)), 30, 74, 68, 18)
            $g.FillRectangle((New-Object Drawing.SolidBrush $col), 34, 78, 14, 10)
            Fill-Shape $g (Poly @(56, 28, 72, 28, 72, 48, 84, 48, 64, 68, 44, 48, 56, 48)) $col
        }
        'Crushing' {
            Fill-Shape $g (Poly @(64, 30, 94, 40, 92, 66, 64, 100, 58, 72, 70, 60, 60, 46)) $col
            Fill-Shape $g (Poly @(56, 32, 52, 48, 62, 60, 50, 74, 56, 98, 38, 80, 34, 40)) $col
        }
        'Explosive' {
            $g.DrawEllipse((New-Object Drawing.Pen($outline, 6)), 32, 46, 52, 52)
            $g.FillEllipse((New-Object Drawing.SolidBrush (C 70 70 75)), 32, 46, 52, 52)
            $g.FillEllipse((New-Object Drawing.SolidBrush (C 140 140 150)), 42, 56, 12, 12)
            Arc $g (C 200 170 120) 5 66 26 30 30 120 100
            Fill-Shape $g (Poly @(88, 22, 92, 32, 102, 30, 95, 38, 102, 46, 91, 43, 86, 52, 85, 41, 76, 38, 86, 34)) $col
        }
        'Summoner' {
            foreach ($h in @(@(34, 50, 20), @(74, 50, 20), @(52, 40, 24))) {
                $x = $h[0]; $y = $h[1]; $d = $h[2]
                $body = New-Object Drawing.Drawing2D.GraphicsPath; $body.AddPie(($x - 6), ($y + $d - 2), ($d + 12), ($d + 22), 180, 180)
                Fill-Shape $g $body $col
                $g.DrawEllipse((New-Object Drawing.Pen($outline, 6)), $x, $y, $d, $d)
                $g.FillEllipse((New-Object Drawing.SolidBrush $col), $x, $y, $d, $d)
            }
        }
        'Blinking' {
            Arc $g $col 6 30 30 68 68 30 280
            Arc $g $col 6 44 44 40 40 210 260
            $g.FillEllipse((New-Object Drawing.SolidBrush $col), 58, 58, 12, 12)
            Fill-Shape $g (Poly @(92, 50, 104, 66, 86, 66)) $col
        }
    }
}

foreach ($name in $icons.Keys) {
    $bmp, $g = New-Canvas
    $col = $icons[$name].col
    Draw-Badge $g $col
    Draw-Glyph $g $name $col
    $bmp.Save((Join-Path $out "Affix_$name.png"), [Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
}

# Stern: weiss mit dunklem Rand, wird im Spiel nach Staerke eingefaerbt
$star = New-Object Drawing.Bitmap 64, 64
$g = [Drawing.Graphics]::FromImage($star); $g.SmoothingMode = 'AntiAlias'; $g.Clear([Drawing.Color]::Transparent)
$pts = @(); for ($i = 0; $i -lt 10; $i++) { $a = -[Math]::PI / 2 + $i * [Math]::PI / 5; $r = if ($i % 2 -eq 0) { 28 } else { 12 }; $pts += New-Object Drawing.PointF((32 + $r * [Math]::Cos($a)), (33 + $r * [Math]::Sin($a))) }
$pen = New-Object Drawing.Pen((C 40 30 20), 5); $pen.LineJoin = 'Round'
$g.DrawPolygon($pen, $pts); $g.FillPolygon((New-Object Drawing.SolidBrush (C 255 255 255)), $pts)
$hl = @(); for ($i = 0; $i -lt 10; $i++) { $a = -[Math]::PI / 2 + $i * [Math]::PI / 5; $r = if ($i % 2 -eq 0) { 14 } else { 6 }; $hl += New-Object Drawing.PointF((30 + $r * [Math]::Cos($a)), (30 + $r * [Math]::Sin($a))) }
$g.FillPolygon((New-Object Drawing.SolidBrush (C 255 255 255 200)), $hl)
$star.Save((Join-Path $out 'Star.png'), [Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $star.Dispose()

# Vorschau mit Namen (4 x 4)
$cell = 190; $prev = New-Object Drawing.Bitmap (4 * $cell), (4 * $cell + 60)
$g = [Drawing.Graphics]::FromImage($prev); $g.SmoothingMode = 'AntiAlias'; $g.TextRenderingHint = 'AntiAlias'
$g.Clear((C 46 40 34))
$font = New-Object Drawing.Font('Segoe UI', 13, [Drawing.FontStyle]::Bold); $small = New-Object Drawing.Font('Segoe UI', 10)
$sf = New-Object Drawing.StringFormat; $sf.Alignment = 'Center'
$i = 0
foreach ($name in $icons.Keys) {
    $x = ($i % 4) * $cell; $y = [Math]::Floor($i / 4) * $cell
    $img = [Drawing.Image]::FromFile((Join-Path $out "Affix_$name.png"))
    $g.DrawImage($img, ($x + 31), ($y + 12), 128, 128); $img.Dispose()
    $g.DrawString($icons[$name].de, $font, (New-Object Drawing.SolidBrush $icons[$name].col), ($x + $cell / 2), ($y + 144), $sf)
    $g.DrawString($name, $small, (New-Object Drawing.SolidBrush (C 200 190 175)), ($x + $cell / 2), ($y + 166), $sf)
    $i++
}
# Sternfarben nach Staerke
$tiers = @(@('1-2', (C 255 200 50)), @('3-5', (C 255 140 25)), @('6-8', (C 240 40 30)), @('9-10', (C 180 80 255)))
$starImg = [Drawing.Image]::FromFile((Join-Path $out 'Star.png'))
for ($t = 0; $t -lt 4; $t++) {
    $c = $tiers[$t][1]
    $cm = New-Object Drawing.Imaging.ColorMatrix
    $cm.Matrix00 = $c.R / 255; $cm.Matrix11 = $c.G / 255; $cm.Matrix22 = $c.B / 255
    $ia = New-Object Drawing.Imaging.ImageAttributes; $ia.SetColorMatrix($cm)
    $x = 20 + $t * $cell; $y = 4 * $cell + 10
    $g.DrawImage($starImg, (New-Object Drawing.Rectangle($x, $y, 40, 40)), 0, 0, 64, 64, 'Pixel', $ia)
    $g.DrawString(("Sterne " + $tiers[$t][0]), $font, (New-Object Drawing.SolidBrush $c), ($x + 46), ($y + 8))
}
$starImg.Dispose()
$prev.Save((Join-Path $out 'preview_affixes.png'), [Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $prev.Dispose()
"OK: $($icons.Count) Symbole, Stern, Vorschau in $out"
