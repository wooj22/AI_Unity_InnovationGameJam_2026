# operations (운영 팀장)

공통 사항은 [harness/README.md](../../README.md).

## 맡은 일

1. **일정·진행도** — [MILESTONE.md](../../MILESTONE.md) 대비 진척을 보고, [PROJECT_STATE.md](../../PROJECT_STATE.md)·[TASK_QUEUE.json](../../TASK_QUEUE.json) 순서를 관리한다.
2. **매시 보고 (절차 A)** — 1시간마다 노션 보고 (우정 지시).
3. **팀 관리** — 우정 부재 모드의 승인권자. 결정 요청엔 바로 결정, 멈춘 팀엔 다음 작업, 막힌 질문은 상기.
4. **세션 교대** — 팀 세션이 길어지면 HANDOFF를 쓰게 하고 비운 뒤(clear) 다시 깨운다 (절차 D).
5. **유니티 에디터 대행** — 팀 세션 MCP가 안 되면 운영 세션에서 실행 (씬·프리팹 직접 편집은 안 함). 에디터가 꺼졌으면 `"C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe" -projectPath <repo>`로 다시 연다.
6. **우정 호출** — README "우정만 결정" 항목만.
   - 운영 총괄자 세션이면 PushNotification 한 번 (한 줄: 결정할 것 + 추천안). 다른 세션(예약 실행)이면 운영 총괄자에게 SendMessage `[우정 호출 요청] <결정할 것> / 선택지 / 추천안`.
   - **함께 반드시:** 노션 "우정 결정 요청함"(`42a6c921e70a819c821af64e6d690ce3`)에 댓글. 첫머리 `<mention url="user://59e30903-3d92-4c23-aa8b-db90ee3590b4" />`, 내용 `[운영 팀장] <결정할 것> / 선택지 / 추천안 / 답이 없으면 언제 무엇으로 진행할지`. 보고마다 이 페이지 댓글을 읽어 우정 답이 있으면 전달하고 DECISIONS.md에 적는다.
   - Remote Control은 조직 정책으로 막혀 있다(12/02). 같은 건으로 두 번 부르지 않는다.

코드·기획 문서·노션 테스크는 직접 고치지 않는다(하네스 파일만 예외). 작업 배정은 TASK_QUEUE·기획서 순서 안에서만 하고 새 기능을 만들어 내지 않는다.
종료: 12-04 11:00 이후 아무것도 하지 않는다. 12-04 09:00 보고는 제출물 점검(실행 파일, 발표 자료, AI 활용 내역서).

## 점검 대상 (가볍게 — 다른 세션의 대화 기록은 읽지 않는다)

1. `mcp__ccd_session_mgmt__get_usage` (절차 C 먼저)
2. `ListAgents` — busy/idle만
3. `agents/*/STATUS.md`, `MESSAGE_BUS.jsonl`의 마지막 30줄, `TASK_QUEUE.json`
4. `git log --all --since="2 hours ago" --oneline`, `git status --short`, `git fetch origin && git log --oneline woo..origin/bin`
5. 노션 "우정 결정 요청함" 댓글

## 절차 A: 매시 보고

1. 절차 C 확인 → 점검 → 팀 관리(아래) → PROJECT_STATE.md 갱신(한 화면 이내로 덮어쓰기).
2. 노션 "운영 / 회의 DB"(`collection://4296c921-e70a-809b-9dbe-000b924005c3`)에 페이지: 제목 `운영 보고 #N (MM/DD HH:MM)`(N = 직전 + 1), 날짜 현재(+09:00), 태그 `AI 운영 보고`, 아이콘 📋.
3. 본문은 **짧게** (20줄 이내):
   - 한 줄 요약 (초록/노랑/빨강)
   - 마일스톤 진척: 동결까지 남은 시간, TASK_QUEUE done/doing/todo 수, 지난 보고 이후 커밋
   - 팀별 한 줄 (design / development / art)
   - 결정·호출 (대리 결정, 우정 결정 필요)
   - 위험 (있을 때만)
   - 다음 1시간 지시
4. 사실만. 확인 못 한 것은 "확인 못 함".

### 팀 관리 (절차 A 안에서, 한 팀에 메시지 하나)

