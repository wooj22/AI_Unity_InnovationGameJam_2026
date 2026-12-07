# Nightmare Teddy (나이트메어 테디)

AI 게임잼 출품작. 악몽의 장난감 성에 갇힌 아이를 구하러 곰인형 테디가 총을 드는 아이소메트릭 픽셀 아트의 **2.5D 쁘띠고어 건슈팅 핵앤슬래시**다. 일반 Stage 6개와 보스전, 아이 구출 엔딩으로 이어진다.

**개발 1명과 아트 1명, 두 명이 만들었다. 둘 다 코드와 리소스를 직접 만들지 않았다.** 코드·그림·소리는 AI가 만들고, 사람은 지시·검토·테스트를 맡았다. 개발 기간 2026-12-02 ~ 12-04, Unity 6000.6.11f1.

| 기존 직군 | AI 게임잼 안에서의 활동 직군 | 한 일 |
|---|---|---|
| 개발 | AI 디렉터 (기획·개발·아트·사운드) | AI 디렉팅 / 하네스 운영 / 게임 기획 / 시스템 개발 / 스프라이트 애니메이션 제작 / 연출·그래픽 개선 / 사운드 제작 / 밸런싱 / 작업 기록·문서화 / 시연 영상·발표 자료 제작 |
| 아트 | 아트 · 서브 기획 | 캐릭터 콘셉트 디자인 / 3D 모델링·리깅 / 배경 아트 / 서브 기획 |

![타이틀](docs/presentation/gameplay/screenshots/01-title.png)

