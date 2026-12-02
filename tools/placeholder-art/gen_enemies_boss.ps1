# Placeholder generator: jack-in-the-box (yellow/purple), porcelain doll (white/gold), toy king boss, caged child.
# Spec: Notion dev doc 14 section 3. Isometric, SE/NE only (SW/NW flipped in code), horizontal strips, bottom-center pivot.
# Run: powershell -ExecutionPolicy Bypass -File tools/placeholder-art/gen_enemies_boss.ps1
param([string]$Root = (Resolve-Path "$PSScriptRoot/../..").Path, [string]$ArtRoot = '')
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/_common.ps1"
if (-not $ArtRoot) { $ArtRoot = Join-Path $Root 'Assets/_Project/05.Art' }
$enemyDir = Join-Path $ArtRoot 'Enemies'
$bossDir = Join-Path $ArtRoot 'Boss'

function Finish($f) { $f.g.Dispose(); Add-Outline $f.bmp; return $f.bmp }
function Speed($g, $x, $y) { foreach ($k in 0..2) { Line $g '#E8E0D0' ($x + $k) ($y + $k * 4) ($x + $k + 5) ($y + $k * 4) } }

# ---------------- jack-in-the-box 32x32 ----------------
# o: open (0 closed .. 1 fully popped), head height, dx (lean), tilt (rest), dir ('SE','NE', or $null = no facing)
function Draw-Box($o, $main, $dark) {
    $f = New-Frame 32 32; $g = $f.g
    $dx = [int]$o.dx
    if ($o.speed) { Speed $g 0 18 }
    # box: footprint diamond centered (16,26), half 10x5, height 12
    Poly $g $main @(@((6 + $dx), 26), @((16 + $dx), 31), @((16 + $dx), 24), @((6 + $dx), 19))
    Poly $g $dark @(@((16 + $dx), 31), @((26 + $dx), 26), @((26 + $dx), 19), @((16 + $dx), 24))
    Rect $g "#FFFFFF" (10 + $dx) 23 2 2; Rect $g "#FFFFFF" (20 + $dx) 23 2 2     # dots on faces
    if (-not $o.head) {
        Poly $g (Shade (C $main) 1.2) @(@((6 + $dx), 19), @((16 + $dx), 14), @((26 + $dx), 19), @((16 + $dx), 24))
        Rect $g '#FFFFFF' (15 + $dx) 12 2 3                                         # question mark-ish latch
        return Finish $f
    }
    Poly $g '#2A1A22' @(@((6 + $dx), 19), @((16 + $dx), 14), @((26 + $dx), 19), @((16 + $dx), 24))   # open hole
    Poly $g (Shade (C $main) 1.2) @(@((6 + $dx), 19), @((16 + $dx), 14), @((13 + $dx), 9), @((3 + $dx), 14))   # lid flipped back
    $h = [int]$o.head; $tilt = [int]$o.tilt
    $hx = 16 + $dx + $tilt; $hy = 18 - $h
    for ($k = 0; $k -lt $h; $k += 2) { Rect $g "#B0B0B8" ($hx - 2 + ($k % 4) / 2) (18 - $k) 4 1 }   # spring
    Ell $g '#F4ECE0' ($hx - 5) ($hy - 9) 10 10                                    # face
    if ($o.dir -eq 'NE') {
        Ell $g '#E04848' ($hx - 5) ($hy - 9) 10 6                                 # hair back
    } else {
        Ell $g '#E04848' ($hx - 7) ($hy - 8) 3 4; Ell $g '#E04848' ($hx + 4) ($hy - 8) 3 4   # hair tufts
        $ex = if ($o.dir -eq 'SE') { 1 } else { 0 }
        if ($o.dizzy) { Line $g '#111111' ($hx - 2 + $ex) ($hy - 5) ($hx - 1 + $ex) ($hy - 4); Line $g '#111111' ($hx + 2 + $ex) ($hy - 5) ($hx + 3 + $ex) ($hy - 4) }
        else { Rect $g '#111111' ($hx - 2 + $ex) ($hy - 6) 1 2; Rect $g '#111111' ($hx + 2 + $ex) ($hy - 6) 1 2 }
        Rect $g '#E04848' ($hx + $ex) ($hy - 4) 2 2                               # nose
        Line $g '#A02030' ($hx - 2 + $ex) ($hy - 2) ($hx + 3 + $ex) ($hy - 2)      # grin
    }
    Poly $g $dark @(@(($hx - 3), ($hy - 9)), @(($hx + 3), ($hy - 9)), @(($hx + 1), ($hy - 13)))   # hat
    Rect $g "#F2C94C" $hx ($hy - 14) 1 1
    return Finish $f
}
$boxColors = [ordered]@{ yellow = @('#F2C94C', '#C99A1E'); purple = @('#9B59D0', '#6C3AA0') }
foreach ($col in $boxColors.Keys) {
    $m = $boxColors[$col][0]; $d = $boxColors[$col][1]
    Save-Strip @(Draw-Box @{} $m $d) (Join-Path $enemyDir "jackbox_${col}_hidden.png")
    Save-Strip @(@{head = 1 }, @{head = 3 }, @{head = 5 }, @{head = 4 } | ForEach-Object { Draw-Box $_ $m $d }) (Join-Path $enemyDir "jackbox_${col}_pop.png")
    foreach ($dir in 'SE', 'NE') {
        $s = if ($dir -eq 'SE') { 1 } else { -1 }
        Save-Strip @(@{head = 3; dir = $dir; dx = -$s }, @{head = 2; dir = $dir; dx = -2 * $s } | ForEach-Object { Draw-Box $_ $m $d }) (Join-Path $enemyDir "jackbox_${col}_aim_$dir.png")
        Save-Strip @(@{head = 5; dir = $dir; dx = 2 * $s; speed = 1 }, @{head = 5; dir = $dir; dx = 3 * $s; speed = 1 } | ForEach-Object { Draw-Box $_ $m $d }) (Join-Path $enemyDir "jackbox_${col}_dash_$dir.png")
        Save-Strip @(@{head = 3; dir = $dir; tilt = 3; dizzy = 1 }, @{head = 3; dir = $dir; tilt = -3; dizzy = 1 } | ForEach-Object { Draw-Box $_ $m $d }) (Join-Path $enemyDir "jackbox_${col}_rest_$dir.png")
    }
}

