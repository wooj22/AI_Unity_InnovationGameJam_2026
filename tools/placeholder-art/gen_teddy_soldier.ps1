# 임시 리소스 생성기: 곰인형(플레이어) + 빨강 태엽 병정
# 규격: 노션 개발 기획서 문서 14 (아이소메트릭, SE/NE 2방향, 가로 스트립, 피벗 발밑 중앙)
# 실행: powershell -ExecutionPolicy Bypass -File tools/placeholder-art/gen_teddy_soldier.ps1
param([string]$Root = (Resolve-Path "$PSScriptRoot/../..").Path, [switch]$PlayerOnly, [switch]$Shooter)

Add-Type -AssemblyName System.Drawing
$ErrorActionPreference = 'Stop'

function C([string]$hex) { [System.Drawing.ColorTranslator]::FromHtml($hex) }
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

# 투명 픽셀 중 불투명 픽셀과 맞닿은 곳에 1px 외곽선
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
# 불투명 픽셀을 지정 색으로 섞기 (피격 번쩍임)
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

# ---------------- 곰인형 48x48 ----------------
# 전기톱: 손 위치(hx,hy)에서 angle(도, 화면 기준 y 아래가 +) 방향으로
function Draw-Saw($g, $hx, $hy, $angle, $length, $spin) {
    $a = $angle * [Math]::PI / 180
    $dx = [Math]::Cos($a); $dy = [Math]::Sin($a)
    $q = { param($s, $t) , @(($hx + $dx * $s - $dy * $t), ($hy + $dy * $s + $dx * $t)) }
    Poly $g '#332639' @((& $q 4 -4), (& $q $length -4), (& $q ($length + 2) -2), (& $q ($length + 2) 2), (& $q $length 4), (& $q 4 4))
    Poly $g '#B7A0BE' @((& $q 5 -3), (& $q $length -3), (& $q ($length + 1) 0), (& $q $length 3), (& $q 5 3))
    Poly $g '#FCE4E4' @((& $q 5 -2), (& $q ($length - 1) -2), (& $q $length 0), (& $q 5 1))
    for ($i = (7 + ($spin % 2)); $i -lt $length; $i += 3) {
        foreach ($side in -1, 1) {
            Poly $g '#A78BA7' @((& $q ($i - 1) ($side * 3)), (& $q $i ($side * 5)), (& $q ($i + 2) ($side * 3)))
            $p = & $q $i ($side * 4)
            Rect $g '#EFE1ED' $p[0] $p[1] 1 1
        }
    }
    Poly $g '#472840' @((& $q -4 -5), (& $q 3 -5), (& $q 6 -2), (& $q 5 4), (& $q -3 4), (& $q -5 1))
    Poly $g '#BF5B83' @((& $q -3 -4), (& $q 3 -4), (& $q 5 -2), (& $q 4 3), (& $q -3 3))
    Poly $g '#F19CB4' @((& $q -3 -3), (& $q 3 -3), (& $q 4 -2), (& $q 3 -1), (& $q -3 0))
    $m = & $q 1 0
    Line $g '#653555' ($m[0] - 1) ($m[1] - 1) ($m[0] + 1) ($m[1] + 1)
    Line $g '#653555' ($m[0] + 1) ($m[1] - 1) ($m[0] - 1) ($m[1] + 1)
    return (& $q ($length + 1) 0)
}

function Draw-TeddyEffect($g, $effect, $se) {
    switch ($effect) {
        'sweep' {
            $y = if ($se) { 34 } else { 22 }
            Poly $g '#A74679' @(@(3, ($y - 3)), @(12, ($y + 1)), @(26, ($y + 4)), @(40, $y), @(47, ($y - 4)), @(44, ($y + 3)), @(34, ($y + 7)), @(19, ($y + 7)), @(8, ($y + 2)))
            Poly $g '#FFBEAE' @(@(6, ($y - 1)), @(16, ($y + 3)), @(29, ($y + 5)), @(43, $y), @(46, ($y - 2)), @(43, ($y + 3)), @(32, ($y + 6)), @(20, ($y + 6)))
        }
        'backsweep' {
            $y = if ($se) { 21 } else { 15 }
            Poly $g '#7655AC' @(@(46, ($y + 11)), @(37, ($y + 3)), @(27, $y), @(15, ($y - 1)), @(5, ($y + 3)), @(11, ($y - 3)), @(25, ($y - 4)), @(39, $y))
            Poly $g '#DDB1F6' @(@(44, ($y + 8)), @(33, ($y + 2)), @(23, ($y - 1)), @(11, $y), @(7, ($y + 2)), @(13, ($y - 2)), @(25, ($y - 3)), @(38, ($y + 1)))
        }
        'slam' {
            Poly $g '#A74679' @(@(17, 4), @(27, 6), @(37, 15), @(41, 28), @(39, 40), @(33, 45), @(35, 32), @(34, 19), @(29, 10))
            Poly $g '#FFBEAE' @(@(22, 5), @(31, 9), @(37, 17), @(39, 27), @(38, 37), @(35, 42), @(36, 28), @(35, 19), @(29, 11))
        }
        'dust' {
            Poly $g '#FFBEAE' @(@(16, 45), @(21, 42), @(31, 40), @(43, 43), @(47, 46), @(37, 44), @(27, 43))
            Line $g '#FFF4DF' 40 39 46 36
            Ell $g '#F5DCE3' 35 34 4 3
            Ell $g '#E1BBF6' 43 31 3 2
            Rect $g '#DDB1F6' 17 41 2 1
        }
        'dash' {
            Line $g '#CBA3DD' 5 29 15 28
            Line $g '#FFBEAE' 2 34 13 33
            Line $g '#CBA3DD' 7 38 16 37
        }
    }
}

