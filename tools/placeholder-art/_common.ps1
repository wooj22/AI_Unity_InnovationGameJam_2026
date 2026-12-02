# Shared drawing helpers for placeholder art generators (dot-source this file)
Add-Type -AssemblyName System.Drawing

function C($hex) { if ($hex -is [System.Drawing.Color]) { return $hex }; [System.Drawing.ColorTranslator]::FromHtml($hex) }
$OUTLINE = C '#2A1A12'

function New-Frame($w, $h) {
    $bmp = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'None'; $g.PixelOffsetMode = 'Half'; $g.InterpolationMode = 'NearestNeighbor'
    $g.Clear([System.Drawing.Color]::Transparent)
    return @{ bmp = $bmp; g = $g }
}
function Ell($g, $hex, $x, $y, $w, $h) { $b = New-Object System.Drawing.SolidBrush (C $hex); $g.FillEllipse($b, [single]$x, [single]$y, [single]$w, [single]$h); $b.Dispose() }
function Rect($g, $hex, $x, $y, $w, $h) { $b = New-Object System.Drawing.SolidBrush (C $hex); $g.FillRectangle($b, [single]$x, [single]$y, [single]$w, [single]$h); $b.Dispose() }
function Poly($g, $hex, $pts) {
    $b = New-Object System.Drawing.SolidBrush (C $hex)
    $arr = [System.Drawing.PointF[]]($pts | ForEach-Object { New-Object System.Drawing.PointF ([single]$_[0]), ([single]$_[1]) })
    $g.FillPolygon($b, $arr); $b.Dispose()
}
function Line($g, $hex, $x1, $y1, $x2, $y2) { $p = New-Object System.Drawing.Pen (C $hex), 1; $g.DrawLine($p, [single]$x1, [single]$y1, [single]$x2, [single]$y2); $p.Dispose() }

function Add-Outline($bmp) {
    $w = $bmp.Width; $h = $bmp.Height
    $solid = New-Object 'bool[,]' $w, $h
    for ($y = 0; $y -lt $h; $y++) { for ($x = 0; $x -lt $w; $x++) { $solid[$x, $y] = $bmp.GetPixel($x, $y).A -gt 0 } }
    for ($y = 0; $y -lt $h; $y++) { for ($x = 0; $x -lt $w; $x++) {
        if ($solid[$x, $y]) { continue }
        $n = ($x -gt 0 -and $solid[($x - 1), $y]) -or ($x -lt $w - 1 -and $solid[($x + 1), $y]) -or ($y -gt 0 -and $solid[$x, ($y - 1)]) -or ($y -lt $h - 1 -and $solid[$x, ($y + 1)])
        if ($n) { $bmp.SetPixel($x, $y, $OUTLINE) }
    } }
}
function Tint($bmp, $hex, [double]$t) {
    $c = C $hex
    for ($y = 0; $y -lt $bmp.Height; $y++) { for ($x = 0; $x -lt $bmp.Width; $x++) {
        $p = $bmp.GetPixel($x, $y); if ($p.A -eq 0) { continue }
        $bmp.SetPixel($x, $y, [System.Drawing.Color]::FromArgb($p.A, [int]($p.R + ($c.R - $p.R) * $t), [int]($p.G + ($c.G - $p.G) * $t), [int]($p.B + ($c.B - $p.B) * $t)))
    } }
}
function Save-Strip($frames, $path) {
    $fw = $frames[0].Width; $fh = $frames[0].Height
    $sheet = New-Object System.Drawing.Bitmap ($fw * $frames.Count), $fh, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($sheet); $g.Clear([System.Drawing.Color]::Transparent)
    for ($i = 0; $i -lt $frames.Count; $i++) { $g.DrawImageUnscaled($frames[$i], $i * $fw, 0) }
    $g.Dispose()
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    $sheet.Save($path, [System.Drawing.Imaging.ImageFormat]::Png); $sheet.Dispose()
    foreach ($f in $frames) { $f.Dispose() }
    Write-Host "saved $path ($($frames.Count) frames)"
}

function Shade($c, [double]$k) { [System.Drawing.Color]::FromArgb($c.A, [Math]::Min(255, [int]($c.R * $k)), [Math]::Min(255, [int]($c.G * $k)), [Math]::Min(255, [int]($c.B * $k))) }