▶ **[시연 영상 (YouTube)](https://youtu.be/J255dxkrLfM)** · 📑 **[발표 자료 PDF](docs/presentation/presentation.pdf)** · 💾 **[Windows 빌드 (GitHub Releases)](https://github.com/wooj22/AI_Unity_InnovationGameJam_2026/releases/tag/v1.0.0)**

## AI로 어떻게 만들었나

### 사용한 AI

| 도구 | 맡은 일 | 결과물 |
|---|---|---|
| ChatGPT 이미지 생성 | 2D 캐릭터 콘셉트 생성·선별 | 테디·장난감 적 원화 |
| Tripo | 콘셉트 원화를 리깅된 3D로 변환 | FBX와 텍스처 |
| Claude Code | Unity 구현, 몬스터 스프라이트 굽기, 사운드 제작, 자동 플레이 녹화 | 게임 코드, 몬스터 3종 8방향 애니메이션, 시연 영상 |
| Codex | 테디·보스·아이 스프라이트 굽기, 밸런스 시뮬레이션 | 캐릭터 애니메이션, 동일 시드 30판 × 3버전 전투 데이터 |
| ImageGen | Unity에 넣을 픽셀 리소스 | 테마별 대문 7종, UI 커서 |
| ElevenLabs | 음악·효과음 생성과 재생성 | 지역별 BGM, 효과음 |

Notion MCP로 기획과 작업을 기록하고, Unity MCP로 에디터 작업과 검증을 했다.

### 워크플로우

1. **기준은 Markdown.** [`CLAUDE.md`](CLAUDE.md)에 현재 게임 사양·코드 규칙·폴더 구조를, [`AGENTS.md`](AGENTS.md)에 작업 규칙을 둔다. 기능이 바뀌면 구현에 맞춰 사양 요약을 고친다.
2. **추적은 Notion.** 요청마다 개발 테스크를 만들고, 요청·계획 → 구현·문제와 해결·검증·AI 활용·커밋을 같은 카드에 기록한다([절차](docs/notion-dev-task-workflow.md)). 이 기록이 AI 활용 내역서의 근거가 된다.
3. **변경은 Git과 로그.** 커밋은 `<필드> | <내용>` 형식으로 큰 작업 단위로 남기고, 파일 변경은 훅이 [`docs/ai-usage-log.md`](docs/ai-usage-log.md)에 자동 기록한다.
4. **검증은 Unity.** MCP·배치 모드로 컴파일하고, 대문·보스·레일 모드 같은 연출은 프레임 캡처로 확인했다.

초기(12/02~12/03)에는 AI 세션을 기획·개발·아트 보조·운영 네 역할로 나눠 파일 기반 하네스(`harness/`)로 운영했다. 부재 중에는 예약 작업이 진척과 막힌 작업을 점검했다. 세션 교대·보고 비용이 커지고 장르를 전기톱 근접전에서 건슈팅으로 바꾼 뒤 큐가 구현을 따라가지 못해, 12/03부터 **기능별 직접 요청과 검증**으로 바꿨다.

### 주요 사례

- **8방향 캐릭터:** 콘셉트 원화 → Tripo 3D → Unity에서 8방향 스프라이트로 굽기. 테디만 360프레임.
- **사운드:** 씬별로 듣고 교체할 소리 26개를 체크하면, Claude가 원하는 느낌을 질문한 뒤 ElevenLabs로 다시 만들었다([사운드 목록](docs/sound-list.md)).
- **밸런스:** 같은 30개 시드로 세 버전을 자동 전투해 비교했다. Stage 3~4 사망 15 → 10판, 보스 진입 7 → 12판.
- **시연 녹화:** 봇이 깜짝 상자 돌진에 죽는 프레임을 추적해 회피를 추가했고, 여섯 번째 녹화에서 무사망 클리어 영상을 얻었다.

## 발표 자료

- **[발표 자료 PDF](docs/presentation/presentation.pdf)** (23장, 1920×1080) · [브라우저용 HTML](docs/presentation/presentation.html)
- 원본·편집: [claude.ai 아티팩트](https://claude.ai/artifact/EbKvo55ZeQ66hWEZaRCQ4J), 슬라이드 소스와 다시 만드는 방법은 [`docs/presentation/`](docs/presentation/README.md)
- 내용 근거와 요청 예시: [AI 활용 소스 묶음](docs/presentation/sources/ai-usage-sources.md)

## 시연 영상

[![Nightmare Teddy 무사망 풀 클리어 (YouTube)](https://img.youtube.com/vi/J255dxkrLfM/hqdefault.jpg)](https://youtu.be/J255dxkrLfM)

타이틀부터 구출 엔딩까지 한 번도 죽지 않고 클리어한 최종 빌드 녹화다. 플레이어는 Claude Code가 만든 **자동 플레이 봇**이며, 가상 키보드·마우스로 사람과 같은 입력만 넣는다(치트·무적·수치 변경 없음). 원본 MP4 2편은 [`docs/presentation/gameplay/`](docs/presentation/gameplay/README.md)에 있다.

## 인게임 스크린샷

| | |
|---|---|
| ![](docs/presentation/gameplay/screenshots/02-opening-monologue.png) 오프닝 독백 | ![](docs/presentation/gameplay/screenshots/03-stage1-first-wave.png) Stage 1 첫 웨이브 |
| ![](docs/presentation/gameplay/screenshots/04-augment-cards.png) 증강 카드 선택 | ![](docs/presentation/gameplay/screenshots/05-backdash-vs-boxes.png) 깜짝 상자 사이 사격 백대시 |
| ![](docs/presentation/gameplay/screenshots/07-stage4-shotgun.png) Stage 4 샷건 | ![](docs/presentation/gameplay/screenshots/08-stage5-smg.png) Stage 5 기관총 |
| ![](docs/presentation/gameplay/screenshots/09-gate-open.png) 다음 방으로 열리는 대문 | ![](docs/presentation/gameplay/screenshots/10-boss-talk.png) 보스 대화 |
| ![](docs/presentation/gameplay/screenshots/11-boss-bazooka.png) 보스전 바주카 | ![](docs/presentation/gameplay/screenshots/12-boss-roar.png) 보스 페이즈 포효 |
| ![](docs/presentation/gameplay/screenshots/14-rescue-portal.png) 아이를 현실로 돌려보내는 포탈 | ![](docs/presentation/gameplay/screenshots/16-title-after-ending.png) 엔딩 뒤 악몽에 물든 타이틀 |

전체 16장은 [`docs/presentation/gameplay/screenshots/`](docs/presentation/gameplay/README.md#스크린샷-screenshots-19201080)에 있다.

## 게임 소개

**지켜지던 곰인형이 아이를 지키러 간다**

- **역할이 뒤집힌다.** 밤마다 아이 품에 안겨 있던 테디가, 아이가 악몽에 갇히자 무기를 들고 구하러 간다.
- **플레이할수록 병기가 된다.** 분홍 솜인형은 방을 돌파하며 무기를 얻고, 다리를 접어 무한궤도로 변신한다(레일 모드).
- **아이를 구한 뒤에도 악몽은 남는다.** 아이는 현실에서 깨어나고, 보랏빛으로 물든 테디는 성에 남는다. 그 색은 타이틀 화면에도 남는다.

| | |
|---|---|
| 장르 | 2.5D 쁘띠고어 건슈팅 핵앤슬래시 |
| 엔진 | Unity 6000.6.11f1 (URP 2D, Input System, Cinemachine) |

| 구간 | 적 |
|---|---|
| Stage 1–2 | 태엽 로봇 병정 (빨강 추적 · 파랑 질주) |
| Stage 3–4 | 깜짝 상자 (노랑 1회 · 보라 3연속 돌진) |
| Stage 5–6 | 도자기 인형 (흰색 회전 추적 · 금색 돌진) |
| 보스전 | 악몽의 장난감 왕 — 3페이즈 소환·순간이동, 처치 뒤 아이 구출 |

일반 Stage마다 3웨이브를 처치하면 증강 카드 4장 중 1장을 고른다. 카드로 SMG·샷건·바주카와 레일 모드를 얻고, 장전·탄창·피해·연사·사거리·이동·대시·체력을 강화한다. 일곱 방은 씬 하나에 이어져 있어, 대문이 열리면 북동쪽으로 걸어 올라가 다음 방에 들어간다.

## 실행과 조작

- **빌드:** [GitHub Releases v1.0.0](https://github.com/wooj22/AI_Unity_InnovationGameJam_2026/releases/tag/v1.0.0)에서 `NightmareTeddy-Windows-x64.zip`을 받아 압축을 풀고 `NightmareTeddy/NightmareTeddy.exe`를 실행한다.
- **에디터:** Unity Hub에서 Unity **6000.6.11f1**로 열고 `Assets/_Project/01.Scene/Title.unity`에서 Play.

| 입력 | 동작 |
|---|---|
| WASD · 왼쪽 Shift · Space | 이동 · 달리기 · 대시(구르기) |
| 마우스 · 왼쪽 클릭 홀드 · R | 조준 · 사격 · 재장전 |
| 1~4 · 마우스 휠 | 무기 전환 (AR · SMG · 샷건 · 바주카) |
| Ctrl | 레일 모드 (증강 카드로 해금) |
| Esc · P | 일시 정지 · 치트 모드(테스트용) |

## 더 보기

- 게임 사양과 조정 위치: [CLAUDE.md](CLAUDE.md)
- 방 이동 설계: [Stage 전환 설계](docs/superpowers/specs/2026-12-03-continuous-stage-transition-design.md)
- 아트·사운드 출처: [임시 아트·사운드 관리표](docs/art-placeholders.md)
