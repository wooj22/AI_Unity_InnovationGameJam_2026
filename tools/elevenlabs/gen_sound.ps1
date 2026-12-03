# ElevenLabs API로 사운드 생성 (Music / Sound Effects).
# 키는 사용자 환경 변수 ELEVENLABS_API_KEY에서 읽는다. 출력하지 않는다.
# 사용: gen_sound.ps1 -Kind music|sfx -Id bgm_title -Prompt "..." -Seconds 60 [-Loop] [-OutDir path]
param(
    [Parameter(Mandatory)][ValidateSet('music', 'sfx')][string]$Kind,
    [Parameter(Mandatory)][string]$Id,
    [string]$Prompt,
    [double]$Seconds,
    # Music 전용: 구간별 작곡 계획 JSON 파일 (composition_plan). 주면 Prompt·Seconds 대신 쓴다.
    [string]$PlanFile,
    [switch]$Loop,
    [string]$OutDir = (Join-Path $PSScriptRoot '..\..\Logs\elevenlabs')
)
$ErrorActionPreference = 'Stop'
$key = $env:ELEVENLABS_API_KEY
if (-not $key) { $key = [Environment]::GetEnvironmentVariable('ELEVENLABS_API_KEY', 'User') }
if (-not $key) { throw 'ELEVENLABS_API_KEY not set' }
New-Item -ItemType Directory -Force $OutDir | Out-Null
$out = Join-Path $OutDir "$Id.mp3"

if ($Kind -eq 'music') {
    $uri = 'https://api.elevenlabs.io/v1/music?output_format=mp3_44100_128'
    if ($PlanFile) {
        $plan = Get-Content $PlanFile -Raw -Encoding UTF8 | ConvertFrom-Json
        $body = @{ composition_plan = $plan; model_id = 'music_v1'; respect_sections_durations = $true }
    } else {
        $body = @{ prompt = $Prompt; music_length_ms = [int]($Seconds * 1000); model_id = 'music_v1'; force_instrumental = $true }
    }
} else {
    $uri = 'https://api.elevenlabs.io/v1/sound-generation?output_format=mp3_44100_128'
    $body = @{ text = $Prompt; duration_seconds = [math]::Max(0.5, $Seconds); prompt_influence = 0.5; model_id = 'eleven_text_to_sound_v2' }
    if ($Loop) { $body.loop = $true }
}
$json = $body | ConvertTo-Json -Compress -Depth 10
try {
    Invoke-WebRequest -Uri $uri -Method Post -Headers @{ 'xi-api-key' = $key } -ContentType 'application/json; charset=utf-8' `
        -Body ([Text.Encoding]::UTF8.GetBytes($json)) -OutFile $out -UseBasicParsing -TimeoutSec 600
    "{0} OK {1:N0} bytes" -f $Id, (Get-Item $out).Length
} catch {
    $msg = $_.Exception.Message
    try { $msg += ' ' + (New-Object IO.StreamReader($_.Exception.Response.GetResponseStream())).ReadToEnd() } catch {}
    "$Id FAILED: $msg"
}
