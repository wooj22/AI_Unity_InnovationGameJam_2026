# development 인수인계

마지막 갱신: 12-02 23:15 (Claude 개발 팀장, D-09)

## D-09 보스 (187808f, local/woo-editor, 푸시 안 함)

- `Enemies/BossController.cs` (새 파일, Enemy 미사용 — Enemy/ChaseMover/AmbushDasher는 우정 미커밋 변경 때문에 손대지 않음): IDamageable. 상태 Waiting → Intro(1.5초, 무적·정지) → Chase(0.25초마다 8방향 스냅, 속도 1.2, 몸통 데미지 2) ↔ Summon(1.0초 정지 후 소환) → Dying → Dead. 문서 07 §7.
  - 소환: Intro 끝 3초 뒤 첫 소환, 이후 8초. 회차 ① R×3 ② R×2+B ③ Y×2(튀어나옴) ④ R×2+B 반복(인스펙터 `rounds`). 부하 8 이상이면 회차 유지한 채 건너뜀. 지점 6곳을 플레이어와 바닥 거리 먼 순.
  - 후반: 체력 ≤ 50% 순간 한 번, 속도 1.5·간격 5초(남은 타이머도 5초로), 빨간 번쩍 + 강한 흔들림(`CombatEffects.Hit(lethal:true)`), `OnPhase2` → `BossBar.FlashPhase`.
  - 처치: 플레이어 무적·입력 막기, timeScale 0.3 실시간 1.5초, 부하 동시 처치(배터리 드랍 끔), 큰 분출(`CombatEffects.Death(player:true)`), `OnDefeated` → `BossBar.Hide`, 2초 뒤 `SceneFlow.Load("Ending", 하양 1초)` — Ending 씬은 아직 없어 경고만 뜬다(종료 화면 기획 중).
  - 몸통 데미지: 자식 `Contact` 트리거 콜백이 Rigidbody 루트로 전달되는 걸 BossController가 받는다.
  - HUD: 인트로 순간 `RoomHud.BossBar`에 `OnIntroStart/OnHealthChanged/OnPhase2/OnDefeated`를 묶는다. `room.OnEntered`는 RoomController.Start에서 바로 올 수 있어 **Awake에서 구독**(Start 구독 시 인트로가 안 시작되는 버그 있었음).
  - 표시: Anim_Boss walk/summon/dead 프레임 재생, SE·NE+반전. 피격 하양·후반 빨강 틴트(기본 0.85 회색).
- `RoomController.SpawnSummon(data, pos, popped)` 추가: 피격·사망 연출은 일반과 같고 남은 적 수엔 안 들어감, 플레이어 사망 후엔 안 냄.
- `04.Data/Enemies/Boss_ToyKing.asset` (체력 1200, 속도 1.2, 몸통 2, 반지름 0.8, 질량 50, Anim_Boss), `02.Prefab/Boss/Boss.prefab` (Enemy 레이어, RB 50, 몸 원 0.8, Contact 0.85), Room4_Boss `SP_Boss`에 배치·소환 지점 6개·RoomController·RoomHud 연결.
- **검증 (Room4_Boss Play Mode, MCP)**: 인트로→추적·보스 바 표시, 플레이어→보스 레이캐스트(Enemy+Wall)가 BossController(IDamageable)에 맞음, 3초 뒤 1회차 3마리(남은 적 0 유지), 몸통 데미지로 플레이어 체력 감소 → 사망 시 Stage 1로 재시작, 600 데미지에서 후반 전환·타이머 7.36→5.00, 바 채움 0.4975(597/1200), 처치 시 Dying·timeScale 0.3·부하 8마리 동시 처치·입력 꺼짐, 코루틴 끝까지 진행(Ending 경고). 실제 마우스 사격으로 잡는 플레이는 안 해 봄.
- 확인 필요(운영/우정): **보스 체력 1200은 체인톱 시절 값**. 기관총 3뎀×10발/초·50발+1.5초 장전이면 순수 사격 약 52초. 문서 07의 2~3분 전투엔 맞지만 건슈팅 일반 몹 체력(3~12)과 비교해 조정할지 결정 필요 → `Boss_ToyKing.maxHealth`만 바꾸면 됨.
- MCP 팁: 에디터가 백그라운드면 Play Mode 시간이 멈춘다 → Play 진입 후 첫 명령에서 `Application.runInBackground = true`(런타임만, PlayerSettings 안 바꿈).

