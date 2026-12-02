# art 인수인계

마지막 갱신: 12-02

## 네 방 배경

- 우정 요청으로 ImageGen 내장 도구에 방마다 프롬프트를 한 번씩 제출했다. 생성 결과의 바닥 앞쪽 꼭짓점과 양옆 꼭짓점을 재어 2:1 비율로 조정하고 알파가 있는 PNG 네 장을 저장했다.
- 경로는 `Assets/_Project/05.Art/Tiles/RoomBackgrounds/`이다. Unity는 PPU 32, Point, 중앙 피벗으로 읽고 아래 Y 좌표에 배치하면 바닥 중앙이 월드 원점과 맞는다.

| 파일 | 이미지 크기 | 바닥 크기 (월드 유닛) | 배치 Y |
|---|---|---|---:|
| Stage1.png | 1040×854 | 32×16 | 4.75 |
| Stage2.png | 1168×978 | 36×18 | 5.4375 |
| Stage3.png | 1104×884 | 34×17 | 4.625 |
| Boss.png | 1104×668 | 34×17 | 1.5 |

- 투명 여백과 바닥을 검사했다. 보스방 뒷벽 장식과 왕좌가 바닥 쪽으로 들어오며, 왕좌 앞단은 월드 Y 약 3에 있다. 새장에 갇힌 아이는 별도 스프라이트를 사용한다.
- 씬 배치와 Unity 검증은 개발 팀장이 맡았다. 기존 토막 타일과 혜빈 리소스에는 변경이 없다.

### ImageGen 프롬프트

공통 프롬프트

> Use case: stylized-concept. Game environment asset for Unity, original Nightmare Teddy game, polished 32-bit era handcrafted pixel art, clear clustered square pixels and hard-edged crisp colors. Wide composition. Entire freestanding isometric floor is a mathematically perfect left-right symmetrical 2:1 rhombus, width exactly twice its height, straight edges with 2 pixels horizontal for every 1 vertical. Left and right floor tips at same Y, centered. Align walls to the two back diagonal edges only; front two edges totally open and fully readable with slim exposed fascia. Entire silhouette contained with modest padding on all sides, never crop any tip. Large floor with a very simple dark desaturated low-contrast patterned material, no obstructions, players and monsters will be drawn above. All props are placed on or integrated into short far walls. Tile and prop visibility comes from restrained warm/cool pixel lighting; no bloom or realism. Transparent surrounding exterior, true alpha. No characters, text, logos, UI, or scenery beyond this room.

- **Stage 1** — Ominous toy-soldier barracks/parade room in deep muted plum and violet, with a chipped armor display, worn parade stripe, scuffed weapon rack, and one closed locked door on the right back wall. Internal props are scaled to read against the 48×48 player sprite; room canvas and floor dimensions remain unchanged. No live enemy sprites; enemies are separate assets.
- **Stage 2** — An eerie jack-in-the-box play hall with rich muted plum and brown wood parquet and faded yellow stripes, violet and dark golden upholstered wall panels, springs and toy box ornament built into rear wall alcoves, faint amber lights.
- **Stage 3** — A haunted porcelain doll tower chamber. Dark muted teal-gray stone floor with subdued ivory and gold inlay, cold lavender shadows, aged off-white porcelain rear wall panels, ornamental gilt seams and tall narrow pointed windows.
- **Boss** — Nightmare Toy King's imposing toy-castle throne room. Muted charcoal-burgundy blackstone floor and dim red geometric carpet pattern integrated flush with floor, blackened tall rear walls with tarnished gold crown reliefs, empty toy throne recessed in the rear apex, subdued crimson accent lamps.

## 플레이어 전투 프로토타입

