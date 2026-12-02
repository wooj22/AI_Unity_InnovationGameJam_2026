# 임시 리소스 생성기: 곰인형(플레이어) + 빨강 태엽 병정
# 규격: 노션 개발 기획서 문서 14 (아이소메트릭, SE/NE 2방향, 가로 스트립, 피벗 발밑 중앙)
# 실행: powershell -ExecutionPolicy Bypass -File tools/placeholder-art/gen_teddy_soldier.ps1
param([string]$Root = (Resolve-Path "$PSScriptRoot/../..").Path)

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
function Draw-Saw($g, $hx, $hy, $angle, $len) {
    $a = $angle * [Math]::PI / 180; $dx = [Math]::Cos($a); $dy = [Math]::Sin($a); $px = -$dy; $py = $dx
    $q = { param($s, $t) , @(($hx + $dx * $s + $px * $t), ($hy + $dy * $s + $py * $t)) }
    Poly $g '#C0C4C8' @((& $q 5 -1.5), (& $q (5 + $len) -1.5), (& $q (6 + $len) 0), (& $q (5 + $len) 1.5), (& $q 5 1.5))    # 날
    Line $g '#E87722' ($hx + $dx * 5 + $px * 2) ($hy + $dy * 5 + $py * 2) ($hx + $dx * (5 + $len) + $px * 2) ($hy + $dy * (5 + $len) + $py * 2)   # 체인
    Poly $g '#D23C2C' @((& $q -2 -3), (& $q 6 -3), (& $q 6 3), (& $q -2 3))   # 몸통(빨강 모터)
    Rect $g '#3A3A3A' ($hx - 1) ($hy - 1) 2 2
    return @(($hx + $dx * ($len + 7)), ($hy + $dy * ($len + 7)))
}
function Spark($g, $x, $y, $r) {
    Poly $g '#FFE35A' @(@($x, ($y - $r)), @(($x + $r / 3), ($y - $r / 3)), @(($x + $r), $y), @(($x + $r / 3), ($y + $r / 3)), @($x, ($y + $r)), @(($x - $r / 3), ($y + $r / 3)), @(($x - $r), $y), @(($x - $r / 3), ($y - $r / 3)))
    Rect $g '#FFFFFF' ($x - 1) ($y - 1) 2 2
}

# o: bob, leg(-1..1), lean, sawRel, sawLen, handDx, glow, spark, speed, rot
function Draw-Teddy($dir, $o) {
    $f = New-Frame 48 48; $g = $f.g
    $se = $dir -eq 'SE'
    $base = if ($se) { 26.57 } else { -26.57 }
    if ($o.rot) { $g.TranslateTransform(24, 46); $g.RotateTransform([single]$o.rot); $g.TranslateTransform(-24, -46) }
    $b = [int]$o.bob; $l = [int]$o.leg; $ln = [int]$o.lean
    $hx = 30 + $ln + [int]$o.handDx; $hy = if ($se) { 33 + $b } else { 29 + $b }
    $sawAng = $base + [double]$o.sawRel; $sawLen = if ($o.sawLen) { $o.sawLen } else { 8 }
    if (-not $se -and -not $o.noSaw) { $tip = Draw-Saw $g $hx $hy $sawAng $sawLen }   # NE: 톱이 몸 뒤쪽

    if ($o.speed) { foreach ($k in 0..2) { Line $g '#E8E0D0' (4 + $k) (24 + $k * 6) (11 + $k) (24 + $k * 6) } }
    Ell $g '#5C3A1E' (17) (42 - [Math]::Max(0, $l)) 7 4          # 발
    Ell $g '#5C3A1E' (25) (42 - [Math]::Max(0, -$l)) 7 4
    Ell $g '#8B5A2B' (14 + $ln / 2) (26 + $b) 20 18             # 몸
    if ($se) { Ell $g '#C89A64' (20 + $ln / 2) (31 + $b) 10 9 } # 배
    else { Ell $g '#C89A64' (22 + $ln / 2) (39 + $b) 4 4 }      # 꼬리
    Ell $g '#8B5A2B' (13 + $ln) (8 + $b) 8 8                     # 귀
    Ell $g '#8B5A2B' (27 + $ln) (8 + $b) 8 8
    if ($se) { Ell $g '#E3A0A0' (15 + $ln) (10 + $b) 4 4; Ell $g '#E3A0A0' (29 + $ln) (10 + $b) 4 4 }
    Ell $g '#8B5A2B' (13 + $ln) (10 + $b) 22 19                  # 머리
    if ($se) {
        Ell $g '#C89A64' (24 + $ln) (20 + $b) 9 6                # 주둥이
        Rect $g '#111111' (28 + $ln) (20 + $b) 2 2               # 코
        Rect $g '#111111' (23 + $ln) (16 + $b) 2 2               # 단추 눈
        Rect $g '#111111' (30 + $ln) (16 + $b) 2 2
        Line $g '#5C3A1E' (17 + $ln) (24 + $b) (19 + $ln) (22 + $b) # 꿰맨 자국
    } else {
        Line $g '#5C3A1E' (24 + $ln) (12 + $b) (24 + $ln) (26 + $b) # 등 솔기
    }
    if ($se -and -not $o.noSaw) { $tip = Draw-Saw $g $hx $hy $sawAng $sawLen }
    Ell $g '#8B5A2B' ($hx - 3) ($hy - 3) 6 6                     # 앞발(손)
    $g.ResetTransform()
    if ($o.glow -and $tip) { Ell $g '#FFE35A' ($tip[0] - $o.glow) ($tip[1] - $o.glow) ($o.glow * 2) ($o.glow * 2); Rect $g '#FFFFFF' ($tip[0] - 1) ($tip[1] - 1) 2 2 }
    if ($o.spark -and $tip) { Spark $g $tip[0] $tip[1] $o.spark }
    if ($o.fluff) { foreach ($p in $o.fluff) { Ell $g '#F4F1EA' $p[0] $p[1] $p[2] $p[2] } }
    $g.Dispose()
    Add-Outline $f.bmp
    if ($o.tint) { Tint $f.bmp $o.tint[0] $o.tint[1] }
    return $f.bmp
}