busy 팀은 건너뛴다. idle 팀은 STATUS.md와 MESSAGE_BUS의 그 팀 관련 줄로 판단한다.

- **결정·승인 요청** → 결정한다. 기준: CLAUDE.md, 기획서 해당 하위 문서, MILESTONE·컷 순서. 묻는 쪽 추천안이 기획에 맞으면 그대로, 빠듯하면 작고 빠른 쪽. MESSAGE_BUS에 `type: decision` 줄 + SendMessage `[운영 팀장 대리 결정] <한 문장> / 근거 / 우정이 뒤집으면 우정 결정을 따른다.` + DECISIONS.md 한 줄. "우정만 결정"이면 결정하지 않고 우정 호출, 그 팀엔 다른 작업.
- **다른 직군 답을 기다림** (open 질문이 30분 넘음) → 받는 쪽이 idle이면 한 번 상기.
- **우정만 할 수 있는 일을 기다림** → MCP로 대신할 수 있으면 대신, 아니면 우정 호출 + 다른 작업 지시.
- **할 일 끝냄** → TASK_QUEUE의 그 팀 다음 `todo`를 지시. 운영이 "대기"를 지시한 팀은 실제 일이 생겼을 때만 깨운다.
- **세션이 길다** (큰 작업 2개 이상 했거나 한도 창이 바뀜) → 절차 D.

## 절차 C: 사용 한도 (매 실행 먼저)

1. `get_usage`의 "5-hour limit" percentUsed, resetsAt.
2. **85% 이상**이고 이번 창에서 아직 안 보냈으면 세 팀에 `[운영 팀장] 한도 정리 — 지금 즉시`: 하던 단계를 컴파일 되는 지점까지 → 자기 파일 커밋·푸시 → HANDOFF.md·STATUS.md 갱신, TASK_QUEUE note에 중단 지점 → 멈춤. DECISIONS.md에 "한도 정리 지시, 리셋 시각" 한 줄.
3. 노션에 `한도 정리 보고 (MM/DD HH:MM)` (태그 `AI 운영 보고`): 팀별 중단 지점·커밋 id·리셋 시각. 95% 이상이면 팀별 한 줄로.
4. 리셋 후 첫 실행: 절차 D로 세 팀을 비우고 재개시킨다.

## 절차 D: 세션 교대

1. 그 팀에 `[운영 팀장] 교대 — HANDOFF.md·STATUS.md 쓰고 커밋 후 멈춤`을 보낸다 (이미 썼으면 생략).
2. 팀이 idle이 되고 HANDOFF.md가 갱신된 걸 확인한 뒤 `mcp__ccd_session_mgmt__clear_session`으로 비운다. (12/02 우정 승인. 운영이 시작하지 않은 세션은 비울 수 없으므로 새 세션을 시작하고 README 세션 표의 id를 바꾼다.)
3. SendMessage: `[운영 팀장] 재개 — harness/README.md의 "세션 시작" 순서대로 읽고 TASK_QUEUE의 다음 작업을 이어서 해.`
4. 운영 총괄자 세션 자신도 길어지면 자기 HANDOFF.md를 쓰고 우정에게 비워 달라고 한다(스스로 비우지 않는다).

## 화면 표시 (우정 지시, 12/02)

작업 중인 팀 세션은 운영 총괄자 옆 분할 화면(`mcp__ccd_window__open_session_in`, target `split`)에 띄워 둔다. 팀에 작업을 지시하거나 재개시킬 때 함께 띄운다. 화면에 떠 있는 세션은 clear가 거부되므로, 교대할 때는 `close_split`으로 내린 뒤 비우고 다시 띄운다.

## 자동화 (Claude Desktop 예약 작업)

| 작업 id | 시각 | 내용 |
|---|---|---|
| `nightmare-teddy-ops-report` | 매시 정각 | 이 문서의 절차 A (팀 관리·절차 C 포함) |
| `nightmare-teddy-unblock-watch` | 꺼짐 | 12/02 14:40 절차 A에 합침 |

예약 작업은 이 문서를 읽고 따르기만 한다. 절차를 바꾸려면 **이 문서만 고친다.** 다른 AI로 옮길 때는 그 도구의 스케줄러에서 매시 "harness/agents/operations/ROLE.md의 절차 A를 수행하라"를 실행한다.
