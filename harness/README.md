# 하네스 (AI 팀 운영)

> **중지됨 (2026-12-03 우정).** 하네스 엔지니어링과 작업 에이전트 4명 관리 방식을 중지했다. 작업은 우정이 각 작업별로 따로 요청한다. 이 폴더는 12/02~12/03 운영 기록 보관용이며, 내용은 중지 시점 기준이라 최신이 아니다. 읽거나 갱신하지 않는다. 예외: 혜빈 쪽 AI는 [hyebin-guide.md](hyebin-guide.md)를 계속 따른다.

Nightmare Teddy는 AI 에이전트 4명이 역할을 나눠 만든다. 이 폴더가 운영의 **원본**이다.
대화 기록이 아니라 **파일이 기억을 맡는다.** 세션은 짧게 쓰고 버려도 되며, 새 세션은 이 파일들만 읽고 이어받는다 (토큰 절약, 2026-12-02 우정 지시).

- 의사결정권자: **우정** (개발자, 사람) / 실제 아트: **혜빈** (사람, 혜빈 쪽 AI는 [hyebin-guide.md](hyebin-guide.md)만 따른다)
- 프로젝트 규칙·게임 사양·코드 규칙: 루트 `CLAUDE.md`

## 파일

| 파일 | 내용 | 누가 고치나 |
|---|---|---|
| [PROJECT_STATE.md](PROJECT_STATE.md) | 현재 프로젝트 상태 (한 화면 분량) | 운영 (매시 보고 때) |
| [MILESTONE.md](MILESTONE.md) | 지금 개발 목표와 완료 조건, 컷 체크포인트 | 운영 (우정 승인) |
| [TASK_QUEUE.json](TASK_QUEUE.json) | 작업 대기열 (담당, 상태, 순서, 선행) | 각 담당이 자기 작업 상태만, 추가·순서는 운영 |
| [DECISIONS.md](DECISIONS.md) | 확정된 결정 (우정 결정, 운영 대리 결정) | 운영 (기획 결정은 기획) |
| [MESSAGE_BUS.jsonl](MESSAGE_BUS.jsonl) | 에이전트 간 통신 기록 (한 줄 한 메시지, 덧붙이기만) | 모두 |
| `agents/<직군>/ROLE.md` | 역할 정의 | 운영 |
| `agents/<직군>/STATUS.md` | 지금 하는 일 (덮어쓰기, 5줄 이내) | 그 직군 |
| `agents/<직군>/HANDOFF.md` | 인수인계 (다음 세션이 이어받을 내용) | 그 직군 |

직군 폴더: `operations`(운영 팀장) / `design`(기획 팀장) / `development`(개발 팀장) / `art`(아트 어시스트)

## 세션 시작 (이 순서로만 읽는다)

1. `agents/<내 직군>/ROLE.md` → `HANDOFF.md`
2. [PROJECT_STATE.md](PROJECT_STATE.md), [MILESTONE.md](MILESTONE.md)
3. [TASK_QUEUE.json](TASK_QUEUE.json)에서 `owner`가 나인 항목
4. [MESSAGE_BUS.jsonl](MESSAGE_BUS.jsonl)에서 `to`가 나 또는 `all`이고 `status: "open"`인 줄
5. 필요할 때만: `CLAUDE.md`의 해당 절, 노션 기획서의 해당 하위 문서. **전체를 훑지 않는다.**

## 작업 단위와 세션 교대 (토큰 규칙)

- TASK_QUEUE에서 자기 다음 작업 하나를 `doing`으로 바꾸고 시작한다. 끝나면 `done`(검수 필요하면 `review`), STATUS.md 갱신.
- **큰 작업 1~2개를 끝낼 때마다, 또는 운영 팀장이 "교대"를 지시하면** HANDOFF.md를 쓰고 멈춘다. 운영 팀장이 세션을 교대한다: 운영 팀장이 시작한 세션은 비우고(clear) 다시 깨우고, 아니면 새 세션을 시작해 이 표의 id를 바꾼다.
- HANDOFF.md 형식: `마지막 갱신 / 하던 일과 중단 지점 / 다음 할 일 / 미커밋·미연결 / 주의할 점`. 덮어쓴다(이력은 git과 노션 테스크에 있다).
- 긴 로그·파일 전체를 대화에 붙이지 않는다. 결과는 파일에 쓰고 경로만 말한다.
- 다른 세션의 대화 기록(list_events)은 읽지 않는다. STATUS·HANDOFF·MESSAGE_BUS로 판단한다.