function Draw-Teddy($dir, $pose) {
    $f = New-Frame 48 48; $g = $f.g
    $se = $dir -eq 'SE'
    Draw-TeddyEffect $g $pose.effect $se
    if ($pose.fall) {
        $g.TranslateTransform(25, 46)
        $g.RotateTransform([single]$pose.fall)
        $g.ScaleTransform(0.8, 0.67)
        $g.TranslateTransform(-23, -46)
    }

    $ink = '#2C2037'; $plum = '#694365'; $rose = '#C7789B'; $pink = '#E8A9BF'
    $mauve = '#A997C9'; $lilac = '#C8B5DD'; $cream = '#F8DEDC'
    $x = 22 + [int]$pose.lean; $b = [int]$pose.bob; $stride = [int]$pose.stride
    $hx = 26 + [int]$pose.hand; $hy = 27 + $b + [int]$pose.raise
    $angle = if ($null -ne $pose.angle) { $pose.angle } else { 32 }
    $length = if ($pose.length) { $pose.length } else { 18 }
    if (-not $se) { $hy -= 3; $angle = if ($null -ne $pose.neAngle) { $pose.neAngle } else { $angle - 55 } }
    if (-not $Shooter -and -not $se -and -not $pose.noSaw) { $tip = Draw-Saw $g $hx $hy $angle $length $pose.spin }

    # Foot placement, contrasting fabric patches, and exposed stuffing.
    Ell $g $plum (15 - $stride) (35 + $b) 9 (12 - $b - [Math]::Max(0, $stride))
    Ell $g $mauve (23 + $stride) (35 + $b) 9 (12 - $b - [Math]::Max(0, -$stride))
    Ell $g $pink (15 - $stride) (43 - [Math]::Max(0, $stride)) 8 4
    Ell $g $cream (24 + $stride) (43 - [Math]::Max(0, -$stride)) 7 4
    Ell $g $plum ($x - 8) (23 + $b) 17 19
    Ell $g $rose ($x - 6) (23 + $b) 13 17
    Ell $g $lilac ($x - 10) (24 + $b) 6 12
    Ell $g $cream ($x - 10) (31 + $b) 4 5
    Rect $g $plum ($x + 1) (29 + $b) 6 6
    Rect $g $mauve ($x + 2) (30 + $b) 4 4
    if (-not $se) { Ell $g $pink ($x - 3) (36 + $b) 7 5 }
    foreach ($s in 28, 32, 36) { Line $g $cream ($x - 3) ($s + $b) ($x - 2) ($s + $b + 1) }

    Ell $g $plum ($x - 11) (7 + $b) 9 9
    Ell $g $plum ($x + 3) (5 + $b) 9 9
    Ell $g $pink ($x - 9) (8 + $b) 5 5
    Ell $g $cream ($x + 5) (6 + $b) 5 5
    Ell $g $plum ($x - 10) (9 + $b) 23 17
    Ell $g $rose ($x - 9) (9 + $b) 21 15
    Ell $g $lilac ($x - 5) (9 + $b) 17 14
    Line $g $plum $x (10 + $b) $x (21 + $b)
    foreach ($s in 11, 14, 17) { Line $g $cream ($x - 1) ($s + $b) ($x + 1) ($s + $b + 1) }
    if ($se) {
        Ell $g '#653251' ($x - 7) (14 + $b) 7 7
        Ell $g '#D96894' ($x - 6) (15 + $b) 5 5
        Line $g $ink ($x - 5) (16 + $b) ($x - 3) (18 + $b)
        Line $g $ink ($x - 3) (16 + $b) ($x - 5) (18 + $b)
        Poly $g $ink @(@(($x + 2), (17 + $b)), @(($x + 10), (13 + $b)), @(($x + 9), (18 + $b)), @(($x + 5), (20 + $b)))
        Poly $g $cream @(@(($x + 4), (17 + $b)), @(($x + 9), (14 + $b)), @(($x + 8), (18 + $b)), @(($x + 5), (19 + $b)))
        Ell $g $cream ($x + 1) (19 + $b) 7 5
        Rect $g $ink ($x + 4) (19 + $b) 2 2
    }

    if (-not $pose.noSaw) {
        $arm = New-Object System.Drawing.Pen (C $plum), 5
        $g.DrawLine($arm, [single]($x + 4), [single](28 + $b), [single]($hx - 2), [single]$hy)
        $arm.Dispose()
        if ($se -and -not $Shooter) { $tip = Draw-Saw $g $hx $hy $angle $length $pose.spin }
        Ell $g $cream ($hx - 5) ($hy - 2) 4 4
    }
    $g.ResetTransform()

    if ($pose.glow -and $tip) {
        $tx = [Math]::Max(4, [Math]::Min(43, [int]$tip[0]))
        $ty = [Math]::Max(4, [Math]::Min(43, [int]$tip[1]))
        $r = [int]$pose.glow
        Line $g '#F4A4D8' ($tx - $r) $ty ($tx + $r) $ty
        Line $g '#F4A4D8' $tx ($ty - $r) $tx ($ty + $r)
        Rect $g '#FFF4DF' $tx $ty 1 1
        if ($pose.spin) {
            Line $g '#FFD4A3' ($tx - 2) ($ty + 3) ($tx - 6) ($ty + 5)
            Line $g '#FFF4DF' ($tx - 2) ($ty - 2) ($tx - 5) ($ty - 4)
            Rect $g '#F8DEE9' ($tx - 3) ($ty + 5) 2 2
            Rect $g '#D676AE' ($tx - 6) ($ty - 5) 2 1
        }
    }
    if ($pose.fluff -and -not $Shooter) { Ell $g $cream 29 34 4 3; Ell $g $pink 35 37 3 2; Rect $g $cream 40 41 2 1 }
    $g.Dispose()
    Add-Outline $f.bmp
    if ($pose.flash) { Tint $f.bmp '#FFE6EE' 0.45 }
    return $f.bmp
}

