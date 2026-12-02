# Placeholder generator: floor decorations, no collision (Notion dev doc 14 section 4).
# 32x32, pivot bottom center (deco_rail is a flat 32x16 floor decal, pivot center).
# Run: powershell -ExecutionPolicy Bypass -File tools/placeholder-art/gen_deco.ps1 [-ArtRoot <dir>]
param([string]$Root = (Resolve-Path "$PSScriptRoot/../..").Path, [string]$ArtRoot = '')
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/_common.ps1"
if (-not $ArtRoot) { $ArtRoot = Join-Path $Root 'Assets/_Project/05.Art' }
$dir = Join-Path $ArtRoot 'Tiles'

# iso cube: footprint centered at (cx, by) half-width s, height s
function Cube($g, $cx, $by, $s, $hex) {
    $c = C $hex; $h = $s / 2
    Poly $g (Shade $c 0.85) @(@(($cx - $s), ($by - $h)), @($cx, $by), @($cx, ($by - $s)), @(($cx - $s), ($by - $h - $s)))
    Poly $g (Shade $c 0.65) @(@($cx, $by), @(($cx + $s), ($by - $h)), @(($cx + $s), ($by - $h - $s)), @($cx, ($by - $s)))
    Poly $g $c @(@(($cx - $s), ($by - $h - $s)), @($cx, ($by - $s - 2 * $h)), @(($cx + $s), ($by - $h - $s)), @($cx, ($by - $s)))
    Rect $g '#FFFFFF' ($cx - $s / 2 - 1) ($by - $s / 2 - $h) 2 3
}
function Fin($f) { $f.g.Dispose(); Add-Outline $f.bmp; return $f.bmp }

$f = New-Frame 32 32; $g = $f.g
Cube $g 10 30 6 '#E04848'; Cube $g 22 30 6 '#4A8FE0'; Cube $g 16 22 6 '#F2C94C'
Save-Strip @(Fin $f) (Join-Path $dir 'deco_blocks.png')

$f = New-Frame 32 32; $g = $f.g
Rect $g '#5C3A1E' 9 29 10 2; Rect $g '#8A8A96' 13 6 2 24
Poly $g '#E04848' @(@(15, 6), @(29, 10), @(15, 15)); Poly $g '#F2C94C' @(@(15, 9), @(22, 10.5), @(15, 12))
Ell $g '#F2C94C' 12 3 4 4
Save-Strip @(Fin $f) (Join-Path $dir 'deco_flag.png')

$f = New-Frame 32 32; $g = $f.g
Ell $g '#4A3A2A' 11 27 10 4                                         # hole in floor
Rect $g '#C79A3A' 15 16 3 13
Ell $g '#E0B030' 5 4 11 11; Ell $g '#E0B030' 17 4 11 11; Rect $g '#C79A3A' 13 8 7 4
Ell $g '#7A5A1A' 8 7 5 5; Ell $g '#7A5A1A' 20 7 5 5
Save-Strip @(Fin $f) (Join-Path $dir 'deco_windup_key.png')

$f = New-Frame 32 32; $g = $f.g
Ell $g '#00000040' 7 27 18 5
Ell $g '#F4F0E8' 6 10 20 20
Poly $g '#E04848' @(@(16, 10), @(10, 14), @(13, 28), @(16, 30)); Poly $g '#4A8FE0' @(@(16, 10), @(22, 14), @(19, 28), @(16, 30))
Ell $g '#F2C94C' 14 9 4 3
Save-Strip @(Fin $f) (Join-Path $dir 'deco_ball.png')

# train rail decal 32x16 along the NE-SW diagonal of the floor diamond
$f = New-Frame 32 16; $g = $f.g
foreach ($k in 0..3) { $x = 6 + $k * 6; $y = 13 - $k * 3; Poly $g '#6A4222' @(@(($x - 3), ($y - 1)), @(($x + 1), ($y - 3)), @(($x + 3), ($y - 2)), @(($x - 1), $y)) }
Line $g '#B0B0B8' 2 12 26 0; Line $g '#B0B0B8' 6 15 30 3
$f.g.Dispose()
Save-Strip @($f.bmp) (Join-Path $dir 'deco_rail.png')
