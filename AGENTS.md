# AGENTS.md

Claude 이외의 AI 코딩 도구(Codex, Gemini CLI, Cursor 등)를 위한 입구 파일이다.

## 우정의 직접 요청으로 작업하기

**하네스 엔지니어링과 작업 에이전트 4명 관리 방식은 중지했다 (2026-12-03 우정).** 작업은 우정이 각 작업별로 따로 요청한다. 요청을 받으면 역할을 맡지 않고 현재 워크스페이스에서 바로 작업한다. `harness/`(작업 큐·인수인계·메시지 버스 등)는 기록 보관용이며 읽거나 갱신하지 않는다.

- 노션 기획서(ver3, 전기톱 근접전)는 현재 기획(건슈팅)과 다르다. 현재 플레이 사양은 [CLAUDE.md의 게임 사양 요약](CLAUDE.md#게임-사양-요약-건슈팅)과 `woo`의 코드·씬·에셋을 따른다.
- 우정이 요청한 작업은 모두 노션 개발 테스크로 만들고 처리한다 (2026-12-03 재개). 절차는 [docs/notion-dev-task-workflow.md](docs/notion-dev-task-workflow.md)를 따른다. 이 운영 방식은 [CLAUDE.md](CLAUDE.md)에 있는 하네스와 태스크 관리 절차보다 우선한다. 프로젝트 규칙, 게임 사양, 코드 규칙과 일정은 계속 CLAUDE.md를 참고한다.

**혜빈(아트)의 AI라면** 역할을 맡지 않고 [harness/hyebin-guide.md](harness/hyebin-guide.md)만 따른다.

AI 활용 이력은 자동 기록 훅이 없는 도구에서 [docs/ai-usage-log.md](docs/ai-usage-log.md)에 직접 남긴다.

## 최종 Windows 빌드

- [GitHub Releases v1.0.0](https://github.com/wooj22/AI_Unity_InnovationGameJam_2026/releases/tag/v1.0.0)에서 `NightmareTeddy-Windows-x64.zip`을 받아 압축을 풀고 `NightmareTeddy/NightmareTeddy.exe`를 실행한다. `NightmareTeddy_Data`와 동봉된 런타임 파일은 실행 파일과 함께 둔다.
- Unity 6000.6.11f1로 `Title`과 `Castle`을 빌드했다. [P] 치트 모드에서 피격 반응과 피격 후 무적이 적용되며 HP는 유지된다.
