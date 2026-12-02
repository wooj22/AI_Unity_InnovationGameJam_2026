# Placeholder tile generator (Nightmare Teddy art assist)
# Spec: Notion dev doc 14 section 4 - isometric 2:1, floor 32x16 diamond, back walls 16x48 per tile edge,
# front edge 32x16 (SW/SE), exit door on NE wall (closed 1, open 4).
# Run: powershell -ExecutionPolicy Bypass -File tools/placeholder-art/gen_tiles.ps1
param([string]$Root = (Resolve-Path "$PSScriptRoot/../..").Path)
Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'
$OutDir = Join-Path $Root 'Assets/_Project/Art/Tiles'
New-Item -ItemType Directory -Force $OutDir | Out-Null

function C([string]$hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
function Shade($c, [double]$k) { [System.Drawing.Color]::FromArgb($c.A, [Math]::Min(255, [int]($c.R * $k)), [Math]::Min(255, [int]($c.G * $k)), [Math]::Min(255, [int]($c.B * $k))) }
function Hash([int]$x, [int]$y, [int]$s) { (($x * 37 + $y * 101 + $s * 59 + $x * $y * 7) % 97 + 97) % 97 }
function New-Bmp($w, $h) { New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format32bppArgb) }
function Save($bmp, $name) { $p = Join-Path $OutDir $name; $bmp.Save($p, [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose(); Write-Host "saved $name" }

# ---- floor: iso coords a (top->right edge), b (top->left edge), both 0..16 inside the diamond
function Floor-Color($room, [double]$a, [double]$b, [int]$x, [int]$y, [int]$v) {
    $h = Hash $x $y $v
    switch ($room) {
        'entrance' {   # stone flags
            if (($a % 8) -lt 1 -or ($b % 8) -lt 1) { return C '#4C4C57' }
            $c = C '#6E6E7A'
            if ($h -lt 8) { $c = C '#83838F' }
            if ($v -eq 2 -and [Math]::Abs($a - $b * 0.6 - 4) -lt 0.6 -and $a -gt 2 -and $a -lt 10) { $c = C '#45454F' }
            if ($v -eq 3 -and $h -lt 14 -and $a -gt 8) { $c = C '#5F7A52' }
            return $c
        }
        'hall' {       # puzzle play mat
            $pal = @('#E05A5A', '#4A8FE0', '#F2C94C', '#5CC17A')
            $i = ([int][Math]::Floor($a / 8) + 2 * [int][Math]::Floor($b / 8) + $v) % 4
            $c = C $pal[$i]
            if (($a % 8) -lt 1 -or ($b % 8) -lt 1) { $c = Shade $c 0.75 }
            elseif ($h -lt 6) { $c = Shade $c 1.12 }
            return $c
        }
        'tower' {      # wooden boards along a
            $row = [int][Math]::Floor($b / 4)
            if (($b % 4) -lt 0.7) { return C '#4E2E16' }
            if ((($a + $row * 5 + $v * 3) % 16) -lt 0.7) { return C '#4E2E16' }
            $c = if ($row % 2 -eq 0) { C '#8A5A32' } else { C '#7A4E2A' }
            if ($h -lt 10) { $c = Shade $c 0.9 }
            if ($v -eq 3 -and [Math]::Abs($a - 10) -lt 1 -and [Math]::Abs($b - 6) -lt 1) { $c = C '#4E2E16' }
            return $c
        }
        'boss' {       # red carpet with gold motif
            $c = C '#8E1E2A'
            if ($a -lt 1.5 -or $a -gt 14.5 -or $b -lt 1.5 -or $b -gt 14.5) { return C '#6A121C' }
            if ($a -lt 2.5 -or $a -gt 13.5 -or $b -lt 2.5 -or $b -gt 13.5) { return C '#D4A640' }
            $d = [Math]::Abs($a - 8) + [Math]::Abs($b - 8)
            if ($v -ne 2 -and $d -gt 2.5 -and $d -lt 3.5) { return C '#C0943A' }
            if ($v -eq 3 -and $d -lt 1.2) { return C '#E7C45A' }
            if ($h -lt 6) { $c = Shade $c 0.88 }
            return $c
        }
    }
}
function Make-Floor($room, $v) {
    $bmp = New-Bmp 32 16
    for ($y = 0; $y -lt 16; $y++) { for ($x = 0; $x -lt 32; $x++) {
        $cx = $x + 0.5 - 16; $cy = $y + 0.5
        $a = $cy + $cx / 2; $b = $cy - $cx / 2
        if ($a -lt 0 -or $a -gt 16 -or $b -lt 0 -or $b -gt 16) { continue }
        $bmp.SetPixel($x, $y, (Floor-Color $room $a $b $x $y $v))
    } }
    return $bmp
}
# front edge: SE edge is a in [13,16], SW edge is b in [13,16]
function Make-Edge($room, $side, $col) {
    $bmp = New-Bmp 32 16
    $base = C $col
    for ($y = 0; $y -lt 16; $y++) { for ($x = 0; $x -lt 32; $x++) {
        $cx = $x + 0.5 - 16; $cy = $y + 0.5
        $a = $cy + $cx / 2; $b = $cy - $cx / 2
        if ($a -lt 0 -or $a -gt 16 -or $b -lt 0 -or $b -gt 16) { continue }
        $d = if ($side -eq 'SE') { 16 - $a } else { 16 - $b }
        if ($d -gt 3) { continue }
        $c = if ($d -gt 2) { Shade $base 1.25 } elseif ($d -gt 1) { $base } else { Shade $base 0.65 }
        $bmp.SetPixel($x, $y, $c)
    } }
    return $bmp
}

# ---- back wall (NW face). Base line runs from (0,47) up to (16,39). Height 40.
function Wall-Color($room, [double]$s, [double]$t, [int]$x, [int]$y) {
    if ($t -gt 37) { switch ($room) { 'entrance' { return C '#9A9AA6' } 'hall' { return C '#FFFFFF' } 'tower' { return C '#A8774A' } 'boss' { return C '#D4A640' } } }
    if ($t -lt 3) { switch ($room) { 'entrance' { return C '#3E3E48' } 'hall' { return C '#4A8FE0' } 'tower' { return C '#4E2E16' } 'boss' { return C '#2A1030' } } }
    switch ($room) {
        'entrance' {
            $row = [int][Math]::Floor($t / 6)
            if (($t % 6) -lt 1) { return C '#4C4C57' }
            if ((($s + ($row % 2) * 4) % 8) -lt 1) { return C '#4C4C57' }
            if ((Hash $x $y 1) -lt 10) { return C '#7C7C88' }
            return C '#6A6A76'
        }
        'hall' {
            if ($t -gt 14 -and $t -lt 16) { return C '#F2C94C' }
            if ($t -le 14) { return C '#F4DDE4' }
            if (([int][Math]::Floor($s / 2)) % 2 -eq 0) { return C '#F7B8C8' } else { return C '#FCE8EE' }
        }
        'tower' {
            if (($s % 4) -lt 0.8) { return C '#4E2E16' }
            if ((Hash $x $y 2) -lt 8) { return C '#6A4222' }
            return C '#734A28'
        }
        'boss' {
            if (($s % 8) -lt 3) { return C '#7A1020' }
            if ((Hash $x $y 3) -lt 6) { return C '#4A2A5A' }
            return C '#3E2050'
        }
    }
}
function Make-WallNW($room) {
    $bmp = New-Bmp 16 48
    for ($y = 0; $y -lt 48; $y++) { for ($x = 0; $x -lt 16; $x++) {
        $yb = 48 - ($x + 0.5) / 2
        $t = $yb - ($y + 0.5)
        if ($t -lt 0 -or $t -gt 40) { continue }
        $bmp.SetPixel($x, $y, (Wall-Color $room $x $t $x $y))
    } }
    return $bmp
}
function Make-WallNE($room) {   # mirror of NW, shaded darker (light comes from the left)
    $src = Make-WallNW $room
    $bmp = New-Bmp 16 48
    for ($y = 0; $y -lt 48; $y++) { for ($x = 0; $x -lt 16; $x++) {
        $p = $src.GetPixel(15 - $x, $y); if ($p.A -gt 0) { $bmp.SetPixel($x, $y, (Shade $p 0.78)) }
    } }
    $src.Dispose(); return $bmp
}
function Make-Corner($room) {   # 8x48 pillar where NW and NE walls meet
    $bmp = New-Bmp 8 48
    for ($y = 4; $y -lt 48; $y++) { for ($x = 0; $x -lt 8; $x++) {
        $t = 47 - $y
        $c = Wall-Color $room 1 $t $x $y
        if ($x -ge 4) { $c = Shade $c 0.78 }
        if ($t -gt 37 -and $t -lt 43) { $c = Wall-Color $room 1 39 $x $y }
        if ($t -le 3) { $c = Wall-Color $room 1 1 $x $y }
        $bmp.SetPixel($x, $y, $c)
    } }
    return $bmp
}

# ---- exit door on the NE wall, spans 2 wall cells (32 px). Base line from (0,32) down to (32,48).
function Make-Door([double]$open) {
    $bmp = New-Bmp 32 48
    for ($y = 0; $y -lt 48; $y++) { for ($x = 0; $x -lt 32; $x++) {
        $s = $x + 0.5
        $t = (32 + $s / 2) - ($y + 0.5)
        if ($t -lt 0) { continue }
        $inFrame = $s -ge 5 -and $s -le 27 -and $t -le 30
        $inHole = $s -ge 7 -and $s -le 25 -and $t -le 28
        # rounded top
        $arch = 28 - [Math]::Pow(($s - 16) / 9, 2) * 4
        if ($t -gt $arch + 2) { continue }
        if (-not $inFrame) { continue }
        if (-not $inHole -or $t -gt $arch) { $bmp.SetPixel($x, $y, (C '#C79A3A')); continue }   # gold frame
        $panelEdge = 7 + (25 - 7) * (1 - $open)                                                # door slides to the left
        if ($s -le $panelEdge) {
            $c = C '#3D6FC4'
            if ([Math]::Abs($s - ($panelEdge - 3)) -lt 1.2 -and [Math]::Abs($t - 13) -lt 1.2) { $c = C '#E04848' }   # knob
            elseif ([Math]::Abs($s - 12) + [Math]::Abs($t - 20) -lt 2.5 -and $open -lt 0.5) { $c = C '#F2C94C' }   # star
            elseif (($t % 9) -lt 0.8) { $c = C '#2C5296' }
            $bmp.SetPixel($x, $y, $c)
        } else {
            $glow = if ($t -lt 6) { C '#3A2450' } else { C '#1A1024' }
            $bmp.SetPixel($x, $y, $glow)
        }
    } }
    return $bmp
}

$rooms = [ordered]@{ entrance = '#8A8A96'; hall = '#E8E8F0'; tower = '#9A6A3A'; boss = '#D4A640' }
foreach ($room in $rooms.Keys) {
    foreach ($v in 1..3) { Save (Make-Floor $room $v) "tile_${room}_floor_$v.png" }
    foreach ($side in 'SW', 'SE') { Save (Make-Edge $room $side $rooms[$room]) "tile_${room}_edge_$side.png" }
    Save (Make-WallNW $room) "tile_${room}_wall_NW.png"
    Save (Make-WallNE $room) "tile_${room}_wall_NE.png"
    Save (Make-Corner $room) "tile_${room}_wallcorner.png"
}
Save (Make-Door 0) 'door_exit_closed.png'
$frames = @(0.25, 0.5, 0.75, 1.0) | ForEach-Object { Make-Door $_ }
$strip = New-Bmp 128 48
$g = [System.Drawing.Graphics]::FromImage($strip)
for ($i = 0; $i -lt 4; $i++) { $g.DrawImageUnscaled($frames[$i], $i * 32, 0); $frames[$i].Dispose() }
$g.Dispose()
Save $strip 'door_exit_open.png'
