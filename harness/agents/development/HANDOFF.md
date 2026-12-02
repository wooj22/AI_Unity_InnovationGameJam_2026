# development 인수인계

마지막 갱신: 12/02 16:30 (개발 팀장 2차 세션, 교대 전)

## 하던 일과 중단 지점

- 진행 중인 작업 없음. D-01·D-02 끝, 기획 검수 대기(m-008 → P-03).
- 완료 (woo, 노션 테스크 "D-01·D-02 체력·피격·사망 + 몬스터 이동 AI" 완료):
  - 이전: 이동·대시(8be3623), 3단 콤보(434c9cb), 차징 찌르기·배터리·포획(5796597, 검수 통과 m-007), 폴더(81e82b1)
  - **D-01**: `PlayerHealth`(체력 5, `TakeDamage(int, Vector2 from)`→bool, 무적 1.0 deltaTime, `IsBlinking`, `OnChanged/Damaged/Died`, `Set(int)`), `HurtState`(0.2초, 바닥 1.0 넉백), `DeadState`(입력 끔), `PlayerController.ForceState` = `EndWingSequence(next)` + `Combo.Break()`, `PlayerInputReader.SetEnabled/Enabled`, `PlayerVisual` 피격 깜빡임.
  - **D-02**: `03.Script/Enemies/` — `EnemyData`(SO), `Enemy`(IDamageable+ICapturable, 등장 0.5·피격 경직 0.15·넉백 0.12초 MovePosition·해제 경직, `CanAct`/`ContactActive`, 이벤트 `Damaged/CaptureBegan/CaptureEnded/Died`, `Init(data)`, `SetTarget`, `SkipSpawn`), `ChaseMover`, `AmbushDasher`(Hidden→Pop→Aim→Dash→Rest, wallLayers=Wall), `EnemyContactDamage`(자식 Contact, Stay/Enter).
  - 에셋: `04.Data/Enemies/Enemy_*.asset` 6개(문서 06 §7-1 값), `02.Prefab/Enemies/Enemy_Soldier|JackBox|Doll.prefab` (루트 Enemy 레이어 + RB + 몸 원, 자식 Sprite(Actors), 자식 Contact(EnemyContact 트리거)).
  - `03.Script/Core/SpriteAnimationSet.cs` (A-01 형식, m-005). `DirectionalSpriteAnimator`는 아직 없음 → D-07.
- 구조 메모: 적 로직은 모두 `Step(dt)`(FixedUpdate에서 호출)라 테스트에서 직접 부를 수 있다. 행동 코드는 `enemy.CanAct`일 때만 linearVelocity를 정한다.

## 다음 할 일 (TASK_QUEUE 순서)

1. **D-03 배터리 드랍·줍기** (문서 05 §7-2): `Enemy.Died` 구독 → `Data.batteryDrop` > 0이면 BatteryPickup 생성(10 작은 / 30 큰). 드랍 담당 컴포넌트를 따로 두거나 RoomController가 구독.
2. **D-04 방 진행** (문서 08 §6-4, 09 §7-1): RoomController(웨이브 2개, `Enemy.Init(data)` + `Died` 구독으로 남은 수), Door, GameSession(static, `PlayerHealth.Set`/`PlayerBattery.Set`). 플레이어 사망 시 몬스터 정지는 이미 `Enemy.TargetAlive`로 됨.
3. D-05 HUD (`PlayerHealth.OnChanged`, `PlayerBattery.OnChanged`).

## 미커밋·미연결

- 미커밋: 없음 (`ProjectSettings/SceneTemplateSettings.json`은 그대로 둔다).
- 미연결:
  - 게임오버 연출·패널 → D-06 (`PlayerHealth.Died` 구독, 문서 09 §7-4)
  - 적 사망 파편·히트스톱 → D-10, 사망 SFX → D-11
  - 색 변형 스프라이트: 프리팹은 빨강 병정/노랑 상자/흰 인형 첫 프레임을 쓴다. 파랑·보라·금색은 `Init`해도 그림이 안 바뀜 → D-07에서 `EnemyData.spriteSet`으로.
  - 깜짝 상자 조준 떨림·화살표 없음 (여유 기능)
  - 보스 EnemyData(`Boss_ToyKing`) → D-09

## 주의할 점

- **MCP RunCommand**: 실행 중 Error 로그가 하나라도 나오면(에디트 모드 `SendMessage`의 'ShouldRunBehaviour' 어설션 등) 결과 대신 `Could not find file ...Dynamic.<hash>.dll` 오류를 돌려준다. 실행은 된 것이다. **결과는 `System.IO.File.WriteAllText`로 scratchpad 파일에 쓰고 읽는다.** 반사(System.Reflection)는 금지됨.
- **에디트 모드 시뮬** 순서: 씬 열기 → Player 컴포넌트 `SendMessage("Awake")`(InputReader, Motor, Battery, Health, Controller) → `Machine.ChangeState(Idle)` → `Input.Scripted = true` → `Physics2D.simulationMode = Script` → 루프 `c.Tick; c.Machine.Current.FixedTick; wing.Pin; enemy.Step; mover.Step; Physics2D.Simulate` → 복구·씬 다시 열기.
  - 적 생성: `PrefabUtility.InstantiatePrefab` → 위치 지정 후 **`Physics2D.SyncTransforms()`**(안 하면 RB 위치가 원점이라 감지 반경이 틀림) → ChaseMover/AmbushDasher `SendMessage("Awake")` → `enemy.Init(data)` → 행동 코드 `SendMessage("OnEnable")` → `SetTarget`, `SkipSpawn`.
  - 에디트 모드에선 트리거 콜백이 안 온다 → `ContactActive && contact.IsTouching(playerCol)`일 때 `TakeDamage`를 직접 불러 흉내.
- `python`은 이 PC에서 Windows 스토어 스텁이다(아무것도 안 함). 파일 편집은 Edit 도구나 sed.
- 에디터는 도메인 리로드가 꺼져 있다. static 값이 플레이 사이에 남는다.
- 판정 위치는 `transform.position`(발밑 피벗), 몸 반지름은 `collider.bounds.extents.x` (= EnemyData.bodyRadius, `Enemy.ApplyData`가 맞춤).
- 커밋에는 자기 파일만. 05.Art·08.Audio·Editor/ArtSpecValidator 등은 art 몫.
