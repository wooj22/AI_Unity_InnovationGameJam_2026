# 이어진 Stage 전환 구현 계획 및 확인 항목

2026-12-03의 최초 전환 구현은 `5ccb8aa`에 반영되었다. 이후 일반 Stage가 6개로 늘었고 증강 선택 뒤에 대문을 여는 흐름과 보스 처치 후 타이틀 복귀가 추가됐다. 현재 플레이 순서는 [전환 설계](../specs/2026-12-03-continuous-stage-transition-design.md)를 따른다.

## 구현 위치

| 범위 | 코드 및 에셋 | 현재 동작 |
|---|---|---|
| 전환 시작 | `Core/RoomController.cs`, `UI/AugmentPicker.cs` | 일반 Stage의 마지막 처치 연출을 마치면 보상 선택을 열고, 진행 상태를 저장한 뒤 `Action StageExit`를 호출한다. |
| 문과 자동 입장 | `Core/StageSequence.cs`, `Effects/CastleGate.cs`, `Effects/WallOverlay.cs` | 대문을 보여 주고 플레이어가 문 밖으로 나갈 때까지 기다린다. 이후 자동 입장과 배경 교차 페이드를 진행한다. |
| 카메라 | `Effects/StageCameraBounds.cs` | 현재 방 배경으로 카메라 위치를 제한하고, 전환 중 다음 방 범위로 보간한다. 카메라보다 방이 좁은 축은 가운데에 맞춘다. |
| 씬 구성 | `Editor/CastleSceneBuilder.cs`, `01.Scene/Castle.unity`, `ProjectSettings/EditorBuildSettings.asset` | 원본 방 씬 4개로 `Stage1`~`Stage7`을 구성한다. 빌드는 `Title` → `Castle` 순으로 활성화되어 있다. |
| 재시작과 완료 | `Core/GameSession.cs`, `Core/SceneFlow.cs`, `Enemies/BossController.cs` | 사망하면 기본 Stage 1로 재시작한다. 보스를 처치하면 진행 상태를 초기화하고 `GameSession.VictoryScene`인 `Title`로 돌아간다. |

## Unity 플레이 테스트 항목

- [ ] 타이틀에서 게임을 시작해 Stage 1 독백, 지역 배너, 조작 튜토리얼과 첫 웨이브를 확인한다.
- [ ] 마지막 적 처치 연출 뒤 증강 카드를 고른다. 대문이 열리고 방을 돌아다녀도 그 자리에서 기다리는지, 문 선을 넘었을 때 자동 입장과 카메라 전환이 일어나는지 확인한다.
- [ ] Stage 1~6에서 같은 원본을 공유하는 방의 테마와 웨이브 구성을 확인한다. 이전 방 효과가 정리되고 체력·탄수가 유지되는지 확인한다.
- [ ] 사망 후 기본 Stage 1과 초기 장비로 복귀하는지 확인한다.
- [ ] Stage 7에서 보스를 처치하고 흰 페이드로 타이틀에 돌아가는지 확인한다. 다시 시작했을 때 초기 체력과 장비를 확인한다.
