# Placeholder generator: UI (Notion dev doc 14 section 6).
# Run: powershell -ExecutionPolicy Bypass -File tools/placeholder-art/gen_ui.ps1 [-ArtRoot <dir>]
param([string]$Root = (Resolve-Path "$PSScriptRoot/../..").Path, [string]$ArtRoot = '')
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/_common.ps1"
if (-not $ArtRoot) { $ArtRoot = Join-Path $Root 'Assets/_Project/05.Art' }
$uiDir = Join-Path $ArtRoot 'UI'

function Done($f, $withOutline) { $f.g.Dispose(); if ($withOutline) { Add-Outline $f.bmp }; return $f.bmp }
function Text($g, $s, $size, $hex, $x, $y, $bold) {
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::SingleBitPerPixelGridFit
    $style = if ($bold) { [System.Drawing.FontStyle]::Bold } else { [System.Drawing.FontStyle]::Regular }
    $font = New-Object System.Drawing.Font 'Consolas', ([single]$size), $style, ([System.Drawing.GraphicsUnit]::Pixel)
    $b = New-Object System.Drawing.SolidBrush (C $hex)
    $fmt = New-Object System.Drawing.StringFormat; $fmt.Alignment = 'Center'
    $g.DrawString($s, $font, $b, [single]$x, [single]$y, $fmt); $font.Dispose(); $b.Dispose()
}

# hearts 16x16
function Heart($full) {
    $f = New-Frame 16 16; $g = $f.g
    $c = if ($full) { '#E04848' } else { '#3A2A3A' }
    Ell $g $c 2 3 7 7; Ell $g $c 7 3 7 7
    Poly $g $c @(@(2, 7), @(14, 7), @(8, 14))
    if ($full) { Rect $g '#FF9A9A' 4 5 2 2 }
    return Done $f $true
}
Save-Strip @(Heart $true) (Join-Path $uiDir 'ui_heart_full.png')
Save-Strip @(Heart $false) (Join-Path $uiDir 'ui_heart_empty.png')

# battery gauge frame 100x12 + one cell 9x8 (10 cells = 100)
$f = New-Frame 100 12; $g = $f.g
Rect $g '#2A1A12' 0 0 96 12; Rect $g '#1A1024' 1 1 94 10; Rect $g '#C87533' 96 3 4 6
Save-Strip @(Done $f $false) (Join-Path $uiDir 'ui_battery_frame.png')
$f = New-Frame 9 8; $g = $f.g; Rect $g '#3FA34D' 0 0 9 8; Rect $g '#7FE08A' 0 0 9 2
Save-Strip @(Done $f $false) (Join-Path $uiDir 'ui_battery_cell.png')

# boss hp bar frame 320x12 + fill 1x8 (stretched)
$f = New-Frame 320 12; $g = $f.g
Rect $g '#D4A640' 0 0 320 12; Rect $g '#1A1024' 2 2 316 8
foreach ($x in 0, 314) { Rect $g '#E04848' ($x + 1) 3 4 6 }
Save-Strip @(Done $f $false) (Join-Path $uiDir 'ui_bossbar_frame.png')
$f = New-Frame 4 8; $g = $f.g; Rect $g '#B02030' 0 0 4 8; Rect $g '#E04848' 0 0 4 2
Save-Strip @(Done $f $false) (Join-Path $uiDir 'ui_bossbar_fill.png')

# buttons 96x24 (9-slice border 4px)
function Button($sel) {
    $f = New-Frame 96 24; $g = $f.g
    $edge = if ($sel) { '#F2C94C' } else { '#8A7AA0' }
    $fill = if ($sel) { '#5A2A8A' } else { '#2E2040' }
    Rect $g $edge 1 0 94 24; Rect $g $edge 0 1 96 22
    Rect $g $fill 3 3 90 18
    Rect $g (Shade (C $fill) 1.3) 3 3 90 3
    return Done $f $false
}
Save-Strip @(Button $false) (Join-Path $uiDir 'ui_button_normal.png')
Save-Strip @(Button $true) (Join-Path $uiDir 'ui_button_selected.png')

