# 발표 자료 (슬라이드 원본)

최종 제출(12-04)용 발표 자료.

- **발표·제출용 파일 `presentation.pdf`** (23장, 1920×1080). `presentation.html`은 그림과 글꼴을 포함한 브라우저용 파일이다.
- 레포 루트에서 `bash docs/presentation/build.sh`로 다시 만든다. Windows에서 Git Bash, Node.js, Microsoft Edge를 사용한다.

- 풀 클리어 플레이 영상(2편)과 스크린샷 16장: [`gameplay/`](gameplay/README.md)
- 마지막 시연 장의 재생 버튼과 QR은 [YouTube 풀 클리어 영상](https://youtu.be/J255dxkrLfM)으로 연결된다.

원본은 claude.ai 아티팩트이고, 아래 `slides/` 등은 그 사본이다(2026-12-04 기준).

- 보기·편집·PDF/PPTX 내보내기: https://claude.ai/artifact/EbKvo55ZeQ66hWEZaRCQ4J
- `deck.json`: 슬라이드 순서와 섹션, `deck.css`: 공용 스타일, `slides/<id>.html`: 슬라이드 한 장씩
- 구성은 소개 2장, 플레이 4장, 혁신 1장, 사용 AI 1장, AI 운영 워크플로우 2장, 주제별 AI 활용 12장, 시연 1장이다.
- 최종본의 내용 근거와 요청 예시는 [AI 활용 소스 묶음](sources/ai-usage-sources.md)에 있다.
- `images/notion-dev-board.png`는 우정이 첨부한 Notion 개발 보드다. `images/notion-sound-1.png`와 `notion-sound-2.png`는 [사운드 개선 AI 활용](https://app.notion.com/p/42b6c921e70a8042a389f2addf2f03e7) 카드의 원본 첨부다. `images/teddy-8directions.png`는 Unity 플레이어 아틀라스의 대표 프레임을 방향별로 배치한 시트다.
- 게임 소개·플레이·혁신·시연의 플레이 화면은 `gameplay/screenshots/`의 최종 빌드 기록을 사용한다. Claude Code가 만든 봇이 일반 입력으로 한 번에 클리어한 녹화의 스크린샷이다.
- Notion 장은 개발 보드 캡처와 실제 테스크 원문 링크를 함께 사용한다.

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
