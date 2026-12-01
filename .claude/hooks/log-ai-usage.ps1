# Claude Code PostToolUse hook: appends one line per file change to docs/ai-usage-log.md.
# Evidence for the jam's "AI 활용 내역서" (which file Claude created/edited, with which tool, when).
$ErrorActionPreference = 'Stop'
try {
    $raw = [Console]::In.ReadToEnd()
    if (-not $raw) { exit 0 }
    $data = $raw | ConvertFrom-Json

    $file = $data.tool_input.file_path
    if (-not $file) { $file = $data.tool_input.notebook_path }
    if (-not $file) { exit 0 }

    $root = $env:CLAUDE_PROJECT_DIR
    if (-not $root) { $root = (Get-Location).Path }
    $rootFull = [IO.Path]::GetFullPath($root).TrimEnd('\', '/')
    $fileFull = [IO.Path]::GetFullPath($file)

    # Only log files inside this repo.
    if (-not $fileFull.StartsWith($rootFull, [StringComparison]::OrdinalIgnoreCase)) { exit 0 }
    $rel = $fileFull.Substring($rootFull.Length).TrimStart('\', '/').Replace('\', '/')
    if ($rel -eq 'docs/ai-usage-log.md') { exit 0 }

    $log = Join-Path $rootFull 'docs\ai-usage-log.md'
    $utf8 = New-Object Text.UTF8Encoding $false
    if (-not (Test-Path $log)) {
        New-Item -ItemType Directory -Force -Path (Split-Path $log) | Out-Null
        $header = "# AI 활용 기록 (자동)`n`nClaude Code가 파일을 만들거나 수정할 때마다 훅이 자동으로 한 줄씩 남긴다. AI 활용 내역서 작성 근거로 쓴다.`n`n| 시간 | 도구 | 파일 |`n|---|---|---|`n"
        [IO.File]::WriteAllText($log, $header, $utf8)
    }
    $time = Get-Date -Format 'yyyy-MM-dd HH:mm'
    $line = "| $time | Claude Code ($($data.tool_name)) | ``$rel`` |`n"
    [IO.File]::AppendAllText($log, $line, $utf8)
} catch {
    # Never block Claude's work because logging failed.
}
exit 0