# ---------------- porcelain doll 32x40 ----------------
function Draw-Doll($dir, $o, $dress, $trim) {
    $f = New-Frame 32 40; $g = $f.g
    $se = $dir -eq 'SE'; $b = [int]$o.bob; $sw = [int]$o.sway
    Rect $g '#3A2A2A' (12 - $sw) 37 3 3; Rect $g '#3A2A2A' (17 + $sw) 37 3 3       # shoes
    Poly $g $dress @(@(13, (19 + $b)), @(19, (19 + $b)), @((24 + $sw), 37), @((8 + $sw), 37))   # bell dress
    Rect $g $trim (8 + $sw) 35 17 2                                                  # hem
    Rect $g $trim 13 (24 + $b) 6 1
    Ell $g '#F6F0EA' (8) (22 + $b - $sw) 4 6; Ell $g '#F6F0EA' (20) (22 + $b + $sw) 4 6   # porcelain hands
    if (-not $se) { Ell $g '#C8A070' 11 (5 + $b) 10 10 }
    Ell $g '#F6F0EA' 10 (7 + $b) 12 12                                               # porcelain head
    if ($se) {
        Ell $g '#C8A070' 9 (5 + $b) 14 5                                             # hair fringe
        Rect $g '#4A7AC8' 16 (12 + $b) 2 2; Rect $g '#4A7AC8' 20 (12 + $b) 2 2       # glass eyes
        Rect $g '#F2A0A8' 14 (15 + $b) 2 1; Rect $g '#F2A0A8' 21 (15 + $b) 1 1       # rosy cheeks
        Line $g '#B89A9A' 12 (9 + $b) 14 (11 + $b)                                    # crack
    } else {
        Ell $g '#C8A070' 10 (6 + $b) 12 11                                            # back hair
        Ell $g '#A88050' 14 (13 + $b) 5 5                                             # bun
    }
    Poly $g $trim @(@(9, (7 + $b)), @(23, (7 + $b)), @(21, (3 + $b)), @(11, (3 + $b)))   # bonnet
    return Finish $f
}
$dollColors = [ordered]@{ white = @('#E8E4F0', '#B8B0C8'); gold = @('#E0B030', '#A07818') }
$dollWalk = @(@{sway = 1 }, @{sway = 0; bob = 1 }, @{sway = -1 }, @{sway = 0; bob = 1 })
foreach ($col in $dollColors.Keys) { foreach ($dir in 'SE', 'NE') {
    Save-Strip @($dollWalk | ForEach-Object { Draw-Doll $dir $_ $dollColors[$col][0] $dollColors[$col][1] }) (Join-Path $enemyDir "doll_${col}_walk_$dir.png")
} }

