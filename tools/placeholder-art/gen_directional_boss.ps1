# Bake a direction-by-frame atlas of the original pixel-art toy king. Rows 0–3 walk, 4–7 summon.
param([string]$Output = (Join-Path $PSScriptRoot '../../Assets/_Project/05.Art/Boss/ToyKingDirectional.png'))
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/_common.ps1"

function Draw-King([int]$direction, [int]$row) {
    $frame = New-Frame 80 96
    $g = $frame.g
    # E, NE, N, NW, W, SW, S, SE. The front of the coat and the face follow the projected heading.
    $angle = $direction * [Math]::PI / 4
    $side = [Math]::Cos($angle)
    $front = -[Math]::Sin($angle)
    $bob = if ($row -lt 4) { @(0, 1, 0, 1)[$row] } else { 0 }
    $stride = if ($row -lt 4) { @(2, 0, -2, 0)[$row] } else { 0 }
    $raise = if ($row -ge 4) { @(0, 8, 14, 15)[$row - 4] } else { 0 }
    $half = [int](13 + 6 * [Math]::Abs($front))
    $jewelX = 40 + [int](10 * $side + 13 * $front)
    $staffX = 40 + [int](13 * $side + 11 * $front)
    $jewelY = 25 + $bob - $raise + [int](3 * $front)
    $handY = $jewelY + 30

    function Draw-Staff {
        Rect $g '#8E5930' ($staffX - 1) ($jewelY + 4) 4 35
        Rect $g '#E3AC4C' $staffX ($jewelY + 4) 2 35
        Ell $g '#AC263C' ($staffX - 4) $jewelY 10 10
        Ell $g '#FF7A73' ($staffX - 2) ($jewelY + 1) 4 4
        Ell $g '#D9A878' ($jewelX - 3) $handY 8 7
        if ($raise -ge 14) {
            Poly $g '#FFE396' @(@($staffX, ($jewelY - 5)), @(($staffX + 6), ($jewelY + 5)), @($staffX, ($jewelY + 13)), @(($staffX - 5), ($jewelY + 5)))
            Rect $g '#FFF7DC' ($staffX - 1) ($jewelY + 4) 3 3
        }
    }

    if ($front -lt -0.45) { Draw-Staff }
    # Cape drapes behind the leading edge of the coat; the back has a large embroidered diamond.
    $trail = [int](-5 * $side)
    Poly $g '#641829' @(@((27 + $trail), (39 + $bob)), @((55 + $trail), (39 + $bob)), @((62 + $trail), 91), @((17 + $trail), 91))
    Poly $g '#9B2A3D' @(@((30 + $trail), (43 + $bob)), @((49 + $trail), (43 + $bob)), @((52 + $trail), 90), @((24 + $trail), 90))
    $footGap = [int](5 + 4 * [Math]::Abs($front))
    Rect $g '#3A2A2A' (35 - $footGap) (86 - [Math]::Max(0, $stride)) 10 8
    Rect $g '#3A2A2A' (35 + $footGap) (86 - [Math]::Max(0, -$stride)) 10 8
    Rect $g '#A66737' (37 + $footGap) (88 - [Math]::Max(0, -$stride)) 4 2

    if ($front -ge -0.25) {
        $center = 40 + [int](6 * $side)
        Poly $g '#512875' @(@((40 - $half), (43 + $bob)), @((40 + $half), (43 + $bob)), @((42 + $half), 87), @((38 - $half), 87))
        Poly $g '#784297' @(@(($center - 8), (43 + $bob)), @(($center + 5), (45 + $bob)), @(($center + 9), 85), @(($center - 12), 85))
        Rect $g '#E7DBCB' (38 - $half) 85 (2 * $half + 4) 4
        Rect $g '#F4E5D6' ($center - 2) (45 + $bob) 5 40
        foreach ($i in 0..3) {
            Rect $g '#6E526A' $center (49 + $bob + $i * 9) 2 2
            Rect $g '#E8B74F' ($center - 7) (52 + $bob + $i * 8) 3 3
        }
    } else {
        $center = 40 + [int]($side * 5)
        Poly $g '#4B192F' @(@(($center - 9), (44 + $bob)), @(($center + 9), (44 + $bob)), @(($center + 12), 86), @(($center - 13), 86))
        Poly $g '#CE8C4A' @(@($center, 56), @(($center + 6), 67), @($center, 77), @(($center - 6), 67))
        Poly $g '#7B3052' @(@($center, 59), @(($center + 4), 67), @($center, 74), @(($center - 4), 67))
        Rect $g '#D9A35A' ($center - 10) 84 20 2
    }

    Ell $g '#AA704E' 26 (16 + $bob) 28 28
    Ell $g '#D9A878' (29 + [int](3 * $side)) (17 + $bob) 23 24
    Ell $g '#E9C28C' (31 + [int](3 * $side)) (17 + $bob) 16 10
    $face = 40 + [int](9 * $side)
    if ($front -gt 0.35) {
        $spacing = [int](4 + 2 * $front)
        foreach ($x in @(($face - $spacing), ($face + $spacing))) {
            Ell $g '#241420' ($x - 2) (26 + $bob) 4 5
            Rect $g '#EF5351' ($x - 1) (27 + $bob) 2 2
        }
        Line $g '#613049' ($face - 5) (36 + $bob) ($face + 5) (36 + $bob)
        Rect $g '#613049' ($face - 5) (36 + $bob) 1 2
        Rect $g '#613049' ($face + 5) (36 + $bob) 1 2
    } elseif ($front -ge -0.25) {
        Ell $g '#291629' ($face - 1) (25 + $bob) 4 5
        Rect $g '#EF5351' $face (26 + $bob) 2 2
        Line $g '#613049' ($face - 2) (36 + $bob) ($face + 3) (36 + $bob)
    } else {
        Line $g '#9A6347' ($face + [int](-9 * $side)) (19 + $bob) ($face + [int](-9 * $side)) (36 + $bob)
    }

    Rect $g '#B4978E' 24 (40 + $bob) 32 5
    Rect $g '#F1DFCF' 26 (39 + $bob) 28 4
    $cy = 4 + $bob
    $crownCenter = 40 + [int](3 * $side)
    Rect $g '#A66731' ($crownCenter - 14) ($cy + 10) 28 7
    Rect $g '#D4A640' ($crownCenter - 14) ($cy + 9) 28 5
    foreach ($i in 0..4) {
        $x = $crownCenter - 14 + $i * 6
        $tip = $cy + [Math]::Abs(2 - $i)
        Poly $g '#E5B650' @(@($x, ($cy + 10)), @(($x + 5), ($cy + 10)), @(($x + 2), $tip))
    }
    if ($front -ge -0.25) {
        Rect $g '#B82C4D' ($crownCenter - 2) ($cy + 10) 4 4
        Rect $g '#4A8FE0' ($crownCenter - 10) ($cy + 11) 3 3
        Rect $g '#5CC17A' ($crownCenter + 8) ($cy + 11) 3 3
    } else { Rect $g '#E8C36B' ($crownCenter - 3) ($cy + 12) 6 1 }

    if ($front -ge -0.45) { Draw-Staff }
    $g.Dispose()
    Add-Outline $frame.bmp
    return $frame.bmp
}

$atlas = New-Frame 640 768
try {
    for ($row = 0; $row -lt 8; $row++) {
        for ($direction = 0; $direction -lt 8; $direction++) {
            $spriteFrame = Draw-King $direction $row
            $atlas.g.DrawImageUnscaled($spriteFrame, $direction * 80, $row * 96)
            $spriteFrame.Dispose()
        }
    }
    $atlas.g.Dispose()
    $atlas.bmp.Save([System.IO.Path]::GetFullPath($Output), [System.Drawing.Imaging.ImageFormat]::Png)
} finally {
    $atlas.bmp.Dispose()
}