# door arrow 16x16, 2 frames (bob)
function Arrow($k) {
    $f = New-Frame 16 16; $g = $f.g
    Poly $g '#F2C94C' @(@(3, (4 + $k * 2)), @(13, (4 + $k * 2)), @(8, (12 + $k * 2)))
    return Done $f $true
}
Save-Strip @(0, 1 | % { Arrow $_ }) (Join-Path $uiDir 'ui_door_arrow.png')

# title logo ~240x80
$f = New-Frame 240 80; $g = $f.g
Text $g 'NIGHTMARE' 30 '#5A2A8A' 122 6 $true
Text $g 'NIGHTMARE' 30 '#E8D8F8' 120 4 $true
Text $g 'TEDDY' 40 '#8E1E2A' 122 36 $true
Text $g 'TEDDY' 40 '#F2C94C' 120 34 $true
Save-Strip @(Done $f $true) (Join-Path $uiDir 'ui_title_logo.png')

# full-screen placeholders 480x270
function Scene($kind) {
    $f = New-Frame 480 270; $g = $f.g
    if ($kind -eq 'title') {
        Rect $g '#1A1024' 0 0 480 270
        for ($i = 0; $i -lt 40; $i++) { Rect $g '#E8D8F8' (($i * 97) % 480) (($i * 53) % 150) 1 1 }
        Ell $g '#F4ECC0' 380 30 50 50; Ell $g '#1A1024' 392 26 46 46                  # crescent moon
        # toy castle silhouette
        Rect $g '#3E2050' 120 120 240 150
        foreach ($t in @(@(110, 70, 40), @(220, 40, 40), @(330, 70, 40))) {
            Rect $g '#3E2050' $t[0] $t[1] $t[2] 200
            Poly $g '#5A2A8A' @(@(($t[0] - 4), $t[1]), @(($t[0] + $t[2] + 4), $t[1]), @(($t[0] + $t[2] / 2), ($t[1] - 36)))
        }
        Rect $g '#F2C94C' 232 150 16 24                                                 # lit window
        # teddy silhouette with chainsaw
        Ell $g '#2A1A12' 60 180 50 60; Ell $g '#2A1A12' 62 140 46 44; Ell $g '#2A1A12' 58 132 16 16; Ell $g '#2A1A12' 96 132 16 16
        Poly $g '#B0B0B8' @(@(100, 200), @(170, 170), @(174, 178), @(104, 208))
        Text $g 'TITLE ILLUST (PLACEHOLDER)' 12 '#8A7AA0' 240 252 $false
    } else {
        Rect $g '#F6E0C0' 0 0 480 270                                                   # morning bedroom wall
        Rect $g '#A8D8F8' 300 30 120 90; Rect $g '#FFFFFF' 358 30 4 90; Rect $g '#FFFFFF' 300 73 120 4   # window
        Poly $g '#FFF4D0' @(@(300, 120), @(420, 120), @(380, 270), @(220, 270))        # light beam
        Rect $g '#C89060' 0 200 480 70                                                  # floor
        Rect $g '#8A5A32' 60 130 280 90; Rect $g '#F4F0E8' 70 140 260 40; Rect $g '#4A8FE0' 150 150 190 50   # bed + blanket
        Ell $g '#F2C8A0' 96 128 40 36; Ell $g '#6A4A2A' 94 124 44 18                      # child head
        Ell $g '#8B5A2B' 150 120 34 34; Ell $g '#8B5A2B' 148 112 12 12; Ell $g '#8B5A2B' 174 112 12 12; Ell $g '#C89A64' 160 134 14 10   # teddy
        Text $g 'ENDING CUT (PLACEHOLDER)' 12 '#8A5A32' 240 252 $false
    }
    return Done $f $false
}
Save-Strip @(Scene 'title') (Join-Path $uiDir 'ui_title_illust.png')
Save-Strip @(Scene 'ending') (Join-Path $uiDir 'ui_ending_1.png')