# ---------------- boss: nightmare toy king 80x96 ----------------
function Draw-King($dir, $o) {
    $f = New-Frame 80 96; $g = $f.g
    $se = $dir -eq 'SE'; $b = [int]$o.bob; $l = [int]$o.leg
    if ($o.rot) { $g.TranslateTransform([single](40 - $o.rot * 0.63), 94); $g.RotateTransform([single]$o.rot); $g.TranslateTransform(-40, -94) }
    Poly $g '#8E1E2A' @(@(24, (38 + $b)), @(56, (38 + $b)), @(66, 92), @(14, 92))         # cape
    Rect $g '#3A2A2A' (28) (86 - [Math]::Max(0, $l)) 9 8; Rect $g '#3A2A2A' (43) (86 - [Math]::Max(0, -$l)) 9 8   # boots
    if ($se) {
        Poly $g '#5A2A8A' @(@(28, (42 + $b)), @(52, (42 + $b)), @(58, 88), @(22, 88))      # robe
        Rect $g '#F4F0E8' 22 85 36 4                                                         # ermine hem
        Rect $g '#F4F0E8' 37 (44 + $b) 6 42
        foreach ($k in 0..3) { Rect $g '#111111' 39 (50 + $b + $k * 9) 2 2 }
        foreach ($k in 0..3) { Rect $g '#D4A640' 31 (52 + $b + $k * 8) 3 3 }                # gold buttons
    }
    Ell $g '#D9A878' 26 (16 + $b) 28 28                                                     # wooden head
    Rect $g '#F4F0E8' 24 (38 + $b) 32 6                                                     # ermine collar
    if ($se) {
        Ell $g '#111111' 40 (26 + $b) 4 5; Ell $g '#111111' 47 (26 + $b) 4 5                 # eyes
        Rect $g '#E04848' 42 (25 + $b) 2 1; Rect $g '#E04848' 49 (25 + $b) 2 1              # red pupils glints
        Poly $g '#5A2A1A' @(@(36, (36 + $b)), @(52, (36 + $b)), @(49, (39 + $b)), @(39, (39 + $b)))   # frown mouth
        Rect $g '#E89080' 33 (32 + $b) 3 2; Rect $g '#E89080' 52 (32 + $b) 3 2
    } else {
        Line $g '#A87850' 40 (18 + $b) 40 (42 + $b)
    }
    # crown
    $cy = 4 + $b
    Rect $g '#D4A640' 26 ($cy + 10) 28 6
    foreach ($k in 0..4) { Poly $g '#D4A640' @(@((26 + $k * 6), ($cy + 10)), @((32 + $k * 6), ($cy + 10)), @((29 + $k * 6), $cy)) }
    Rect $g '#E04848' 38 ($cy + 11) 4 4; Rect $g '#4A8FE0' 30 ($cy + 12) 3 3; Rect $g '#5CC17A' 47 ($cy + 12) 3 3
    # scepter
    $sx = 60; $sy = 54 + $b - [int]$o.raise
    Rect $g '#C79A3A' $sx ($sy - 20) 3 30
    Ell $g '#E04848' ($sx - 3) ($sy - 28) 9 9
    Ell $g '#D9A878' ($sx - 3) ($sy) 8 7                                                     # hand
    if ($o.glow) { Ell $g '#FFE35A' ($sx - 3 - $o.glow) ($sy - 28 - $o.glow) (9 + 2 * $o.glow) (9 + 2 * $o.glow); Ell $g '#FFFFFF' ($sx) ($sy - 25) 3 3 }
    $g.ResetTransform()
    if ($o.parts) { foreach ($p in $o.parts) { Rect $g $p[2] $p[0] $p[1] 4 4 } }
    $g.Dispose(); Add-Outline $f.bmp
    if ($o.tint) { Tint $f.bmp $o.tint[0] $o.tint[1] }
    return $f.bmp
}
$kingWalk = @(@{leg = 2 }, @{leg = 0; bob = 1 }, @{leg = -2 }, @{leg = 0; bob = 1 })
foreach ($dir in 'SE', 'NE') { Save-Strip @($kingWalk | ForEach-Object { Draw-King $dir $_ }) (Join-Path $bossDir "boss_walk_$dir.png") }
Save-Strip @(@{raise = 0 }, @{raise = 8 }, @{raise = 14; glow = 3 }, @{raise = 14; glow = 6 } | ForEach-Object { Draw-King 'SE' $_ }) (Join-Path $bossDir 'boss_summon_SE.png')
$kingDead = @(
    @{tint = @('#FFFFFF', 0.7) },
    @{rot = -8 },
    @{rot = -20; parts = @(, @(62, 30, '#D4A640')) },
    @{rot = -40; parts = @(@(64, 40, '#D4A640'), @(10, 60, '#E04848')) },
    @{rot = -55; parts = @(@(66, 70, '#D4A640'), @(8, 76, '#E04848'), @(60, 84, '#B0B0B8')) },
    @{rot = -60; parts = @(@(66, 88, '#D4A640'), @(6, 88, '#E04848'), @(58, 90, '#B0B0B8'), @(20, 90, '#F4ECE0')) }
)
Save-Strip @($kingDead | ForEach-Object { Draw-King "SE" $_ }) (Join-Path $bossDir "boss_dead_SE.png")