$teddyAnims = [ordered]@{
    idle   = @(@{}, @{bob = -1}, @{bob = -1; angle = 29}, @{angle = 34})
    walk   = @(@{stride = -2}, @{stride = -1; bob = -1}, @{bob = -2}, @{stride = 2}, @{stride = 1; bob = -1}, @{bob = -2; angle = 32})
    run    = @(@{stride = -3; lean = 2; angle = 15}, @{stride = -2; bob = -2; lean = 3; angle = 5}, @{bob = -3; lean = 2; angle = 2}, @{stride = 3; lean = 2; angle = 15}, @{stride = 2; bob = -2; lean = 3; angle = 5}, @{bob = -3; lean = 2; angle = 3})
    dash   = @(@{stride = -2; lean = 4; bob = 3; angle = 18; effect = 'dash'}, @{stride = 3; lean = 5; bob = 4; hand = 3; angle = 14; effect = 'dash'}, @{lean = 3; bob = 2; angle = 21})
    slash1 = @(@{lean = -3; hand = -5; raise = -3; angle = 172}, @{lean = 3; hand = 1; raise = 1; angle = 25; length = 19; effect = 'sweep'}, @{lean = 2; hand = 1; angle = 53}, @{angle = 48})
    slash2 = @(@{lean = 2; hand = 1; angle = 55}, @{lean = -1; raise = -5; angle = -13; neAngle = -38; length = 19; effect = 'backsweep'}, @{lean = -3; hand = -4; raise = -4; angle = 168}, @{angle = 25})
    slash3 = @(@{lean = -2; raise = -3; angle = -88; neAngle = -110}, @{lean = -3; bob = -2; hand = -2; raise = -3; angle = -112; neAngle = -126}, @{lean = 3; bob = 4; hand = 3; raise = -2; angle = 49; neAngle = 29; effect = 'slam'}, @{lean = 3; bob = 4; hand = 2; raise = -2; angle = 46; neAngle = 23; effect = 'dust'}, @{lean = 1; bob = 2; angle = 43})
    charge = @(@{lean = -2; bob = 2; hand = -3; angle = 22}, @{lean = -3; bob = 3; hand = -4; angle = 18; glow = 1}, @{lean = -3; bob = 3; hand = -3; angle = 18; glow = 2})
    wing   = @(@{lean = 4; bob = 2; hand = 2; angle = 28; neAngle = -28; length = 19; glow = 3; spin = 1}, @{lean = 5; bob = 2; hand = 2; angle = 24; neAngle = -24; length = 19; glow = 4; spin = 2}, @{lean = 3; bob = 2; hand = 2; angle = 30; neAngle = -30; length = 19; glow = 3; spin = 1}, @{lean = 1; bob = 2; hand = 1; angle = 25; glow = 1})
    hurt   = @(@{lean = -4; bob = -1; angle = -19; flash = 1}, @{lean = -3; bob = 2; angle = 57})
}