$teddyAnims = [ordered]@{
    idle   = @(@{bob = 0 }, @{bob = 0 }, @{bob = 1 }, @{bob = 1 })
    walk   = @(@{leg = 1; bob = 0 }, @{leg = 1; bob = 1 }, @{leg = 0; bob = 0 }, @{leg = -1; bob = 0 }, @{leg = -1; bob = 1 }, @{leg = 0; bob = 0 })
    run    = @(@{leg = 2; bob = 0; lean = 2 }, @{leg = 2; bob = 2; lean = 2 }, @{leg = 0; bob = 0; lean = 2 }, @{leg = -2; bob = 0; lean = 2 }, @{leg = -2; bob = 2; lean = 2 }, @{leg = 0; bob = 0; lean = 2 })
    dash   = @(@{lean = 3; speed = 1 }, @{lean = 4; speed = 1; bob = 1 }, @{lean = 2 })
    slash1 = @(@{sawRel = -70 }, @{sawRel = -20; handDx = 1 }, @{sawRel = 30; handDx = 2; spark = 3 }, @{sawRel = 60; handDx = 1 })
    slash2 = @(@{sawRel = 60 }, @{sawRel = 20; handDx = 1 }, @{sawRel = -30; handDx = 2; spark = 3 }, @{sawRel = -70; handDx = 1 })
    slash3 = @(@{sawRel = -100; bob = -1 }, @{sawRel = -80; bob = -2 }, @{sawRel = 0; handDx = 2; spark = 4 }, @{sawRel = 40; handDx = 2; bob = 1; spark = 6 }, @{sawRel = 40; handDx = 1; bob = 1 })
    charge = @(@{handDx = -3; sawRel = 10 }, @{handDx = -4; sawRel = 10; glow = 2 }, @{handDx = -4; sawRel = 10; glow = 3; bob = 1 })
    wing   = @(@{handDx = 2; sawLen = 9 }, @{handDx = 4; sawLen = 9; spark = 4 }, @{handDx = 4; sawLen = 9; spark = 6 }, @{handDx = 3; sawLen = 9; spark = 2 })
    hurt   = @(@{lean = -2; tint = @('#FFFFFF', 0.7) }, @{lean = -2; tint = @('#FF4040', 0.4) })
}
$playerDir = Join-Path $Root 'Assets/_Project/05.Art/Player'
foreach ($dir in 'SE', 'NE') {
    foreach ($name in $teddyAnims.Keys) {
        $frames = @($teddyAnims[$name] | ForEach-Object { Draw-Teddy $dir $_ })
        Save-Strip $frames (Join-Path $playerDir "teddy_${name}_$dir.png")
    }
}
$dead = @(
    @{lean = -2; tint = @('#FFFFFF', 0.6) },
    @{rot = -25; noSaw = 1 },
    @{rot = -60; noSaw = 1; fluff = @(, @(30, 20, 4)) },
    @{rot = -90; noSaw = 1; fluff = @(@(30, 26, 5), @(36, 32, 4)) },
    @{rot = -90; noSaw = 1; fluff = @(@(29, 34, 5), @(35, 38, 4), @(40, 36, 3)) }
)
Save-Strip @($dead | ForEach-Object { Draw-Teddy 'SE' $_ }) (Join-Path $playerDir 'teddy_dead_SE.png')

# ---------------- 태엽 병정 32x32 ----------------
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
