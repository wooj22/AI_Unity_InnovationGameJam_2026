# art 인수인계

마지막 갱신: 12/02 16:10 (아트 어시스트 2차 세션 종료, 교대)

## 하던 일과 중단 지점

- **A-03 완료.** `Assets/_Project/03.Script/Editor/ArtSpecValidator.cs`
  - 메뉴 Nightmare Teddy > Art > `Validate All Art (spec check)` / `Validate _Incoming Only`. MCP·배치에서는 `NightmareTeddy.Editor.ArtSpecValidator.Run(bool includeMain)` (오류 수 반환).
  - 검사: 규격에 없는 이름(대소문자만 다르면 바른 이름 제시), 폴더, 높이, 프레임 폭 배수, 프레임 수, 임포트 설정(Sprite/PPU 32/Point/무압축/밉맵 끔), 슬라이스 수(05.Art 본 폴더만), SpriteStripSlicer 표 폭과 규격 일치, 본 폴더에 빠진 파일.
  - 규격 표는 코드 `BuildSpecs()` (docs/art-placeholders.md와 같은 내용). 결과는 콘솔 + `Logs/art-spec-report.txt`.
  - SpriteStripSlicer에 `GetFrameWidth(name)` 공개 함수 추가(교차 확인용, 동작 변화 없음).
  - 검증: MCP로 실행 → 현재 119개 OK/오류 0. `_Incoming`에 불량 5종(프레임 8개, 대소문자, 모르는 이름, 폭 100, 폴더 틀림)을 넣어 모두 검출 확인 후 삭제.
- 중단 지점: 진행 중인 작업 없음.

## 다음 할 일

1. **A-01 애니메이션 세트** — 형식은 MESSAGE_BUS **m-005**(development). `03.Script/Core/SpriteAnimationSet.cs`가 16:10 기준 **development 미커밋**이다. 커밋된 걸 확인하고 시작(미커밋 파일에 의존하는 도구를 먼저 커밋하면 그 커밋은 컴파일 안 됨).
   - 추천: 에디터 메뉴로 파일 이름에서 8개 세트(`04.Data/SpriteSets/Anim_<Teddy|SoldierRed|SoldierBlue|JackBoxYellow|JackBoxPurple|DollWhite|DollGold|Boss>.asset`) 자동 생성. ArtSpecValidator `BuildSpecs()`의 이름 목록을 재사용할 수 있다. 혜빈 교체 후 다시 돌리면 갱신되게.
   - fps는 문서 14 값(노션), 없으면 10. loop: idle/walk/run/aim/rest/hidden. 단방향(dead/hidden/pop/summon)은 se만.
2. **A-02 방 타일맵** — 시작 전에 development STATUS "씬 사용 중" 확인, 내 STATUS에 표시.
3. A-04 혜빈 교체: 시작·마무리마다 `git fetch origin` → `git log --oneline woo..origin/bin`. 받으면 먼저 `Validate _Incoming Only`.

## 미커밋·미연결

- 미커밋: 없음 (내 파일 기준). MESSAGE_BUS.jsonl의 미커밋 줄(m-005~007)은 다른 세션 것이라 건드리지 않았다.
- 노션 테스크 "혜빈 리소스 검증 도구" 기록 (완료).

## 주의할 점

- Unity MCP `RunCommand`에서 `AssetDatabase.DeleteAsset`·`File.WriteAllBytes`를 Assets에 쓰면 "User interactions are not supported"로 거절됐다. 파일 생성·삭제는 PowerShell로 하고 MCP에서는 `AssetDatabase.Refresh()`만.
- 규격이 바뀌면 docs/art-placeholders.md, ArtSpecValidator `BuildSpecs()`, SpriteStripSlicer `FrameWidths` 세 곳을 같이 고친다.
- 이전 HANDOFF의 혜빈 교체 위험(프레임 수·피벗·이름·BGM .ogg·낱장 프레임)은 그대로 유효. 혜빈 파일은 고치지 말고 운영 팀장에게.
- PowerShell 5.1, 한글 .ps1은 UTF-8 BOM. Python 없음.