# ---------------- caged child 48x64 (boss room decoration) ----------------
function Draw-Cage($o) {
    $f = New-Frame 48 64; $g = $f.g
    $b = [int]$o.bob
    Ell $g '#8A6A2A' 6 52 36 12                                                       # cage floor
    Rect $g '#A8D0F0' 17 (34 + $b) 14 18                                              # pajamas
    Rect $g '#FFFFFF' 17 (40 + $b) 14 2
    Ell $g '#F2C8A0' 16 (20 + $b) 16 15                                               # head
    Ell $g '#6A4A2A' 15 (18 + $b) 18 7                                                # hair
    Line $g '#111111' 20 (28 + $b) 22 (28 + $b); Line $g '#111111' 26 (28 + $b) 28 (28 + $b)   # sleeping eyes
    foreach ($x in 6, 13, 20, 27, 34, 41) { Rect $g '#D4A640' $x 10 2 48 }            # bars
    Rect $g '#D4A640' 5 56 39 3; Rect $g '#D4A640' 8 8 33 3
    Poly $g '#D4A640' @(@(8, 8), @(41, 8), @(24, 1))                                  # dome
    Rect $g '#D4A640' 23 0 2 2
    $g.Dispose(); Add-Outline $f.bmp
    return $f.bmp
}
Save-Strip @(@{bob = 0 }, @{bob = 1 } | ForEach-Object { Draw-Cage $_ }) (Join-Path $bossDir 'child_caged_idle.png')
