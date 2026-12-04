# 발표 자료 (슬라이드 원본)

최종 제출(12-04)용 발표 자료.

- **발표·제출용 파일: `presentation.pdf`** (18장, 1920×1080). 브라우저로 보려면 `presentation.html` (그림은 `images/`)
- 슬라이드를 고친 뒤 다시 만들기: 레포 루트에서 `bash docs/presentation/build.sh` (Edge로 PDF 출력)

- 풀 클리어 플레이 영상(2편)과 스크린샷 16장: [`gameplay/`](gameplay/README.md)

원본은 claude.ai 아티팩트이고, 아래 `slides/` 등은 그 사본이다(2026-12-04 기준).

- 보기·편집·PDF/PPTX 내보내기: https://claude.ai/artifact/EbKvo55ZeQ66hWEZaRCQ4J
- `deck.json`: 슬라이드 순서와 섹션, `deck.css`: 공용 스타일, `slides/<id>.html`: 슬라이드 한 장씩
- 구성: 소개 2 · 플레이 4 · 혁신 1 · AI 활용 10 · 시연 1 (총 18장)
- 내용 근거: 노션 개발 테스크 본문, `harness/` 기록, git 이력, `Logs/` 검증 캡처

## 이미지 출처

슬라이드의 `/_blob/<id>`는 아티팩트에 올린 이미지다. 레포의 원본 파일은 아래와 같다.

| blob id (앞 8자) | 원본 |
|---|---|
| 72c82335 | `Assets/_Project/05.Art/UI/ui_title_castle.png` |
| 85fe684d | `Assets/_Project/05.Art/UI/ui_title_teddy.png` |
| 9f9aaabd | `Assets/_Project/05.Art/Tiles/RoomBackgrounds/Stage1.png` |
| 09d3b8e0 | 같은 파일의 `5cb1319^` 버전 (수정 전 배경) |
| f235f0a4 | `ui_title_teddy.png`의 `ce5f65d^` 버전 (갈색 곰) |
| 2f0bcfb4 | `ui_title_teddy.png`의 `ce5f65d` 버전 (핑크 재색칠) |
| 178b3872 · 6ac76abe · ab40d043 | `Logs/gate-closed·mid·open-verification.png` |
| 968b2e77 | `Logs/boss-damage-verification.png` |
| 7d47cac5 | `Logs/boss-through-shot.png` |
| da306ef1 | `Logs/rail-mode-8-directions.png` |
| 8e8d5fa7 | `Logs/reload-hud-verification.png` |
| 8d5b9a94 | `Logs/boss-directional-preview.png` |
| d7714780 | `docs/enemy_anim_preview.png` |

`Logs/`는 git에서 제외된 폴더라 캡처 원본은 로컬에만 있다.
