# 발표 자료 소스 묶음 (AI 활용 페이지용, Codex 전달용)

Claude Code 세션 기록·Codex 세션 기록·노션·git에서 모았다(2026-12-04). 슬라이드는 이 파일과 아래 경로만 보고 만들면 된다.
기존 슬라이드 원본(`docs/presentation/slides/ai-*.html`)에도 같은 내용이 일부 있다. 숫자는 그쪽과 맞춘다.

## 목차 (우정 지시)
1. 게임 소개 → 2. 혁신 주제(1페이지) → 3. 사용 AI 한 페이지 → 4~. 주제별 AI 활용 (페이지당 1주제, **8방향 파이프라인이 핵심**)

---

## 2. 혁신 주제 — 초안 (Claude 제안, 우정 검토 필요)

**제목안:** 지켜지기만 하던 곰인형이, 지키러 간다

- **뒤집기:** 곰인형은 늘 '안겨서 지켜지는' 존재였다. 아이가 무서울 때 끌어안는 대상이지, 싸우는 주체가 아니었다. 이 게임에서는 아이가 악몽에 끌려가고, 곰인형이 직접 무기를 들고 구하러 간다.
- **귀여움 × 살육 병기:** 핑크 곰인형이 AR·샷건·바주카를 들고, 무한궤도를 펼쳐 장난감들을 갈아 버린다. 피 대신 솜이 터지고, 장난감은 나무조각·스프링·단추로 부서진다. 귀여운 겉모습과 잔혹한 손맛의 낙차가 곧 장르다(쁘띠고어).
- **시스템이 서사를 말한다:** 맞으면 팔이 뜯겨 날아가 한 팔로 싸운다. 죽으면 몬스터들이 곰인형 파츠를 하나씩 들고 문 너머로 가져간다. 증강 카드로 얻은 레일 모드는 곰인형을 점점 '병기'로 바꾼다.
- **엔딩이 컨셉을 완성:** 아이는 현실로 깨어나지만, 악몽의 색으로 물든 테디는 돌아가지 못한다. "주인님.. 그동안 고마웠어..." — 지키려다 악몽의 일부가 된 곰인형. 엔딩을 보면 타이틀 화면의 테디까지 보랏빛으로 '감염'된다.
- 한 줄: **"보호받던 존재가 보호하는 존재가 되는 순간, 그 대가까지 게임으로 보여 준다."**

이미지 후보: `docs/presentation/images/teddy.png`(타이틀 테디), `Assets/_Project/05.Art/Player/Resources/TeddyDeath/OneArm.png`(한 팔 테디), 엔딩·감염 타이틀은 플레이 캡처 필요(아직 없음).

---

## 3. 사용한 AI (한 페이지)

| AI | 맡은 일 |
|---|---|
| Claude Code (Opus) | 게임 코드 대부분, Unity MCP로 에디터 조작·캡처 검증, 노션 테스크 작성, 사운드 생성 파이프라인 |
| Codex | 3D→8방향 스프라이트 굽기(`sprite-stacking` 스킬), 건슈팅 전환, 30판×3 밸런스 시뮬레이션, 리소스(ImageGen) |
| ChatGPT (이미지) | 아트(혜빈)의 2D 캐릭터·몬스터 컨셉 시안 |
| Tripo | 컨셉 시안 → 리깅된 3D 모델(FBX + 텍스처) |
| ElevenLabs | BGM·효과음·테디 목소리 (API 직접 호출 스크립트 `tools/elevenlabs/gen_sound.ps1`) |
| Notion (MCP) | 기획서, 개발·아트 테스크 관리, AI 활용 기록 |

툴 신청 기록(노션 "첫째날 틀잡기 (기획)"): https://app.notion.com/p/4296c921e70a80ae9909d628e597de1e

---

## 4. ★핵심: 2D 컨셉 → 3D → 8방향 스프라이트·애니메이션 파이프라인

