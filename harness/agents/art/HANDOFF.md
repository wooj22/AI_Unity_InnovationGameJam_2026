# art 인수인계

마지막 갱신: 12/02 15:45 (아트 어시스트 1차 세션 종료, 교대. m-005 반영)

## 하던 일과 중단 지점

- 문서 14·12의 **임시 리소스는 전부 만들어 woo에 푸시했다.** 목록·규격의 원본은 [docs/art-placeholders.md](../../../docs/art-placeholders.md).
  - 곰인형 21장 / 몬스터 24 / 보스 5 / 타일 34 (벽 32×48 칸, 4cb7343) / 이펙트 18 / UI 12 / 장식 5 (5f3bfcd, 60d532f)
  - 사운드 26 (BGM 4 + SFX 22, 3c56cf0 / meta 0fc1353), 슬라이스 meta ae4b621
- 생성기: `tools/placeholder-art/` (`_common.ps1` + gen_teddy_soldier / gen_tiles / gen_enemies_boss / gen_items_fx / gen_ui / gen_deco / gen_audio). 모두 `-ArtRoot` / `-AudioRoot` 인자를 받는다.
- 슬라이서: `Assets/_Project/03.Script/Editor/SpriteStripSlicer.cs` (메뉴 Nightmare Teddy > Art > Slice All Character Strips). 파일명 접두어 → 프레임 폭·피벗 표(`FrameWidths`). 표에 없는 이름은 Tiles/UI만 Single로, 나머지는 건너뛴다.
- 중단 지점: 플랜 점검 대기 중이었다. 진행 중인 작업 없음.

## 다음 할 일 (TASK_QUEUE 순서)

1. **A-03 혜빈 리소스 검증 도구** — 에디터 메뉴 하나. `05.Art/` (와 `_Incoming/`)의 PNG를 읽어 파일 이름이 art-placeholders 규격에 있는지, 높이·프레임 폭 배수·프레임 수(예: teddy run 6)가 맞는지 비교해 콘솔에 표로 찍는다. 규격 표는 SpriteStripSlicer의 `FrameWidths`와 같은 곳에 두거나 그걸 재사용한다. `Editor/` 폴더, 네임스페이스 `NightmareTeddy.Editor`.
2. **A-01 애니메이션 세트** — Animator·클립은 안 만든다. DirectionalSpriteAnimator가 `<file>_<i>` 스프라이트를 이름 순서로 재생하고, 그 스프라이트는 이미 다 잘려 있다. **형식 확정됨 — MESSAGE_BUS m-005** (`03.Script/Core/SpriteAnimationSet.cs`, 에셋 8개 `04.Data/SpriteSets/Anim_<…>.asset`, clips = {name, fps, loop, se[], ne[]}). 규칙은 m-005 그대로 따른다. 파일 이름에서 자동 생성하는 에디터 메뉴로 만들면 혜빈 교체 때 다시 돌리기만 하면 된다.
3. **A-02 방 타일맵** — 방 1(입구)부터. 바닥 `tile_entrance_floor_1..3`, 앞 테두리 `_edge_SW/SE`, 뒷벽 `_wall_NW/NE/wallcorner` (32×48, 피벗 0.5, 8/48), 문 `door_exit_*`은 스프라이트. 시작 전에 STATUS에 "씬 사용 중: <씬>"을 적고 development와 겹치지 않게 한다.
4. A-04 혜빈 교체: 작업 시작·마무리마다 `git fetch origin` → `git log woo..origin/bin`. (12/02 기준 bin 새 커밋 0건)

## 미커밋·미연결

- 미커밋: 없음 (내 파일 기준).
- 사운드 임포트 설정(BGM Streaming, SFX Force To Mono)은 .meta 텍스트로 고쳤고 에디터에서 눈으로 확인하지는 않았다.
- 사운드는 아직 SoundLibrary 등 코드에 연결되지 않았다 (D-11, development 담당).

## 주의할 점

- **혜빈 교체 위험**
  - 프레임 수가 임시와 다르면(예: run 8 vs 6) 코드 쪽 프레임 기대가 달라질 수 있다. 검증 도구로 먼저 본다.
  - 캔버스 크기나 발 위치가 다르면 피벗(발밑 중앙)이 어긋난다. 슬라이서 표의 폭·피벗을 맞춰야 한다.
  - 파일 이름이 규격과 다르면 슬라이서가 **조용히 건너뛴다.** 이름부터 확인.
  - BGM은 임시가 .wav, 문서 12는 .ogg다. .ogg가 오면 다른 파일이므로 SoundLibrary 참조를 새 파일로 바꾼다 (같은 이름 덮어쓰기로 GUID 유지 불가).
  - 낱장 프레임·고해상도 원본으로 오면 스트립 변환이 필요하다. 혜빈의 파일은 고치지 말고 운영 팀장에게 알린다.
- 교체 절차: `git fetch origin` → `git log woo..origin/bin` → woo에서 `git merge origin/bin` (브랜치 전환 금지) → `_Incoming/<분류>/` 파일을 제자리로 옮김(같은 이름이면 기존 .meta GUID 유지) → SliceAll (Unity MCP 쥔 세션에 요청) → art-placeholders.md 표 `교체 완료` + 날짜 → 커밋 본문에 혜빈 커밋의 AI 활용 내역.
- Unity MCP는 한 번에 한 세션. 지금까지 슬라이스는 개발 팀장·운영 팀장이 MCP로 대행했다.
- 생성기는 PowerShell 5.1 + System.Drawing. 한글이 들어간 .ps1은 **UTF-8 BOM**으로 저장해야 파싱된다. Python·ffmpeg 없음.
- `tools/placeholder-art/_staging/`은 gitignore된 작업 폴더 (Assets 밖에서 먼저 만들고 복사할 때 씀).
- PowerShell은 변수 이름 대소문자를 구분하지 않는다 (`$outline` 인자가 전역 `$OUTLINE`을 가린 적 있음).
- 혜빈의 작업물은 덮어쓰거나 지우지 않는다. 남의 미커밋 변경도 건드리지 않는다.
