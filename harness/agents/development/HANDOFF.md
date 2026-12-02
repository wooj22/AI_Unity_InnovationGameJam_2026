# development 인수인계

마지막 갱신: 12/02 14:55 (개발 팀장 세션, 교대 전)

## 하던 일과 중단 지점

- 진행 중인 작업 없음. 차징 찌르기 + 배터리까지 끝내고 플랜 점검으로 대기 중이었다.
- 완료 (모두 woo 푸시, 노션 테스크 완료):
  - 이동·달리기·대시 + 아이소 방향(`Direction8`, `ViewConfig`): 8be3623
  - 3단 콤보: 79eb96f, 434c9cb (기획 검수 통과)
  - 차징 찌르기·윙·배터리·포획: 59aa7b9, 65efd76, 5796597 (기획 검수 대기 = P-01)
  - 폴더 번호 구조: 81e82b1
- 플레이어 구조 (`03.Script/Player`, `Combat`):
  - FSM: `PlayerController`가 `Tick(dt)`에서 Motor.Tick(대시 쿨) → Combo.Tick(콤보 창) → 상태 Tick → Input.EndFrame 순서로 돈다. FixedUpdate는 상태 FixedTick.
  - 상태: Idle, Move, Dash, Slash, Charge, Wing, WingInterval (`Player/States/`). 인스턴스는 `PlayerStates`.
  - 공통 전이 헬퍼: `TryStartDash / TryStartSlash / TryStartCharge`, 차징 시퀀스를 나갈 때는 반드시 `EndWingSequence(next)` (포획 해제 + Facing 고정 해제).
  - 수치는 `04.Data/ChainsawData.asset`(문서 04 §6-5), 이동은 `PlayerMotor` 인스펙터.
- Player 프리팹(`02.Prefab/Player.prefab`) 컴포넌트: Rigidbody2D, CircleCollider2D(r 0.25, offset y 0.15), PlayerInputReader, PlayerMotor, PlayerFacing, PlayerHealth, PlayerController, PlayerVisual, ComboTracker, ChainsawHitbox(targetLayers = Enemy), ChainsawWing, PlayerBattery(30/100).
- 테스트 씬: `01.Scene/Sandbox.unity` (마름모 방 EdgeCollider2D, Cinemachine 추적, Player 인스턴스).

## 다음 할 일 (TASK_QUEUE 순서)

1. **D-01 체력·피격·사망** (문서 03 §5, 09 §7)
   - `PlayerHealth`는 지금 무적 타이머(`GrantInvulnerability`, `IsInvulnerable`)만 있다. 여기에 체력 5, `TakeDamage(int, Vector2 from)`, 무적 1.0초, `Damaged`/`Died` 이벤트를 넣는다. 무적 타이머는 Time.time 대신 deltaTime으로 바꿔 `PlayerController.Tick`에서 흘린다(콤보·대시와 같은 방식, 히트스톱 중 멈춤).
   - `HurtState`(경직 0.2, 넉백 1.0 몬스터 반대 방향), `DeadState` 추가. 전역 전이는 컨트롤러가 Health 이벤트를 받아 강제 전환: **Hurt·Dead 전환은 상태와 상관없이 항상 `EndWingSequence(Hurt|Dead)`를 거친다** (포획 해제 + Facing 고정 해제, 기획 검수 m-007). 베기 중이면 `Combo.Break()`도.
   - 입력 막기 `PlayerInputReader.SetEnabled(bool)` (문서 09 §7-3, 막을 때 예약 입력도 지움).
   - 몸통 데미지는 D-02의 `EnemyContactDamage`(트리거 Stay)가 호출. D-01에서는 테스트용으로 RunCommand에서 직접 TakeDamage를 불러 확인.
2. **D-02 몬스터** (문서 06 §7): `EnemyData` SO 7개, `Enemy`(IDamageable + ICapturable), `ChaseMover`(Direction8.SnapWorld 8방향), `AmbushDasher`, `EnemyContactDamage`. **포획·꼬치 검증(차징 찌르기 미검증분)을 여기서 같이 한다.** 충돌체 규칙: 원 중심 = 피벗 위 (bodyRadius − 0.1).
3. D-03 배터리 드랍·줍기(문서 05 §7-2), D-04 방 진행(방 1개 먼저), D-05 HUD …

## 미커밋·미연결

- 미커밋: 없음 (`ProjectSettings/SceneTemplateSettings.json`은 에디터가 만든 파일, 아무도 커밋하지 않음 — 그대로 둔다).
- 미연결 (다른 작업에서 붙일 것):
  - 히트스톱·화면 흔들림·번쩍임 → D-10 (ChainsawData에 hitStop 값만 보관 중)
  - 배터리 게이지·부족 연출 → D-05 (`PlayerBattery.OnChanged`, `OnEmptyAttempt` 구독)
  - 방 사이 배터리·체력 유지(GameSession) → D-04
  - 애니메이션: 지금은 정지 스프라이트 1장(`05.Art/Player/dev_placeholder_teddy.png`) + `PlayerVisual` 좌우 반전뿐. `DirectionalSpriteAnimator` + `SpriteAnimationSet` SO는 아직 없음 → D-07 (A-01이 이 형식에 맞춰야 하므로 D-07의 SO 형식을 먼저 정해 art에 알려야 함)
  - 포획·꼬치·해제 넉백 미검증 → D-02

## 주의할 점

- **Unity MCP**: 에디터 창이 백그라운드면 "Unity not detected". PowerShell AppActivate로 앞으로 가져온다. 리컴파일·플레이 진입 직후에도 잠깐 끊긴다.
- **플레이 모드 시뮬이 불안정** (MCP로 진입이 잘 안 되고 저절로 꺼짐). 대신 **에디트 모드 시뮬**을 쓴다:
  씬 열기 → `PlayerInputReader/PlayerMotor/PlayerBattery/PlayerController`에 `SendMessage("Awake")` → `Input.Scripted = true` → `Physics2D.simulationMode = Script` → 루프에서 `c.Tick(0.02f); c.Machine.Current.FixedTick(0.02f); Physics2D.Simulate(0.02f)` → 끝나면 simulationMode 복구, 씬 다시 열기(변경 버림), 콘솔 Clear(SendMessage가 'ShouldRunBehaviour' 어설션을 남김).
  스크립트 입력: `ScriptMove`, `ScriptSprint`, `ScriptCharge`(홀드), `ScriptPressDash()`, `ScriptPressSlash()`.
- 에디트 모드에서는 Input System 가짜 장치 이벤트가 게임 액션에 안 들어간다 → Scripted 입력만 쓴다.
- 에디터는 Enter Play Mode 옵션으로 **도메인 리로드가 꺼져 있다**. static 값이 플레이 사이에 남는다 (InputReader는 그래서 액션 에셋 복사본을 씀).
- MCP가 끊겼을 때 컴파일 확인: Unity 내장 Roslyn으로 직접 컴파일 (`Editor/Data/NetCoreRuntime/dotnet.exe` + `DotNetSdk/sdk/8.0.318/Roslyn/bincore/csc.dll`, 참조는 `Managed/UnityEngine/*.dll` + `Library/ScriptAssemblies/Unity.InputSystem.dll`, Editor 폴더 제외).
- 프리팹을 YAML로 직접 고친 적이 있다(65efd76). 가능하면 에디터(MCP)에서 고친다.
- 판정 위치는 `transform.position`(발밑 피벗) 기준, 몸 반지름은 `collider.bounds.extents.x`.
- 커밋에는 자기 파일만. 08.Audio·05.Art 아래 변경은 art 몫.
