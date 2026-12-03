# 이어진 Stage 전환 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Stage 1~3 + Boss를 `Castle` 씬 하나에 북동쪽으로 이어 두고, 문을 걸어서 지나면 카메라 범위가 다음 Stage로 옮겨 간다.

**Architecture:** Stage마다 루트 오브젝트(`Stage1`~`Stage4`)를 두고 `StageSequence`가 하나만 켠다. `RoomController.Leave`는 증강·저장 후 `StageExit` 훅이 있으면 그것을 실행한다(없으면 기존 씬 로드). 카메라는 Cinemachine 확장 `StageCameraBounds`가 현재 Stage 사각형 안으로 가둔다.

**Tech Stack:** Unity 6000.6.11f1, Cinemachine 3, URP 2D, Unity MCP(RunCommand)로 씬 구성·플레이 테스트.

**Spec:** `docs/superpowers/specs/2026-12-03-continuous-stage-transition-design.md`

## Global Constraints
- 네임스페이스 `NightmareTeddy.Core` / `NightmareTeddy.Effects`, 파일 하나에 MonoBehaviour 하나, `[SerializeField] private`.
- 입력은 `PlayerInputReader`(Scripted 모드)로만 조작.
- 사망 시 Stage 1 새 게임(`GameSession.NewGame` → `Castle` 다시 로드).

## Review Focus
- 증강 카드 뒤 문 틈으로 나가지 않고 방 안을 돌아다니는 경우: 틈은 열린 채 유지, 다른 곳은 막혀 있어야 한다.
- 벽 선을 넘은 직후 되돌아가려는 경우: 자동 걸음 중이므로 입력 무시.
- 보스 Stage(문 없음): StageExit 없이 기존 흐름.
- 카메라 범위보다 화면이 큰 축: 사각형 가운데에 고정.
- 사망 직후 다시 불러오기: Stage 1부터, 이전 HUD·혈흔 없음.

---

### Task 1: 런타임 스크립트
**Files:** Create `03.Script/Core/StageSequence.cs`, `03.Script/Effects/StageCameraBounds.cs`. Modify `Core/RoomController.cs`(`Func<IEnumerator> StageExit`, `Leave`), `Core/GameSession.cs`(`RoomScene` 1~4 → `"Castle"`), `Effects/CombatEffects.cs`(`public void ClearParticles()`).
- `StageCameraBounds : CinemachineExtension` — `SetBounds(Rect rect, float blendTime)`; Body 단계에서 PositionCorrection으로 클램프, 블렌드 중엔 이전/새 클램프 위치를 SmoothStep 보간.
- `StageSequence` — `[SerializeField] GameObject[] stages; StageCameraBounds cameraBounds; float gapHalfWidth=0.6f; float entryDepth=1.4f; float transitionTime=0.6f; int startStage=1`. 각 Stage의 `RoomController.StageExit`에 다음 Stage로 가는 코루틴을 건다.
- [ ] 컴파일 에러 없음 (MCP 콘솔).

### Task 2: Castle 씬 구성
**Files:** Create `03.Script/Editor/CastleSceneBuilder.cs` (메뉴 `NightmareTeddy/Build Castle Scene`), `01.Scene/Castle.unity`. Modify `ProjectSettings/EditorBuildSettings.asset`(Castle만).
- Room1 씬을 복사해 Stage1 오브젝트를 `Stage1` 아래로, Room2~4는 Additive로 열어 Stage 오브젝트를 `StageN` 아래로 묶어 이동하고 앞 Stage 문 지점에 맞닿게 오프셋.
- [ ] Castle 씬 캡처로 배치 확인.

### Task 3: 플레이 테스트
- [ ] 치트로 Stage 1 적 처치 → 증강 → 문 통과 → Stage 2 HUD·웨이브 시작, 카메라 범위 확인 (스크린샷).
- [ ] 사망 → Stage 1 재시작.
- [ ] CLAUDE.md 진행 사양 수정, 커밋 `Feat | Stage를 한 씬에 잇고 문을 지나 다음 Stage로 걸어가는 전환 연출`.