$playerDir = Join-Path $Root 'Assets/_Project/05.Art/Player'
foreach ($dir in 'SE', 'NE') {
    foreach ($name in $teddyAnims.Keys) {
        if ($Shooter -and $name -in 'slash1', 'slash2', 'slash3', 'charge', 'wing') { continue }
        $frames = @($teddyAnims[$name] | ForEach-Object { Draw-Teddy $dir $_ })
        Save-Strip $frames (Join-Path $playerDir "teddy_$($name)_$dir.png")
    }
}
$dead = @(
    @{lean = -3; flash = 1; angle = 64},
    @{fall = -20; angle = 75},
    @{fall = -42; bob = 3; noSaw = 1},
    @{fall = -60; bob = 5; noSaw = 1; fluff = 1},
    @{fall = -64; bob = 7; noSaw = 1; fluff = 1}
)
Save-Strip @($dead | ForEach-Object { Draw-Teddy 'SE' $_ }) (Join-Path $playerDir 'teddy_dead_SE.png')
if ($PlayerOnly) { return }

# ---------------- Soldier 32x32 ----------------
function Draw-Soldier($dir, $o, $main, $dark, $battery) {
    $f = New-Frame 32 32; $g = $f.g
    $se = $dir -eq 'SE'; $b = [int]$o.bob; $l = [int]$o.leg
    $key = { Rect $g '#E0B030' 15 (17 + $b) 2 4; Rect $g '#E0B030' 12 (15 + $b) 3 3; Rect $g '#E0B030' 17 (15 + $b) 3 3 }
    if ($battery) { $key = { Rect $g "#3FA34D" 13 (14 + $b) 6 8; Rect $g "#C87533" 13 (14 + $b) 6 2; Rect $g "#E0E0E0" 15 (12 + $b) 2 2 } }
    if ($se -and $battery) { Rect $g "#3FA34D" 5 (14 + $b) 5 8; Rect $g "#C87533" 5 (14 + $b) 5 2 } elseif ($se) { Rect $g "#E0B030" 6 (17 + $b) 4 2; Rect $g "#E0B030" 4 (15 + $b) 3 6 }   # 태엽 열쇠(등 뒤)
    Rect $g '#2B3A67' 12 (24 - [Math]::Max(0, $l)) 3 6         # 다리
    Rect $g '#2B3A67' 17 (24 - [Math]::Max(0, -$l)) 3 6
    Rect $g '#1A1A1A' 11 (29 - [Math]::Max(0, $l)) 4 2         # 신발
    Rect $g '#1A1A1A' 17 (29 - [Math]::Max(0, -$l)) 4 2
    Rect $g $main 10 (14 + $b) 12 11                            # 몸통
    Rect $g $dark 8 (15 + $b + $l) 2 7                          # 팔
    Rect $g $dark 22 (15 + $b - $l) 2 7
    Rect $g '#E0B030' 10 (21 + $b) 12 1                         # 벨트
    if ($se) { Rect $g '#E0B030' 17 (16 + $b) 1 1; Rect $g '#E0B030' 17 (18 + $b) 1 1 }
    Ell $g '#F2C8A0' 11 (7 + $b) 10 8                           # 얼굴
    Rect $g '#1A1A1A' 11 (1 + $b) 10 7                          # 모자
    Rect $g $main 11 (6 + $b) 10 1
    if ($se) {
        Rect $g '#E0B030' 16 (3 + $b) 2 2                       # 모자 휘장
        Rect $g '#111111' 16 (10 + $b) 1 2; Rect $g '#111111' 19 (10 + $b) 1 2
        Rect $g '#E06A6A' 18 (12 + $b) 2 1
    } else { & $key }
    $g.Dispose(); Add-Outline $f.bmp
    return $f.bmp
}
$soldierWalk = @(@{leg = 1 }, @{leg = 0; bob = 1 }, @{leg = -1 }, @{leg = 0; bob = 1 })
$enemyDir = Join-Path $Root 'Assets/_Project/05.Art/Enemies'
foreach ($dir in 'SE', 'NE') {
    Save-Strip @($soldierWalk | ForEach-Object { Draw-Soldier $dir $_ '#D23C2C' '#9E2A20' }) (Join-Path $enemyDir "soldier_red_walk_$dir.png")
    Save-Strip @($soldierWalk | ForEach-Object { Draw-Soldier $dir $_ "#3D6FC4" "#2C5296" 1 }) (Join-Path $enemyDir "soldier_blue_walk_$dir.png")
}
