# Inventar-Symbole der Champion-Trophaeen: Bilder aus Trophaeen\Neu\ freistellen (grauer Hintergrund per
# Flutfuellung vom Rand) und als 128x128 PNG nach Icons\Trophies\ schreiben.
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root 'Trophaeen\Neu'; $dst = Join-Path $root 'Icons\Trophies'
New-Item -ItemType Directory -Force $dst | Out-Null
$S = 256
foreach ($f in Get-ChildItem $src -Filter *.png) {
  $img = [System.Drawing.Image]::FromFile($f.FullName)
  $bmp = New-Object System.Drawing.Bitmap $S, $S, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($img, 0, 0, $S, $S); $g.Dispose(); $img.Dispose()
  $rect = New-Object System.Drawing.Rectangle 0, 0, $S, $S
  $data = $bmp.LockBits($rect, 'ReadWrite', $bmp.PixelFormat); $px = New-Object byte[] ($S * $S * 4)
  [Runtime.InteropServices.Marshal]::Copy($data.Scan0, $px, 0, $px.Length)
  $bg = New-Object bool[] ($S * $S); $q = New-Object 'System.Collections.Generic.Queue[int]'
  for ($i = 0; $i -lt $S; $i++) { $q.Enqueue($i); $q.Enqueue(($S - 1) * $S + $i); $q.Enqueue($i * $S); $q.Enqueue($i * $S + $S - 1) }
  while ($q.Count -gt 0) {
    $p = $q.Dequeue(); if ($bg[$p]) { continue }
    $b = $px[$p*4]; $gg = $px[$p*4+1]; $r = $px[$p*4+2]
    $max = [Math]::Max($r, [Math]::Max($gg, $b)); $min = [Math]::Min($r, [Math]::Min($gg, $b))
    if ($max - $min -gt 18 -or $max -lt 150) { continue }   # nicht grau oder zu dunkel -> Objekt
    $bg[$p] = $true; $x = $p % $S; $y = [int][Math]::Floor($p / $S)
    if ($x -gt 0) { $q.Enqueue($p - 1) }; if ($x -lt $S - 1) { $q.Enqueue($p + 1) }
    if ($y -gt 0) { $q.Enqueue($p - $S) }; if ($y -lt $S - 1) { $q.Enqueue($p + $S) }
  }
  for ($p = 0; $p -lt $S * $S; $p++) {
    if ($bg[$p]) { $px[$p*4+3] = 0; continue }
    $x = $p % $S; $y = [int][Math]::Floor($p / $S); $n = 0   # weiche Kante: Nachbarn im Hintergrund
    if ($x -gt 0 -and $bg[$p-1]) { $n++ }; if ($x -lt $S-1 -and $bg[$p+1]) { $n++ }
    if ($y -gt 0 -and $bg[$p-$S]) { $n++ }; if ($y -lt $S-1 -and $bg[$p+$S]) { $n++ }
    if ($n -gt 0) { $px[$p*4+3] = [byte](255 - $n * 50) }
  }
  [Runtime.InteropServices.Marshal]::Copy($px, 0, $data.Scan0, $px.Length); $bmp.UnlockBits($data)
  $out = New-Object System.Drawing.Bitmap 128, 128, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $g = [System.Drawing.Graphics]::FromImage($out); $g.InterpolationMode = 'HighQualityBicubic'; $g.DrawImage($bmp, 0, 0, 128, 128); $g.Dispose()
  $out.Save((Join-Path $dst $f.Name), [System.Drawing.Imaging.ImageFormat]::Png); $out.Dispose(); $bmp.Dispose()
}
"$((Get-ChildItem $dst).Count) Symbole"