## 건슈팅 기관총 재장전

- `coho` 워크스페이스에 50발 탄창과 R 재장전을 적용했다. 기본 장전 시간은 1.5초다. `WeaponMagazine`을 다른 무기에서도 사용할 수 있고, HUD에 잔탄과 장전 상태가 표시된다.
- 방 이동은 잔탄을 보존하고 새 게임은 탄창을 채운다. 장전 중 방 전환이 시작되면 잔탄만 이어받는다.
- Unity 6000.6.11f1 Play Mode 검증 16개를 통과했다. Input System 키보드·마우스 이벤트, 50발 소진, 중복 재장전 입력, 클릭 유지 시 사격 재개, 실제 Stage 2 전환 및 새 게임 탄창 초기화를 확인했다.
- [Notion 개발 테스크](https://app.notion.com/p/42a6c921e70a817385d1eb16014594e3). `coho`의 재장전 커밋에 코드와 검증 기록을 함께 남겼다.

## 맵 배경과 방 씬

- 우정 요청으로 아트 어시스트가 ImageGen 배경 4종을 제작했다. `05.Art/Tiles/RoomBackgrounds/`의 투명 PNG를 Stage 1~3, Boss 각각의 `Room Background`에 Floor/PPU 32/Point로 연결했다. 프롬프트와 위치는 art HANDOFF에 있다.
- `Room2_Hall`, `Room3_Tower`, `Room4_Boss`를 추가하고 빌드 순서를 등록했다. Stage 2는 노랑·보라 상자 15체, Stage 3은 흰색·금색 인형 14체를 문서 08의 두 웨이브로 배치했다.
- Boss에 새장, 보스 시작점과 소환 지점 6개를 배치했다. 왕좌와 기둥이 바닥 안쪽까지 들어오는 그림에 맞춰 뒷벽 충돌 경계와 스폰을 보정했다. D-09 보스 컴포넌트와 클리어 처리가 필요하다.
- Unity 6000.6.11f1에서 네 씬의 프리뷰 로드, 스프라이트·픽셀 설정·Floor 정렬·충돌 경계·플레이어·출구·총 38개 웨이브 항목 참조를 확인했다. 검증용 에디터 스크립트를 제거했다. 연속 플레이는 미검증이다.
- 기존 Stage 1과 RoomController의 미커밋 개발 변경을 보존했다. 이번 작업은 같은 워킹트리에 있으며 커밋 대기다.

## 하던 일과 중단 지점

- **D-06 완료(미커밋)**. Stage 1 실제 Play Mode에서 두 번 연속 사망 후 0.5배속 실시간 1초, 쓰러짐 및 솜 24개, 적과 입력 정지, 검은 페이드, 새 씬 핸들·같은 입구·체력 5/배터리 30·웨이브/문/튜토리얼 초기화와 입력 복구를 검증했다(31개). Notion https://app.notion.com/p/4296c921e70a81dcba3bebccc374b8de.

- **우클릭 차징 마우스 조준 구현 및 Unity Room1 검증 완료(미커밋)**. 실제 Input System 우클릭과 커서 변경, 차징·윙·간격 실제 스프라이트와 좌반전, 연속 3윙 및 배터리 30→20→10→0, 실제 Rigidbody 포획 자리·해제 넉백·첫 윙 전진, 줍기 안내 등 30개 통과. 이전 렌더러 문제는 최신 Anim_Teddy 직접 연결과 LateUpdate 이후 독립 검증에서 재현되지 않았다. Notion https://app.notion.com/p/42a6c921e70a8150b1f4c085fc889422.

- **좌클릭 베기 마우스 조준 완료(미커밋)**. Notion 02·04·13·15 기준으로 `AimPosition` 마우스 바인딩 → 카메라 XY 평면 → 바닥 벡터를 각 타의 선딜에서 읽는다. 예약 입력은 실제 진입 시점에 샘플링한다. `SlashState.VisualFacing`·`Elapsed`는 베기 렌더링에만 전달하며 기존 이동 Facing은 그대로 차징과 대시에서 쓴다. Stage 1은 `마우스로 조준 / 좌클릭: 3단 베기`를 표시한다.
- Unity 방 1에서 실제 Input System 큐 이벤트로 21개 검증을 통과했다. 1·2타 부채꼴과 전진, 예약 시점과 실제 첫 선딜의 차이, 3타 겹침 폴백과 원 판정, 실제 방향 스프라이트, 우클릭 윙과 배터리, 대시와 방 1 문구를 확인했다. 1회성 에디터 probe는 제거했다. Notion https://app.notion.com/p/42a6c921e70a81559eeac9430587e68d.

- D-05 HUD 완료. Unity 6000.6.11f1 방 1 Play Mode에서 실제 아트와 한글, 체력·배터리, 배터리 줍기, 입장·웨이브·줍기 안내, 출구 화살표 2프레임을 검증했다. 우정 플레이 테스트는 대기.
- `UI/RoomHud.cs`는 방 1의 `RoomController`에 연결했다. 새 방에 씬을 복제할 때 `roomIndex`, `roomName`과 스폰만 각 방에 맞춘다. 방 번호 4에서는 일반 문패와 조작 안내가 숨겨지고 `RoomHud.BossBar`를 통해 보스 HUD를 제어한다. `Show(string)`, `SetHealth(float,float)`, `FlashPhase()`, `Hide()`를 D-09의 보스 이벤트에 연결할 것. Play Mode 임시 방 4 객체에서만 모의 확인했다.
- D-05 Notion 테스크: https://app.notion.com/p/4296c921e70a81a897e6edf6ff2251e6. 개발 리소스 커밋: 3590237.
- 이전 완료: 이동·대시, 3단 콤보, 차징 찌르기·배터리·포획, D-01·D-02(기획 검수 m-010), D-03 배터리 드랍·줍기 424e95c, D-04 방 진행 4e3fa91(기획 검수 요청 m-012).

## 다음 할 일

1. 우정의 방 1 플레이 테스트 확인. 제목·보스 처치 후 종료 화면은 최신 기획 확정 상태를 확인한다.
2. D-07 아트 연동. A-01의 `04.Data/SpriteSets/Anim_*.asset` 8개 사용. 차징 마지막 2프레임 루프는 코드 쪽.
3. D-08은 방 1을 복제해 최신 문서 08의 일반 Stage별 동일 몬스터 종류 2타입 배치에 맞춘다. 빌드 설정에 씬을 추가한다.
4. D-09에서 실제 보스 컨트롤러와 HUD 이벤트를 연결한다.

## 미커밋·미연결

- HUD 글꼴은 공식 Galmuri11 번들과 UGUI Text 사용. 초상·금속 프레임·문패·보스 이름판은 임시 아트.
- 방 1 다음 장면, 실제 보스 컨트롤러, D-11 문·배터리 효과음, D-10 타격감은 후속 작업.
- 공유 중인 `CLAUDE.md`, 기존 하네스·작업 로그 변경과 `ProjectSettings/SceneTemplateSettings.json`을 개발 커밋에 넣지 않았다.

## 주의할 점

- Unity MCP 릴레이 stdio는 초기화되지만 에디터 named pipe가 연결을 거부했다. D-05는 열린 Unity 에디터와 임시 Play Mode 검증 스크립트로 검사했다. 임시 스크립트는 제거했다. 실행 시 본 기존 URP `TraceRenderingLayerMask` 패키지 메시지는 HUD에서 발생한 것이 아니다.
- 씬을 Additive로 열어 오브젝트를 만들기 전 `SceneManager.SetActiveScene`을 맞춘다. 에디터 도메인 리로드가 꺼져 있으므로 런타임 static 초기화를 확인한다.
