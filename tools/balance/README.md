# Castle 밸런싱 재현

이번 측정 원본은 [기준판](before.csv), [보라 상자 조정 및 재장전 수정판](purple-adjustment.csv), [보스까지 조정한 최종판](after.csv)에 있다.

`CastleBalanceRuns.cs`를 격리 Unity 프로젝트의 `Assets/_Project/03.Script/`에 복사한다. 프로젝트에 포함된 Unity 버전에서 아래 명령을 실행한다. 현재 브랜치에서 실행할 때 마지막 플래그를 사용하고, 기준 커밋 `0a6edc9`에서는 마지막 플래그를 뺀다.

```powershell
# $unity는 Unity.exe 경로, $project는 격리 프로젝트의 절대 경로
& $unity -batchmode -force-d3d11 -screen-width 960 -screen-height 540 `
    -projectPath $project -executeMethod CastleBalanceRuns.Run `
    -logFile "$project/Logs/castle-balance-unity.log" -balanceExpectReloadPreserved
```

결과는 격리 프로젝트의 `Logs/castle-balance.csv`에 기록된다. 시드는 6201~6230이다. 6201~6210은 조준 오차가 큰 SMG 선호, 6211~6220은 조준 오차가 작은 샷건 선호, 6221~6230은 레일 우선 정책이다. 전투 중에는 실제 씬의 탄환·피격·적 AI를 사용하고 치트는 꺼 둔다. 오프닝, 기본 조작 안내, 보스 대사, 방 마지막 처치 슬로모션, 대문 카메라 연출을 건너뛰고 게임의 증강 추첨과 적용을 직접 호출한다. 방이 끝나면 봇을 대문에 정렬하고 실제 StageSequence로 다음 방에 진입한다.

`seconds`와 `s1`~`s7`은 일반 웨이브 시작부터 클리어까지, 보스 추격 시작부터 처치 연출 종료까지 합산한 Unity 게임 시간(초)이다. 미완료 Stage는 0으로 표시한다. 승리 기준은 보스의 `OnDefeated`이며, 사망하거나 전투 시간 600초 또는 실행 시간 90초를 넘으면 종료한다. `errors`에는 각 판의 Unity 오류·예외·어설션 이벤트를 집계한다. `RELOAD_PROBE` 로그는 입력 잠금 중 일시정지 상태에서 재장전이 유지되고, 시간이 흐르는 대문 연출에서는 재장전이 계속되는지 보여 준다.

세 배치에 같은 시드와 입력 정책을 사용했다. 전투 효과와 증강 추첨이 Unity 난수 상태를 공유하므로 수치 변경과 실행 타이밍에 따라 같은 시드에서도 증강 목록이 달라질 수 있다. 이 기록은 봇의 전투 결과를 다룬다. 사람 플레이와 아이 구출 엔딩은 별도 확인이 필요하다.