### 흐름
1. **아트(혜빈)**: ChatGPT로 2D 컨셉 시안 생성 → 노션 아트 테스크에 업로드
2. **아트**: Tripo로 컨셉을 3D 모델로 변환(리깅 포함 FBX + 텍스처) → 노션에 zip 첨부 → 레포 `05.Art/*_3D`에 추가
3. **플머(우정) + Codex/Claude**: FBX를 Unity에서 정사영으로 렌더링해 8방향 픽셀 스프라이트로 굽고, 원본에 애니메이션이 없으므로 리그 뼈를 코드로 포즈 잡아 idle·walk·run·사격·구르기·피격·사망 프레임까지 생성
4. 게임에 적용 → 우정이 보고 "다리가 안 움직인다" 등 피드백 → 다시 굽기

### 이미지
| 단계 | 파일 |
|---|---|
| ① GPT 컨셉 – 테디 | `docs/presentation/sources/images/concept_teddy_gpt.png` |
| ① GPT 컨셉 – 몬스터 3종 | `docs/presentation/sources/images/concept_monster1_gpt.png`, `concept_monster2_gpt.png`, `concept_monster3_gpt.png` |
| ② Tripo 3D (텍스처·미리보기) | `Assets/_Project/05.Art/Player_3D/tripo_rgb_9c01...jpg`, `Enemies_3D/tripo_image_e5c9..._0_0.jpg`, `Enemies_3D/tripo_rgb_*.jpg`, `Child_3D/tripo_rgb_b0ba...jpg` (FBX는 같은 폴더) |
| ③ 8방향 결과 시트 | `05.Art/Player/stage1_teddy_model.png`, `05.Art/Boss/ToyKing_walk.png`·`ToyKing_summon.png`·`ToyKing_stagger.png`, `05.Art/Child/child_walk.png`·`child_wake.png`, `05.Art/Enemies/stage1_enemy_walk.png`, `docs/enemy_anim_preview.png`, `Logs/boss-directional-preview.png` |
| ④ 응용 (같은 모델에서 다시 굽기) | 한 팔 테디 `05.Art/Player/Resources/TeddyDeath/OneArm.png`, 레일 8방향 `Logs/rail-mode-8-directions.png` |

노션 원본: 아트 테스크 "플레이어블 캐릭터" https://app.notion.com/p/42a6c921e70a804eba17f7d2e03f4600 , "몬스터 3종" https://app.notion.com/p/42a6c921e70a80f8912cd1d70f94f413

