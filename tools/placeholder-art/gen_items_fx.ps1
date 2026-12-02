# Placeholder generator: items and effects (Notion dev doc 14 section 5).
# Run: powershell -ExecutionPolicy Bypass -File tools/placeholder-art/gen_items_fx.ps1 [-ArtRoot <dir>]
param([string]$Root = (Resolve-Path "$PSScriptRoot/../..").Path, [string]$ArtRoot = '')
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/_common.ps1"
if (-not $ArtRoot) { $ArtRoot = Join-Path $Root 'Assets/_Project/05.Art' }
$fxDir = Join-Path $ArtRoot 'Effects'

function Finish-Fx($f, $withOutline) { $f.g.Dispose(); if ($withOutline) { Add-Outline $f.bmp }; return $f.bmp }
function Arc($g, $hex, $w, $x, $y, $rw, $rh, $start, $sweep) {
    $p = New-Object System.Drawing.Pen (C $hex), $w
    $g.DrawArc($p, [single]$x, [single]$y, [single]$rw, [single]$rh, [single]$start, [single]$sweep); $p.Dispose()
}

# ---- battery pickups (small 16, big 24), 4-frame sparkle
function Battery($size, $k) {
    $f = New-Frame $size $size; $g = $f.g
    $s = $size / 16.0
    Rect $g '#3FA34D' (4 * $s) (4 * $s) (8 * $s) (10 * $s)
    Rect $g '#C87533' (4 * $s) (4 * $s) (8 * $s) (3 * $s)
    Rect $g '#E0E0E0' (6.5 * $s) (2 * $s) (3 * $s) (2 * $s)
    Poly $g '#FFE35A' @(@((8.5 * $s), (8 * $s)), @((6.5 * $s), (11 * $s)), @((8 * $s), (11 * $s)), @((7.5 * $s), (13 * $s)), @((9.5 * $s), (10 * $s)), @((8 * $s), (10 * $s)))
    $sp = @(@(2, 3), @(12, 2), @(13, 11), @(2, 12))[$k]
    Rect $g '#FFFFFF' ($sp[0] * $s) ($sp[1] * $s) ([Math]::Max(1, $s)) ([Math]::Max(1, $s))
    return Finish-Fx $f $true
}
Save-Strip @(0..3 | % { Battery 16 $_ }) (Join-Path $fxDir 'item_battery_small.png')
Save-Strip @(0..3 | % { Battery 24 $_ }) (Join-Path $fxDir 'item_battery_big.png')

# ---- slash trails 64x64, SE only, flattened on the iso floor (ellipse 2:1)
function Slash($k, $heavy) {
    $f = New-Frame 64 64; $g = $f.g
    $w = if ($heavy) { 5 } else { 3 }
    $sweep = @(70, 150, 150)[$k]
    $col = @('#FFFFFF', '#FFF2C0', '#E8A060')[$k]
    Arc $g '#E87722' ($w + 2) 6 18 52 28 -40 $sweep
    Arc $g $col $w 6 18 52 28 -40 $sweep
    if ($heavy -and $k -ge 1) {
        $r = 8 + $k * 6
        Arc $g '#FFE35A' 2 (44 - $r) (44 - $r / 2) (2 * $r) $r 0 360
    }
    return Finish-Fx $f $false
}
Save-Strip @(0..2 | % { Slash $_ $false }) (Join-Path $fxDir 'fx_slash_light_SE.png')
Save-Strip @(0..2 | % { Slash $_ $true }) (Join-Path $fxDir 'fx_slash_heavy_SE.png')

# ---- small 16x16 effects
function Burst($k, $hex, $core) {
    $f = New-Frame 16 16; $g = $f.g
    $r = @(3, 6, 5)[$k]
    Poly $g $hex @(@(8, (8 - $r)), @((8 + $r / 3), (8 - $r / 3)), @((8 + $r), 8), @((8 + $r / 3), (8 + $r / 3)), @(8, (8 + $r)), @((8 - $r / 3), (8 + $r / 3)), @((8 - $r), 8), @((8 - $r / 3), (8 - $r / 3)))
    if ($k -lt 2) { Rect $g $core 7 7 2 2 }
    return Finish-Fx $f $false
}
Save-Strip @(0..2 | % { Burst $_ '#FFE35A' '#FFFFFF' }) (Join-Path $fxDir 'fx_wing_spark.png')
function Glow($k) {
    $f = New-Frame 16 16; $g = $f.g
    $r = @(3, 5, 4)[$k]
    Ell $g '#FFB040' (8 - $r - 1) (8 - $r - 1) (2 * $r + 2) (2 * $r + 2)
    Ell $g '#FFE35A' (8 - $r) (8 - $r) (2 * $r) (2 * $r)
    Rect $g '#FFFFFF' 7 7 2 2
    return Finish-Fx $f $false
}
Save-Strip @(0..2 | % { Glow $_ }) (Join-Path $fxDir 'fx_charge_glow.png')
function Dust($k) {
    $f = New-Frame 16 16; $g = $f.g
    $c = @('#E8E0D0', '#D8CCB8', '#C0B4A0')[$k]
    $sz = @(4, 6, 5)[$k]
    Ell $g $c (3 - $k) (10 - $k) $sz ($sz - 1); Ell $g $c (8 + $k) (9 - $k) ($sz - 1) ($sz - 2)
    return Finish-Fx $f $false
}
Save-Strip @(0..2 | % { Dust $_ }) (Join-Path $fxDir 'fx_dash_dust.png')