- 사용자 시안의 분홍·보라 패치워크, 단추 눈, 바느질과 더 긴 톱니를 임시 플레이어 PNG 21장(87프레임)에 반영했다.
- 베기 1타 가로 궤적, 2타 되베기, 3타 내리찍기와 솜 파편, 차징·찌르기의 발광·불꽃을 구분했다. PlayerVisual이 기존 Anim_Teddy를 FSM과 판정 시간에 맞춰 재생한다.
- 기존 PNG 경로, .meta GUID, 48×48 셀, PPU 32, 발밑 중앙 피벗, SE·NE 및 좌우 반전 규칙을 유지했다. 혜빈 아트 교체 시 이 규격과 프레임 순서를 맞춘다.
- 확인: 전체 PNG 크기·투명도·프레임 ID, Anim_Teddy·Player 프리팹 참조, C# 컴파일. 개발 팀장의 마우스 조준 변경과 같은 워킹트리에 있다.

- 열린 Unity 방 1 Play Mode에서 실제 Input System 경로로 1·2·3타, 차징과 연속 찌르기 2회, Idle 복귀 및 배터리 30→10을 확인했다. Game View에서 5가지 자세를 비교했다.

## 하던 일과 중단 지점

- **A-01 완료.** `Assets/_Project/03.Script/Editor/SpriteAnimationSetBuilder.cs`
  - 메뉴 Nightmare Teddy > Art > `Build Animation Sets`. MCP·배치에서는 `NightmareTeddy.Editor.SpriteAnimationSetBuilder.Build()` (경고 수 반환).
  - 05.Art/Player·Enemies·Boss 바로 아래(하위 폴더 제외)의 `<접두어>_<애니>[_SE|_NE]` 파일을 묶어 `04.Data/SpriteSets/Anim_<세트>.asset` 8개 생성·갱신. 스프라이트는 이름 끝 번호 순.
  - 기존 에셋은 GUID 유지, 손으로 바꾼 fps·loop 유지. 새 클립은 fps 10(문서 14에 fps 없음), loop는 idle/walk/run/aim/rest/hidden.
  - 경고: 스프라이트 0개(슬라이스 안 됨), NE만 있음, SE·NE 프레임 수 불일치.
  - 검증(MCP): 경고 0, 클립·프레임 수 문서 14와 일치, 재실행 GUID 동일, walk _0.._5 순서, dead NE→SE 대체 확인.
- 중단 지점: 진행 중인 작업 없음. MESSAGE_BUS m-011로 development에 알림(D-07 진행 가능).

## 다음 할 일

1. **A-02 방 타일맵** — 시작 전에 development STATUS "씬 사용 중" 확인, 내 STATUS에 표시. 운영 m-009 한도 결정 확인.
2. A-04 혜빈 교체: `git fetch origin` → `git log --oneline woo..origin/bin` (12/02 14:55 0건). 받으면 `Validate _Incoming Only` → 옮기고 슬라이스 → **Build Animation Sets 재실행**.

## 미커밋·미연결

- 미커밋: 없음 (내 파일 기준). docs/ai-usage-log.md, ProjectSettings/SceneTemplateSettings.json은 다른 세션·훅 것이라 커밋하지 않음.
- 노션 테스크 "애니메이션 세트 에셋 자동 생성 (A-01)" 완료.

## 주의할 점

- charge는 m-005대로 loop=false. 문서 14의 "마지막 2프레임 루프"는 애니메이터(development) 몫 — m-011에 적어 둠.
- Unity MCP `RunCommand`에서 Assets에 `DeleteAsset`·`File.WriteAllBytes`는 거절됨. `CreateAsset`·SerializedObject 수정은 동작함(이번에 확인).
- 규격이 바뀌면 docs/art-placeholders.md, ArtSpecValidator `BuildSpecs()`, SpriteStripSlicer `FrameWidths` 세 곳을 같이 고친다. 새 캐릭터 접두어가 생기면 SpriteAnimationSetBuilder `Sets`도.
- 혜빈 파일은 고치지 말고 운영 팀장에게. PowerShell 5.1, 한글 .ps1은 UTF-8 BOM. Python 없음.

