# development 인수인계

마지막 갱신: 12/02 17:15 (개발 팀장 3차 세션)

## 하던 일과 중단 지점

- 진행 중인 작업 없음. D-03·D-04 끝, 기획 검수 요청(m-012 → P-04). 노션 테스크 "D-03·D-04 배터리 드랍·줍기 + 방 진행 (방 1)" 완료.
- 이전 완료: 이동·대시, 3단 콤보, 차징 찌르기·배터리·포획, D-01 체력·피격·사망, D-02 몬스터 이동 AI (P-03 검수 통과 m-010).
- **D-03 (424e95c)**: `Combat/BatteryPickup`(`Drop(amount, from, battery)`, `Step(dt)`, 바닥 거리 판정: 끌어당김 2.0·속도 8, 줍기 0.6, 가득이면 무시, 낙하 0.3초 중 무시, 줍으면 Destroy) + `Enemies/EnemyBatteryDrop`(Died 구독). 프리팹 `02.Prefab/Effects/BatteryPickup.prefab`, 몬스터 프리팹 3종에 연결.
- **D-04 (4e3fa91)**: `Core/RoomController`(Wave[]→SpawnEntry(data, point, Normal/Hidden/Popped), 이벤트 `OnRemainingChanged(int)`·`OnWaveStarted(int)`·`OnRoomCleared`, `RoomName`, `Remaining`, `Cleared`), `Core/ExitDoor`(`Open()`, `Passed`), `Core/GameSession`(static), `Core/SceneFlow`(`SceneFlow.Load(scene, color, fade)`, `IsBusy`, 자동 생성). `EnemyData.prefab` 필드(6개 연결), `AmbushDasher.SetStartHidden(bool)`.
  - 씬 `01.Scene/Room1_Entrance.unity` (Sandbox 복사: 카메라·CM Follow·Room_Diamond 32타일·Player (0,−5.6)), ExitDoor (7.2,3.6)·문 (8,4), RoomController (0,0) + SP_W1_01~04, SP_W2_01~05. 빌드 설정 = Room1_Entrance만.
  - 플레이 모드 검증 완료 (웨이브 2개 → 파랑 배터리 2개 → 클리어·문 열림 → 통과 시 GameSession 저장, Room2_Hall 없어 경고).

## 다음 할 일 (TASK_QUEUE 순서)

1. **D-05 HUD** (문서 10): 체력 하트(`PlayerHealth.OnChanged`), 배터리 10칸(`PlayerBattery.OnChanged`/`OnEmptyAttempt`, 문서 05 §7-3), 방 이름 배너 2초(`RoomController.RoomName`, 지금 TODO), 방 1 조작 안내(문서 08 §6-5: 입장 / `OnWaveStarted(0)` / 첫 배터리 줍기 — 줍기 이벤트가 아직 없음, `PlayerBattery.OnChanged` 증가로 판단하거나 BatteryPickup에 static 이벤트 추가), 남은 적(`OnRemainingChanged`). UI 리소스 `05.Art/UI/ui_battery_cell|frame.png` 있음.
2. D-06 타이틀·게임오버·엔딩 (SceneFlow·GameSession 이미 있음. 빌드 씬 순서 0 Title로 다시 맞출 것).
3. D-07 아트 연동 — A-01 끝남(m-011): `04.Data/SpriteSets/Anim_*.asset` 8개. charge 마지막 2프레임 루프는 코드에서.
4. D-08 방 2~4: Room1_Entrance를 복사해 Room_Diamond 크기·SP 좌표만 바꾸면 됨(문서 08 §6-1·6-3). 빌드 설정에 추가.

## 미커밋·미연결

- 미커밋: 없음 (`ProjectSettings/SceneTemplateSettings.json`, `docs/ai-usage-log.md`는 그대로 둔다).
- 미연결: 문 열림 sfx·줍기 sfx/번개(D-11, 코드에 TODO), 솜 구름 스폰 연출, 처치 슬로 외 타격감(D-10), 카메라 Confiner(방 크기 마름모), 바닥 단색 스프라이트(Room1에서 Sandbox GridLine을 지웠음 — A-02 타일맵이 대체).
- 깜짝 상자 Normal 스폰 = 숨은 상태로 시작(해석, m-012에 적음).

## 주의할 점

- **MCP에서 씬을 Additive로 열고 오브젝트를 만들 때는 먼저 `SceneManager.SetActiveScene(그 씬)`** — 안 하면 활성 씬(Sandbox)에 생긴다. 끝나면 활성 씬을 되돌리고 닫는다.
- **플레이 모드 테스트**: `EditorSceneManager.playModeStartScene = Room1` + `EditorApplication.isPlaying = true` → 다음 RunCommand들에서 상태 읽기·`enemy.TakeDamage(new DamageInfo(999, ...))`로 처치 → `isPlaying = false; playModeStartScene = null`. 현재 열린 씬(Sandbox)은 건드리지 않는다.
- MCP RunCommand: Error 로그가 하나라도 나오면 결과 대신 오류를 돌려주지만 실행은 된 것. 결과는 로그나 scratchpad 파일로. 반사 금지. `FindObjectsByType(FindObjectsSortMode)`는 폐기 경고 → `FindObjectsByType<T>()`.
- 에디트 모드 시뮬 순서·적 생성 순서는 이전과 같음 (Awake SendMessage, `Physics2D.SyncTransforms()`, 트리거 콜백 없음).
- 에디터 도메인 리로드 꺼짐 → static은 `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`로 초기화 (GameSession·SceneFlow 그렇게 함).
- `python`은 스토어 스텁. 파일 편집은 Edit 도구나 sed.
- 커밋에는 자기 파일만. 05.Art·08.Audio·Editor/ArtSpecValidator·SpriteAnimationSetBuilder 등은 art 몫.
