# 최종 빌드 풀 클리어 플레이 영상과 스크린샷

최종 빌드(`woo`, 2026-12-04)를 타이틀부터 구출 엔딩까지 **한 번도 죽지 않고** 클리어한 녹화본이다.
플레이어는 사람이 아니라 Claude가 만든 **자동 플레이 봇**이다. 봇은 가상 키보드·마우스로 사람과 같은 입력만 넣는다(치트 모드, 무적, 게임 수치 변경 없음).

## 영상 (1920×1080, 30fps, 소리 포함)

| 파일 | 길이 | 구간 |
|---|---|---|
| [full-clear-part1-title-stage4.mp4](full-clear-part1-title-stage4.mp4) | 3:04 | 타이틀 → 오프닝 독백 → Stage 1~4 |
| [full-clear-part2-stage5-ending.mp4](full-clear-part2-stage5-ending.mp4) | 3:36 | Stage 5~6 → 보스 → 구출 엔딩 → 감염된 타이틀 |

한 번의 연속 플레이를 Stage 4→5 대문에서 둘로 나눴다. GitHub 파일 한도(100MB) 때문에 낮은 비트레이트(Low)로 인코딩해, 빠른 장면은 조금 뭉개진다.

플레이 기록: 레일 모드 → 기관총 → 샷건 → 바주카 → 재빠른 구르기 → 튼튼한 솜 순으로 카드를 골랐다. 사격 중 백대시, 구르기, 달리기, 장전 중 달리기, 레일 모드 돌진, 무기 교체를 모두 쓴다.

## 스크린샷 (`screenshots/`, 1920×1080)

| | |
|---|---|
| ![](screenshots/01-title.png) 01 타이틀 | ![](screenshots/02-opening-monologue.png) 02 오프닝 독백 |
| ![](screenshots/03-stage1-first-wave.png) 03 Stage 1 첫 웨이브 | ![](screenshots/04-augment-cards.png) 04 증강 카드 (레일 모드 강조) |
| ![](screenshots/05-backdash-vs-boxes.png) 05 깜짝 상자 사이 사격 백대시 | ![](screenshots/06-box-swarm.png) 06 Stage 3 상자 떼 |
| ![](screenshots/07-stage4-shotgun.png) 07 Stage 4 샷건 | ![](screenshots/08-stage5-smg.png) 08 Stage 5 기관총 |
| ![](screenshots/09-gate-open.png) 09 열린 대문 | ![](screenshots/10-boss-talk.png) 10 보스 대화 |
| ![](screenshots/11-boss-bazooka.png) 11 보스전 바주카 | ![](screenshots/12-boss-roar.png) 12 보스 3페이즈 포효 |
| ![](screenshots/13-boss-defeated.png) 13 보스 처치 | ![](screenshots/14-rescue-portal.png) 14 구출 포탈 |
| ![](screenshots/15-nightmare-teddy.png) 15 악몽이 된 테디 | ![](screenshots/16-title-after-ending.png) 16 엔딩 뒤 감염된 타이틀 |

## 만든 방법 (AI 활용)

- `Assets/_Project/03.Script/Capture/` — 캡처 전용 빌드(`NT_CAPTURE` 정의)에서만 컴파일되는 봇과 녹화기. 일반 빌드에는 들어가지 않는다.
  - `Autopilot`: 가까운 적 조준·사격, 다가오는 적에게서 원을 그리며 물러나기, 깜짝 상자 돌진선 옆으로 피하기, 포위되면 달려서 빠지기, 레일 모드, 무기 선택, 카드 고르기, 대문 통과, 새장 구출까지 진행하고 장면마다 PNG를 남긴다.
  - `CaptureRecorder`·`AudioTap`: 30fps 화면(JPG)과 최종 오디오 믹스를 실시간으로 저장한다.
- `Assets/_Project/03.Script/Editor/CaptureTools.cs` — 배치 모드 메서드 두 개.
  - `BuildCapture`: 캡처 빌드. `-buildOut <exe 경로>`
  - `Encode`: Unity 내장 `MediaEncoder`로 프레임과 오디오를 MP4로 묶는다. `-captureDir -out [-ranges 시작-끝,...] [-quality Low|Medium|High]`
- 다시 찍기: 캡처 빌드를 `-capture <폴더> -screen-fullscreen 1 -screen-width 1920 -screen-height 1080`으로 실행하면 끝나고 스스로 종료한다. **녹화 폴더는 프로젝트 `Temp/` 밖에 둔다**(Unity를 배치 모드로 열면 `Temp/`가 지워진다).
- 봇은 다섯 번째 녹화에서 처음 무사망 클리어했지만 그 녹화를 `Temp/`에 두었다가 잃어, 여섯 번째로 다시 찍었다(역시 무사망 클리어, 이 영상). 앞선 시도에서 Stage 3~4 깜짝 상자 돌진에 맞아 죽는 것을 프레임별 체력바로 추적해, 상자의 돌진 방향을 읽고 옆으로 피하는 회피를 추가했다. 우정의 요청으로 달리기·대시·레일 모드 사용과 장전 중 이동을 늘렸다.
