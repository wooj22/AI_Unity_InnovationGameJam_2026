# Placeholder audio generator (Notion dev doc 12). Synthesized 16-bit mono WAV, 22050 Hz.
# BGM is written as .wav (no ogg encoder on this PC); file name = id as in doc 12.
# Run: powershell -ExecutionPolicy Bypass -File tools/placeholder-art/gen_audio.ps1 [-AudioRoot <dir>]
param([string]$Root = (Resolve-Path "$PSScriptRoot/../..").Path, [string]$AudioRoot = '')
$ErrorActionPreference = 'Stop'
if (-not $AudioRoot) { $AudioRoot = Join-Path $Root 'Assets/_Project/08.Audio' }
New-Item -ItemType Directory -Force (Join-Path $AudioRoot 'BGM'), (Join-Path $AudioRoot 'SFX') | Out-Null

Add-Type -Language CSharp -TypeDefinition @'
using System;
using System.IO;
public class Synth {
    public const int Rate = 22050;
    public float[] Buf;
    Random rng = new Random(7);
    public Synth(double seconds) { Buf = new float[(int)(seconds * Rate)]; }
    public static double Hz(int midi) { return 440.0 * Math.Pow(2, (midi - 69) / 12.0); }
    // wave: 0 sine, 1 square, 2 saw, 3 triangle, 4 noise
    public void Tone(double start, double dur, double f0, double f1, int wave, double vol, double attack, double release, double vibHz = 0, double vibDepth = 0) {
        int s0 = (int)(start * Rate), n = (int)(dur * Rate);
        double phase = 0, lp = 0;
        for (int i = 0; i < n && s0 + i < Buf.Length; i++) {
            double t = (double)i / Rate, k = (double)i / n;
            double f = f0 + (f1 - f0) * k;
            if (vibHz > 0) f *= 1 + vibDepth * Math.Sin(2 * Math.PI * vibHz * t);
            phase += f / Rate; phase -= Math.Floor(phase);
            double v;
            switch (wave) {
                case 0: v = Math.Sin(2 * Math.PI * phase); break;
                case 1: v = phase < 0.5 ? 1 : -1; break;
                case 2: v = 2 * phase - 1; break;
                case 3: v = 1 - 4 * Math.Abs(phase - 0.5); break;
                default:
                    double a = Math.Min(1.0, f / 4000.0);   // f controls noise brightness
                    lp += a * ((rng.NextDouble() * 2 - 1) - lp); v = lp * 1.8; break;
            }
            double env = 1;
            if (t < attack) env = t / attack;
            double rem = dur - t;
            if (rem < release) env *= Math.Max(0, rem / release);
            Buf[s0 + i] += (float)(v * vol * env);
        }
    }
    // percussive bell (music box): sine + octave, exponential decay
    public void Bell(double start, int midi, double vol, double decay) {
        double f = Hz(midi); int s0 = (int)(start * Rate), n = (int)(decay * 4 * Rate);
        for (int i = 0; i < n && s0 + i < Buf.Length; i++) {
            double t = (double)i / Rate, e = Math.Exp(-t / decay);
            Buf[s0 + i] += (float)(vol * e * (Math.Sin(2 * Math.PI * f * t) + 0.35 * Math.Sin(2 * Math.PI * f * 2.01 * t)));
        }
    }
    public void Clicks(double start, double dur, double perSec, double vol) {
        for (double t = start; t < start + dur; t += 1.0 / perSec) Tone(t, 0.012, 3000, 2000, 4, vol, 0.001, 0.008);
    }
    public void Save(string path, bool loop) {
        float peak = 0.0001f; foreach (var v in Buf) peak = Math.Max(peak, Math.Abs(v));
        float g = 0.89f / peak;
        int fade = loop ? 0 : Math.Min(Buf.Length / 10, Rate / 50);
        using (var w = new BinaryWriter(File.Create(path))) {
            int bytes = Buf.Length * 2;
            w.Write(new char[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
            w.Write(new char[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write(new char[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
            for (int i = 0; i < Buf.Length; i++) {
                float v = Buf[i] * g;
                if (fade > 0 && i > Buf.Length - fade) v *= (float)(Buf.Length - i) / fade;
                w.Write((short)(Math.Max(-1f, Math.Min(1f, v)) * 32000));
            }
        }
    }
}
'@

function Sfx($name, $dur, [scriptblock]$body, [switch]$loop) {
    $s = New-Object Synth $dur; & $body $s
    $p = Join-Path $AudioRoot "SFX/$name.wav"; $s.Save($p, [bool]$loop); Write-Host "saved $name"
}
function Bgm($name, $dur, [scriptblock]$body) {
    $s = New-Object Synth $dur; & $body $s
    $p = Join-Path $AudioRoot "BGM/$name.wav"; $s.Save($p, $true); Write-Host "saved $name"
}

# ---------------- SFX ----------------
Sfx 'sfx_slash_1' 0.3  { param($s) $s.Tone(0, 0.28, 140, 190, 2, 0.5, 0.01, 0.12, 30, 0.08); $s.Tone(0, 0.25, 1500, 3500, 4, 0.5, 0.02, 0.15) }
Sfx 'sfx_slash_2' 0.3  { param($s) $s.Tone(0, 0.28, 160, 120, 2, 0.5, 0.01, 0.12, 30, 0.08); $s.Tone(0, 0.25, 3500, 1500, 4, 0.5, 0.02, 0.15) }
Sfx 'sfx_slash_3' 0.45 { param($s) $s.Tone(0, 0.4, 110, 60, 2, 0.6, 0.01, 0.2, 25, 0.1); $s.Tone(0.12, 0.3, 600, 200, 4, 0.8, 0.005, 0.25); $s.Tone(0.12, 0.25, 90, 40, 0, 0.8, 0.005, 0.2) }
Sfx 'sfx_hit'     0.18 { param($s) $s.Tone(0, 0.15, 2500, 900, 4, 0.8, 0.002, 0.1); $s.Tone(0, 0.12, 160, 60, 0, 0.6, 0.002, 0.08) }
Sfx 'sfx_wing'    0.28 { param($s) $s.Tone(0, 0.26, 260, 420, 2, 0.6, 0.005, 0.1, 45, 0.06); $s.Tone(0, 0.26, 130, 210, 1, 0.3, 0.005, 0.1) }
Sfx 'sfx_charge'  1.0  { param($s) $s.Tone(0, 1.0, 90, 90, 2, 0.5, 0, 0, 12, 0.15); $s.Tone(0, 1.0, 45, 45, 1, 0.2, 0, 0) } -loop
Sfx 'sfx_charge_done' 0.12 { param($s) $s.Tone(0, 0.03, 4000, 3000, 4, 0.8, 0.001, 0.02); $s.Tone(0.03, 0.07, 1200, 1200, 1, 0.4, 0.001, 0.05) }
Sfx 'sfx_enemy_die_clockwork' 0.5 { param($s) $s.Clicks(0, 0.25, 40, 0.5); foreach ($f in 1800, 2420, 3150) { $s.Tone(0.05, 0.4, $f, $f * 0.97, 0, 0.25, 0.002, 0.38) } }
Sfx 'sfx_enemy_die_box' 0.45 { param($s) $s.Tone(0, 0.3, 300, 650, 0, 0.6, 0.005, 0.1, 18, 0.12); $s.Tone(0.12, 0.3, 3000, 1200, 4, 0.6, 0.01, 0.25) }
Sfx 'sfx_enemy_die_porcelain' 0.6 { param($s) foreach ($f in 2600, 3300, 4100, 5200) { $s.Tone(([double]($f % 7) / 100), 0.5, $f, $f, 0, 0.2, 0.001, 0.48) }; $s.Tone(0, 0.08, 4000, 3000, 4, 0.7, 0.001, 0.06) }
Sfx 'sfx_player_hurt' 0.2 { param($s) $s.Tone(0, 0.18, 900, 300, 4, 0.9, 0.003, 0.14); $s.Tone(0, 0.1, 220, 120, 0, 0.4, 0.003, 0.08) }
Sfx 'sfx_dash' 0.22 { param($s) $s.Tone(0, 0.2, 800, 2500, 4, 0.8, 0.03, 0.12) }
Sfx 'sfx_box_pop' 0.35 { param($s) $s.Tone(0, 0.33, 200, 700, 0, 0.7, 0.003, 0.12, 22, 0.15) }
Sfx 'sfx_battery_pickup' 0.35 { param($s) $s.Bell(0, 81, 0.5, 0.08); $s.Bell(0.08, 88, 0.5, 0.1); $s.Clicks(0.05, 0.2, 60, 0.15) }
Sfx 'sfx_battery_empty' 0.1 { param($s) $s.Tone(0, 0.07, 200, 180, 1, 0.5, 0.002, 0.03) }
Sfx 'sfx_door_open' 0.9 { param($s) $s.Tone(0, 0.55, 70, 55, 2, 0.5, 0.05, 0.2, 7, 0.2); $s.Tone(0, 0.5, 400, 300, 4, 0.3, 0.05, 0.2); $s.Bell(0.5, 84, 0.6, 0.15) }
Sfx 'sfx_enemy_spawn' 0.15 { param($s) $s.Tone(0, 0.13, 420, 820, 0, 0.7, 0.003, 0.08) }
Sfx 'sfx_boss_summon' 0.9 { param($s) $s.Clicks(0, 0.8, 22, 0.6); $s.Tone(0, 0.85, 60, 90, 2, 0.25, 0.05, 0.1) }
Sfx 'sfx_boss_die' 1.6 { param($s) $s.Tone(0, 1.5, 1200, 200, 4, 1.0, 0.005, 1.2); $s.Tone(0, 1.2, 120, 30, 0, 0.8, 0.005, 1.0); $s.Tone(0.3, 0.6, 800, 300, 4, 0.6, 0.005, 0.5) }
Sfx 'sfx_player_die' 0.9 { param($s) $s.Tone(0, 0.85, 440, 110, 3, 0.6, 0.01, 0.3, 6, 0.03) }
Sfx 'sfx_gameover' 2.2 { param($s) $i = 0; foreach ($m in 69, 65, 62, 57) { $s.Bell($i * 0.4, $m, 0.5, 0.35); $i++ } }
Sfx 'sfx_ui_click' 0.05 { param($s) $s.Tone(0, 0.035, 1500, 1300, 0, 0.6, 0.001, 0.02) }

# ---------------- BGM (short loops) ----------------
function Melody($s, $bpm, $notes, $vol, $kind, $start) {
    $beat = 60.0 / $bpm; $t = $start
    foreach ($n in $notes) {
        $m = $n[0]; $len = $n[1] * $beat
        if ($m -gt 0) {
            if ($kind -eq 'bell') { $s.Bell($t, $m, $vol, [Math]::Min(0.6, $len)) }
            else { $s.Tone($t, $len * 0.9, [Synth]::Hz($m), [Synth]::Hz($m), $kind, $vol, 0.005, 0.03) }
        }
        $t += $len
    }
}
function Drums($s, $bpm, $bars, $kickEvery, $vol) {
    $beat = 60.0 / $bpm
    for ($b = 0; $b -lt $bars * 4; $b++) {
        $t = $b * $beat
        if ($b % $kickEvery -eq 0) { $s.Tone($t, 0.12, 120, 45, 0, $vol, 0.002, 0.1) }
        $s.Tone($t + $beat / 2, 0.04, 6000, 6000, 4, $vol * 0.3, 0.001, 0.03)
    }
}
# title: slow eerie music box, A minor, 80 bpm, 8 bars (24 s)
Bgm 'bgm_title' 24 { param($s)
    $mel = @(@(76,1),@(72,1),@(69,1),@(72,1), @(76,1),@(77,1),@(76,2), @(74,1),@(71,1),@(68,1),@(71,1), @(74,1),@(76,1),@(74,2),
             @(72,1),@(69,1),@(65,1),@(69,1), @(72,1),@(74,1),@(72,2), @(71,1),@(68,1),@(64,1),@(68,1), @(69,4))
    Melody $s 80 $mel 0.5 'bell' 0
    Melody $s 80 @(@(45,4),@(44,4),@(41,4),@(40,4),@(41,4),@(41,4),@(40,4),@(45,4)) 0.25 3 0
}
# stage: grotesque toy march, 120 bpm, 8 bars (16 s)
Bgm 'bgm_stage' 16 { param($s)
    $mel = @(@(72,0.5),@(72,0.5),@(79,1),@(78,0.5),@(79,0.5),@(75,1), @(72,0.5),@(74,0.5),@(75,0.5),@(74,0.5),@(72,2),
             @(67,0.5),@(67,0.5),@(72,1),@(71,0.5),@(72,0.5),@(74,1), @(75,0.5),@(74,0.5),@(72,0.5),@(71,0.5),@(72,2))
    Melody $s 120 ($mel + $mel) 0.25 1 0
    $bass = @(); for ($i = 0; $i -lt 8; $i++) { $r = @(48, 48, 43, 48, 44, 44, 43, 48)[$i]; $bass += ,@($r, 1); $bass += ,@(($r + 7), 1); $bass += ,@($r, 1); $bass += ,@(($r + 7), 1) }
    Melody $s 120 $bass 0.3 3 0
    Drums $s 120 8 2 0.6
}
# boss: fast toy orchestra, 160 bpm, 8 bars (12 s)
Bgm 'bgm_boss' 12 { param($s)
    $mel = @(@(69,0.5),@(72,0.5),@(76,0.5),@(75,0.5),@(76,1),@(69,1), @(70,0.5),@(74,0.5),@(77,0.5),@(76,0.5),@(77,1),@(70,1),
             @(69,0.5),@(72,0.5),@(76,0.5),@(80,0.5),@(81,1),@(76,1), @(77,0.5),@(76,0.5),@(74,0.5),@(72,0.5),@(71,2))
    Melody $s 160 ($mel + $mel) 0.25 1 0
    $bass = @(); foreach ($r in 45, 46, 45, 44, 45, 46, 45, 44) { for ($k = 0; $k -lt 8; $k++) { $bass += ,@($r, 0.5) } }
    Melody $s 160 $bass 0.3 2 0
    Drums $s 160 8 1 0.8
}
# ending: warm music box, C major, 90 bpm (16 s, plays once)
Bgm 'bgm_ending' 16 { param($s)
    $mel = @(@(72,1),@(76,1),@(79,1),@(76,1), @(77,1),@(81,1),@(79,2), @(76,1),@(79,1),@(84,1),@(83,1), @(81,1),@(79,1),@(77,2),
             @(76,1),@(74,1),@(72,2), @(74,1),@(76,1),@(72,2))
    Melody $s 90 $mel 0.5 'bell' 0
    Melody $s 90 @(@(48,4),@(53,4),@(52,4),@(53,4),@(48,4),@(48,4)) 0.2 0 0
}