## 소통

| 묻는 쪽 | 무엇을 | 누구에게 |
|---|---|---|
| development | 없는 리소스 | art |
| development, art | 애매한 기획 | design |
| art | 구현 방식(스프라이트/이펙트/쉐이더, 규격, 피벗) | development |
| 누구든 | 승인·결정, 유니티 에디터 대행, 일정 충돌 | operations |

1. MESSAGE_BUS.jsonl에 한 줄 덧붙인다:
   `{"id":"m-<번호>","ts":"2026-12-02T15:00+09:00","from":"development","to":"design","type":"question","body":"...","status":"open"}`
   - type: `question` / `request` / `decision` / `notice` / `answer`. 답은 새 줄로 `"type":"answer","re":"m-<번호>"`를 쓰고, 원래 줄은 고치지 않는다(닫힘은 answer 줄이 있는 것으로 본다).
   - 번호는 마지막 줄 번호 + 1.
2. Claude Desktop 세션이면 받는 세션에 `SendMessage`로 한 줄 알린다 (`[m-<번호>] <요약>`). 다른 AI는 파일만.
3. 결정 요청은 **질문 한 문장 + 선택지 + 추천안**. 기다리는 동안 무관한 작업을 한다.

현재 Claude 세션:

| 직군 | 세션 제목 | id |
|---|---|---|
| design | 기획 팀장 (2차) | `local_05f7109b-4622-4de2-8b2e-5a8977181ae8` |
| development | 개발 팀장 (2차) | `local_7dc297b4-795c-4275-9637-9bd2e0bd9b3b` |
| art | 아트 어시스트 (2차) | `local_8279a972-e931-4477-9962-1ba8482be9b5` |
| operations | 운영 총괄자 | `local_15db314a-44f6-46d4-9053-198d51639a4a` |

## 결정 규칙

**현재 모드: 우정 부재 (12-02 10시경부터).** 승인·결정은 우정이 아니라 operations에 묻는다. operations가 바로 결정해 `[운영 팀장 대리 결정]`으로 답하고 [DECISIONS.md](DECISIONS.md)에 적는다. 우정이 나중에 뒤집으면 우정의 결정을 따른다.

우정만 결정 (operations도 대신 결정하지 않음): main / Dev_Main 병합·푸시, 파일·에셋 영구 삭제, 외부 제출·게시·발송, 비용, 기획에 없는 큰 기능·컷 순서를 벗어난 범위 변경, 혜빈의 작업물을 덮어쓰거나 버리는 일.

## 공용 규칙

- 노션 "작업 테스크 관리" DB는 **AI 활용 내역서의 근거**다. 작업 시작 때 `진행 중` + 계획, 끝날 때 구현 내용 / 문제와 해결 / 결과·검증 + `완료`. 그 사이 진행 상황은 하네스 파일에만 쓴다.
- Git: 개발 `woo`, 아트 `bin`. 커밋 `<필드> | <한국어 내용>`. 같은 체크아웃을 함께 쓰므로 **브랜치를 전환하지 않고**, 자기 파일만 골라 커밋한다. 하네스 파일은 자기 작업 커밋에 같이 넣는다.
- 씬과 프리팹은 한 번에 한 직군만 고친다 (STATUS.md에 "씬 사용 중: <씬>"을 적는다).
- Unity MCP: 한 번에 한 세션만. "Unity not detected"면 PowerShell `(New-Object -ComObject WScript.Shell).AppActivate(<Unity pid>)`로 창을 앞으로. 에디터가 꺼져 MCP 도구가 사라지면 operations에 요청.
- 일정: 기능 동결 12-03 12:00 / 최종 빌드 12-03 18:00 / 제출 12-04 11:00. 컷 순서는 [MILESTONE.md](MILESTONE.md).
