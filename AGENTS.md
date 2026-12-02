# AGENTS.md

Claude 이외의 AI 코딩 도구(Codex, Gemini CLI, Cursor 등)를 위한 입구 파일이다. 내용은 다른 파일에 있다.

1. **프로젝트 규칙·게임 사양·코드 규칙·일정**: [CLAUDE.md](CLAUDE.md) — 파일 이름과 상관없이 모든 AI가 따른다.
2. **AI 팀 운영 (하네스)**: [harness/README.md](harness/README.md) — "세션 시작" 순서대로 읽는다.
3. **자기 역할 문서**: 사용자가 맡긴 직군의 `harness/agents/<직군>/ROLE.md`
   - 기획 팀장 → [harness/agents/design/ROLE.md](harness/agents/design/ROLE.md)
   - 개발 팀장 → [harness/agents/development/ROLE.md](harness/agents/development/ROLE.md)
   - 아트 어시스트 → [harness/agents/art/ROLE.md](harness/agents/art/ROLE.md)
   - 운영 팀장 → [harness/agents/operations/ROLE.md](harness/agents/operations/ROLE.md)

**혜빈(아트)의 AI라면** 역할을 맡지 않고 [harness/hyebin-guide.md](harness/hyebin-guide.md)만 따른다.

그 밖에 역할을 듣지 못했으면 사용자에게 어떤 역할인지 먼저 묻는다.
세션 메시지를 쓸 수 없는 도구는 [harness/MESSAGE_BUS.jsonl](harness/MESSAGE_BUS.jsonl)로만 다른 역할과 소통한다.
CLAUDE.md의 Claude 전용 항목(`.claude/settings.json` 훅, `SendMessage`, 노션 MCP)은 그 도구에 같은 기능이 없으면 건너뛰고, 대신 같은 결과를 손으로 남긴다(예: 파일 변경을 `docs/ai-usage-log.md`에 직접 기록).