# ---- fluff cloud (spawn) 32x32, 4 frames
function Cloud($k) {
    $f = New-Frame 32 32; $g = $f.g
    $s = @(0.5, 1.0, 1.1, 0.8)[$k]
    foreach ($p in @(@(16, 18, 10), @(9, 20, 7), @(23, 20, 7), @(13, 13, 7), @(20, 13, 6))) {
        $r = $p[2] * $s; Ell $g '#F4F1EA' ($p[0] - $r) ($p[1] - $r) (2 * $r) (2 * $r)
    }
    if ($k -ge 2) { Ell $g '#D8D2C8' 12 18 8 4 }
    return Finish-Fx $f ($k -lt 3)
}
Save-Strip @(0..3 | % { Cloud $_ }) (Join-Path $fxDir 'fx_fluff_cloud.png')

# ---- debris pieces 8x8 (one strip per kind, each frame is a variant)
function Piece($kind, $v) {
    $f = New-Frame 8 8; $g = $f.g
    switch ($kind) {
        'cotton'    { Ell $g '#F4F1EA' (1 + $v % 2) (1 + $v % 2) (6 - $v % 2) (5 - $v) }
        'screw'     { Rect $g '#B0B0B8' 3 2 2 5; Rect $g '#D0D0D8' 2 1 4 2; if ($v) { Line $g '#808088' 3 4 4 4 } }
        'gear'      { Ell $g '#C79A3A' 1 1 6 6; Rect $g '#C79A3A' 3 0 2 8; Rect $g '#C79A3A' 0 3 8 2; Rect $g '#6A4A1A' 3 3 2 2 }
        'spring'    { foreach ($y in 1, 3, 5) { Line $g '#B0B0B8' 1 $y 6 ($y + 1) } }
        'button'    { $c = @('#E04848', '#4A8FE0', '#5CC17A')[$v]; Ell $g $c 1 1 6 6; Rect $g '#2A1A12' 3 3 1 1; Rect $g '#2A1A12' 5 4 1 1 }
        'porcelain' { Poly $g '#F6F0EA' @(@(1, (2 + $v)), @(6, 1), @((5 - $v), 7)) ; Line $g '#4A7AC8' 2 (3 + $v) 4 3 }
        'gold'      { Poly $g '#E0B030' @(@(1, 3), @((5 + $v), 1), @(6, 6), @(2, 6)) }
        'paper'     { Poly $g '#F0E8D0' @(@(1, 2), @(6, (1 + $v)), @(7, 6), @(2, 7)); Line $g '#E04848' 2 4 5 4 }
    }
    return Finish-Fx $f ($kind -ne 'cotton')
}
$kinds = [ordered]@{ cotton = 3; screw = 2; gear = 2; spring = 2; button = 3; porcelain = 3; gold = 2; paper = 2 }
foreach ($k in $kinds.Keys) { Save-Strip @(0..($kinds[$k] - 1) | % { Piece $k $_ }) (Join-Path $fxDir "fx_debris_$k.png") }

# ---- floor remains 16x16
function Remains($type, $v) {
    $f = New-Frame 16 16; $g = $f.g
    if ($type -eq 'fluff') {
        foreach ($p in @(@(3, 9, 6), @(8, 8, 5), @(6, 11, 5))) { Ell $g '#F4F1EA' ($p[0] + $v) ($p[1] - $v % 2) $p[2] ($p[2] - 2) }
    } else {
        Rect $g '#B0B0B8' (3 + $v) 10 3 2; Ell $g '#C79A3A' (8 - $v) 8 4 4; Rect $g '#E04848' (5) (12 - $v) 2 2; Line $g '#B0B0B8' 9 12 13 (11 + $v % 2)
    }
    return Finish-Fx $f $true
}
Save-Strip @(0..2 | % { Remains 'fluff' $_ }) (Join-Path $fxDir 'fx_floor_fluff.png')
Save-Strip @(0..2 | % { Remains 'parts' $_ }) (Join-Path $fxDir 'fx_floor_parts.png')