### 사용한 스킬·도구
- Codex 스킬 **`sprite-stacking`** (https://github.com/danielwh2/sprite-stacking) — 우정이 직접 제안. 원래 4장 정사영에서 스택을 재구성하는 방식인데, 실제 스킨 있는 FBX라 원본 메시를 직접 렌더링하는 방향으로 응용(노션 테스크 기록).
- Unity 에디터 베이커(AI가 작성): `03.Script/Editor/EnemySpriteAnimBaker.cs`, `BossDirectionalSpriteBuilder.cs`, `ChildDirectionalSpriteBuilder.cs`, `SpriteAnimationSetBuilder.cs`, `EnemyColorVariantBaker.cs`(색 변형 몬스터 HSV 굽기)
- Unity MCP로 굽기 실행·플레이 모드 검증

### 숫자
- 테디: SE·NE 90프레임 → 8방향 360프레임(8종 상태), 한 팔 버전 424프레임
- 아이: 6클립 344프레임 / 보스: idle 8·walk 10·summon 12·dead 10프레임 × 8방향 (+stagger 4프레임)
- 검증: 테디 8방향 확장 31개 Play Mode 검증 통과

### 내가 한 요청 (프롬프트 예시)
- (Codex) "방금 3D 플레이어 에셋을 하나 추가했거든? 얘를 활용할 방법이 없을까"
- (Codex) "그럼 3D 모델로 스프라이트 뽑아서 Stage 1 플레이어에 적용해줘. https://github.com/danielwh2/sprite-stacking 이 스킬을 써볼까?"
- (Codex) "확인했어. 근데 지금 너무 경직되어있어. Idle, Walk, Run, 사격하면서 걷는 애니메이션이 달라야해. 현재는 다리가 움직이지 않아."
- (Codex) "이거 8방향으로 확장해줘."
- (Codex) "현재 사격중이 아닐때 대시를 '구르기'애니메이션을 새로 만들어서 적용해줘. 이동 방향으로 구르는거야."
- (Claude, 12/02 15:27) 몬스터 애니메이션 개선 요청:
  > 병정 – idle은 가만히 숨쉬는 모션, walk는 두 다리를 뻣뻣하게 걷는 모션 / 깜짝 상자 – Idle은 머리 용수철이 띠용거리게, walk는 상자가 기울어지며 점프 / 발레리나 – walk는 이동 방향으로 한 발을 들고 점프하듯 아름답게 (모델은 다리가 하나로 통합된 메시지만, 스프라이트에선 두 다리로 분리됐다고 해석해서 작업)

노션 개발 테스크(구현 상세): "Stage 1 · 리깅된 3D 플레이어 모델의 픽셀 스프라이트 적용" https://app.notion.com/p/42a6c921e70a817e8e2eeedff9e77db3 · "보스 최종 리소스 교체" https://app.notion.com/p/42b6c921e70a81cd91d5f41d58fed532 · "아이 리소스 적용 및 구출 연출" https://app.notion.com/p/42b6c921e70a81a89654ec0330f8d628 · "플레이어 사망 연출 · 파츠" https://app.notion.com/p/42b6c921e70a81b8b7d3e5b8fd7e0db4 · "8방향 아트 연동과 발 기준 깊이 정렬" https://app.notion.com/p/42b6c921e70a8119a490c9f7669672f4
커밋: `f1c3d30 Add | 플레이어 3D 모델` → `e1ad94a` 3D 모델 스프라이트 적용 → `085e0e5` 8방향 확장 → `6cdaf5d` 몬스터 3D → `ae1a312` 몬스터 8방향 굽기 → `d0eb6aa` 보스 → `c70c863`/`1d09ae2` 아이

---

## 5. 노션 관리 (요청 하나 = 테스크 하나)
- 개발 테스크 76개(완료 70), AI가 직접 작성·갱신한 본문 52개 (기존 슬라이드 `ai-notion.html` 수치)
- 본문 템플릿: 요청 / 구현 계획 / 구현 내용 / 문제와 해결 / 결과·검증 / AI 활용 / 커밋 → `docs/notion-dev-task-workflow.md`
- 프롬프트 예시:
  - "응 하네스 엔지니어링 노션으로도 관리하고싶은데, 개발 관리 페이지에 테스크로 네가 직접 앞으로 할일들을 생성하고, 현재 작업중인걸 진행중으로 옮겨서 어떤게 구현할지, 어떻게 구현햇는지, 어떤 문제가 있어서 어떻게 해결했는지까지 다 적으면서 완료시켜줬으면 좋겠어."
  - "현재 ver_3로 기획을 확정지었어. ... 게임 시스템과 조작, 게임 성공/실패 조건, 레벨 구성 등 모든 문서가 나뉘어있어야해. 우리 프로젝트 일정에 맞게 네가 볼륨을 산정하고, 문서를 나눠서 세부적으로 작성해줘." → 기획서 하위 문서 00~15 생성
  - "앞으로 내가 요청한 작업들 노션에 개발 task를 만들고 처리하도록 md파일을 만들어줘. 기록을 남겨야 하거든."
- 링크: 허브 https://app.notion.com/p/5096c921e70a83d2a869015d723233d3 , 개발 작업 관리 https://app.notion.com/p/6766c921e70a8269afc48182f3ec3aaa , 아트 작업 관리 https://app.notion.com/p/4296c921e70a80e1bdaac040af0b064e
- 캡처 필요: 노션 테스크 DB 보드 화면, 테스크 본문 한 장 (우정이 직접 캡처)

## 6. 사운드 — 체크 → AI가 질문 → 재생성 루프
흐름(12/03 세션 기록 그대로):
1. "이제 사운드작업 할건데, 필요한 사운드 전체 리스트업하고 ... mcp 연결해서 처리해줘" → AI가 목록·프롬프트 작성 후 ElevenLabs로 일괄 생성 (MCP가 앱에서 안 붙어 API 직접 호출 스크립트로 전환)
2. "sfx는 바꿔야할 것들이 꽤 많아. 들어간 전체 sfx를 사용 씬과 시스템별로 묶어서 리스트업하고 들을 수 있게 해줘."
3. **"바꿨으면 좋겠는애들 옆에 체크할 수 있게 바꿔줘. 내가 체크한 애들 네가 직접 바꾸게 하게."**
4. **"체크 완료 했어. 내가 어떤 느낌을 원하는지 파악하기 위한 질문을 해줘"**
5. 디렉션: "플레이어 피격음은 피가 나오니까 피소리가 나야해 / 구르기가 지금은 두무 툭. 구르는 소리가 제대로 났으면 / 카드 선택 오르골 화음까지 없어도 돼. 신성한 느낌보다는 악몽같은 느낌이거든."
6. 2차: "체크햇어. 각각 어떤 느낌을 원하는건지 나한테 물어봐." → "카드 강조, 발레리나 등장만 확정할게." → "둘다 별로야." → "카드는 A로 확정. 상자 열림은 용수철 느낌으로 다시 뽑아줘."
- BGM: v1 "클럽 같음" → v2 "방향은 괜찮은데 너무 디지털" → v3 오르골·어쿠스틱·라이브 드럼 확정, 이후 Stage별 3곡으로 분리. Stage 3·4 곡은 12/04 "1·2 도입부와 비슷하고 루즈해" 교체.
- 레일 모드: "지금 레일에 전기톱같은 느낌으로 칼날을 박아놔서 그걸로 몬스터들 갈고다니거든. 지금 레일에 적용된 사운드 한번 보여줘바" → 전기톱+궤도 루프로 교체
- 근거 파일: `docs/sound-list.md` (전체 목록, 버전 이력, 실제 생성 프롬프트 영문), `tools/elevenlabs/gen_sound.ps1`, `plan_bgm_area1/2.json`, 이전 버전 백업 `Logs/elevenlabs/v1_backup`·`v2_backup`(로컬)
- 노션: "사운드 연결 (BGM, 효과음)" https://app.notion.com/p/4296c921e70a81c2b5dad1b2d69fd731
- 이미지 없음 → 체크리스트 화면은 재현 캡처하거나, 위 대화를 말풍선 형태로 보여 주는 것을 추천

## 7. 밸런싱 — Codex가 90판 돌림
- 지시: "main까지 올리고, 새 브랜치에서 30판 시뮬레이션으로 밸런스를 잡고, 찾은 버그는 고쳐라" / 후속 "수치는 낮추지 말고" → 무기 상향
- 결과: 같은 시드 6201~6230 × 기준·중간·최종 = 90판. 기준판 보스 처치 2/30, Stage 3–4 사망 15→13, 보라 상자 첫 조준 0.40→0.55초·돌진 10→9, 보스 체력 3000→2550, AR 피해 3→4, 샷건 간격 0.75→0.65초. 도중에 버그 1건(입력 잠금 중 재장전 취소) 발견·수정
- 그 전 단계(Claude, 12/02 건슈팅 전환 직후): "적 hp 전체적으로 줄이고(1스테이지에서 1~2대 맞으면 죽도록), 몬스터 발생 수는 3배 이상으로 늘려서 핵슬 장르의 타격감과 쾌감을 살려줘"
- 노션: "건슈팅 30판 시뮬레이션과 밸런스 조정" https://app.notion.com/p/42b6c921e70a815494ebebea3589d1d9
- 커밋: `f6c9773` 보라 상자와 보스 난이도, `9d6ddac` 무기 화력 상향, `88a6b79` 재장전 버그

## 8. 기타 주제 후보 (이미 슬라이드 원본 있음)
- **하네스 → 중지**: AI 팀 4명(기획·개발·아트·운영) → 토큰 급증 → 12/03 중지, 직접 요청 방식. 프롬프트: "너는 운영 담당자야. ... 주기적으로 나에게 보고를 해야해. 노션에 정리하는거지." → "이걸 다 노션에 반영하려면 토큰을 너무 많이 잡아먹어. ... 중지하고 각 작업별로 우정(나)가 별도로 요청할거라고 명시해줘." (`slides/ai-harness.html`, 노션 "플랜 점검 (12/02 14:50)" https://app.notion.com/p/42a6c921e70a8171a7d7d02f836506c1)
- **부재 중 자동 운영(예약 작업)**: 12/02 하네스 기간, 우정이 자리를 비운 동안 Claude Code 예약 작업 3개가 운영 팀장 역할로 자동 실행됐다. 사람의 요청 없이 돌아간 세션이 24개(12/02 09:58 ~ 12/03 00:02 KST, 대부분 30분·1시간 간격)다.
  - `nightmare-teddy-ops-report`: 매시 하네스 파일·git을 점검해 노션에 짧은 운영 보고를 쓴다
  - `nightmare-teddy-unblock-watch`: 30분마다 기획·개발·아트 세션을 확인해 승인 요청은 대리 결정하고, 멈춘 팀에 다음 작업을 지시하고, 우정만 결정할 일은 푸시 알림으로 부른다
  - `nightmare-teddy-resume-after-limit`: 5시간 사용 한도가 리셋되면(14:19) 세 팀에 중단 지점부터 재개하라고 지시한다
  - 정의 원본: `C:\Users\28\.claude\scheduled-tasks\<이름>\SKILL.md`. 이 세션들은 사람이 쓴 요청이 아니라서 `prompts-claude-all.md`(286개)에서 빠져 있다. 결과는 토큰 급증 → 12/03 하네스 중지로 이어졌다(위 항목).
- **기획 피벗**: 색 조합 퍼즐(ver1·2) → "혁신 주제를 버리고 그냥 우리가 재밌는 게임 만들기로 했어" → 곰인형 전기톱(ver3) → Codex에게 "전기톱 액션이라는 컨셉을 아예 버리고 건슈팅 장르로 변경하는거야. 마우스 커서 위치로 슈팅하는거고, 반동/타격감/이펙트 연출이 중요해."
- **배경 원근 수정 7번** (`slides/ai-bg.html`, `images/bg_before.png`→`bg_after.png`)
- **타이틀 곰 재색칠** (`slides/ai-teddy.html`, `images/teddy_brown.png`→`teddy_pink.png`→`teddy.png`)
- **버그: 증상 말하면 AI가 원인 찾기** (`slides/ai-bugs.html`, `images/boss_hit.png`)
- **AI 자체 캡처 검증** (`slides/ai-verify.html`, `images/gate_closed/mid/open.png`)
- **연속 스테이지 연출 설계**: superpowers 스킬로 설계 → 계획 → 구현 (`docs/superpowers/specs/2026-12-03-continuous-stage-transition-design.md`, `plans/...`). 프롬프트: "맵 자체를 이어두고, 문이 열렸을때 다음 장소로 넘어가는 연출이 필요해. ... 오른쪽 대각선 위 방향으로 계속 올라가서 보스를 조우한다는 컨셉"

---

## 원본 자료 위치 (더 필요할 때)
- 내가 Claude에게 한 요청 전체(시간순, 중복 제거, API 키 가림): `docs/presentation/sources/prompts-claude-all.md` (286개)
- Claude 세션 원본: `C:\Users\28\.claude\projects\C--Users-28-Documents-GitHub-AI-Unity-InnovationGameJam-2026\*.jsonl` (80개, 289MB)
- Codex 세션 원본: `C:\Users\28\.codex\sessions\2026\12\0[2-4]\*.jsonl` — 8방향 작업은 `rollout-2026-12-02T18-53-26-*.jsonl`
- 파일 변경 자동 기록: `docs/ai-usage-log.md` / git 로그 249커밋 (`<필드> | 내용`)
- 노션 "AI 활용 내역서 (작성 중)": https://app.notion.com/p/42a6c921e70a81cc8391f36d47a95855 (12/02 초안, 사운드 항목 등 오래됨)
- 검증 캡처: `Logs/*.png` (git 제외, 로컬만)

## 주의
- 세션 원본에는 ElevenLabs API 키가 평문으로 있다. 슬라이드·내역서에 원본 대화를 붙일 때 키가 보이지 않게 한다(`prompts-claude-all.md`는 가려 둠). 키 재발급 권장.
- 혁신 페이지 초안은 Claude가 쓴 것이다. 우정 확인 전 확정 아님.
