# 임시 리소스(플레이스홀더) 관리표

아트 리소스가 아직 없을 때 Claude가 임시 리소스를 만들어 넣고, 실제 리소스가 올라오면 교체한다.
이 표가 "무엇이 임시이고 무엇이 교체됐는지"의 원본이다. AI 활용 내역서 근거로도 쓴다.

## 규칙

- 위치: 실제 리소스가 들어갈 자리와 같은 `Assets/_Project/Art/<분류>/`. 파일 이름도 최종 이름으로 만든다.
- 모양: 한눈에 임시인 게 보이게 단색 실루엣 + 테두리 + 약자 표기. 크기·프레임 수·방향 수는 기획서(문서 14 아트 리소스) 규격을 맞춘다.
- 교체: 실제 리소스가 올라오면 코드·프리팹·씬이 가리키는 참조를 실제 리소스로 옮기고, 임시 파일은 지운다.
  같은 경로에 덮어쓰는 경우 `.meta`(GUID)는 유지해 참조가 끊기지 않게 하고, 슬라이스(스프라이트 영역)만 다시 맞춘다.
- 교체 후 이 표의 상태를 `교체 완료`로 바꾸고 실제 리소스 경로와 날짜를 적는다.

## 상태

| 리소스 | 경로 | 규격 | 요청자 | 상태 | 실제 리소스 | 비고 |
|---|---|---|---|---|---|---|
| 곰인형 (플레이어) 전체 애니 | `Art/Player/teddy_<anim>_<SE\|NE>.png` (21장) | 48×48 가로 스트립, SE·NE, idle4 walk6 run6 dash3 slash1 4 slash2 4 slash3 5 charge3 wing4 hurt2 + dead5(SE만) = 87프레임 | 운영 팀장 (12-02) | 임시 | - | 생성기 `tools/placeholder-art/gen_teddy_soldier.ps1` |
| 태엽 병정 빨강 | `Art/Enemies/soldier_red_walk_<SE\|NE>.png` (2장) | 32×32 가로 스트립, walk 4 | 운영 팀장 (12-02) | 임시 | - | 같은 생성기 |
| 바닥 타일 4테마 × 3변형 | `Art/Tiles/tile_<entrance\|hall\|tower\|boss>_floor_<1..3>.png` | 32×16 마름모, 피벗 Center | 기획서 문서 14 (운영 팀장 지시, 12-02) | 임시 | - | 입구 돌바닥, 홀 퍼즐 매트, 탑 나무 마루, 보스 붉은 카펫. 생성기 `tools/placeholder-art/gen_tiles.ps1` |
| 바닥 앞 테두리 | `Art/Tiles/tile_<room>_edge_<SW\|SE>.png` | 32×16, 바닥 위에 겹쳐 깜 | 〃 | 임시 | - | |
| 뒷벽 | `Art/Tiles/tile_<room>_wall_<NW|NE>.png`, `tile_<room>_wallcorner.png` | 한 칸 32×48 (아래 32×16은 바닥 마름모 자리, 투명). 벽면은 마름모 뒤쪽 변에서 32px. 모서리는 두 면을 한 장에. 피벗 Custom (0.5, 0.1667) | 개발 팀장 (12-02, 16×48에서 변경) | 임시 (32×48은 스테이징, 이전 후 반영) | - | Tilemap, Sorting Layer Default ||NE>.png`, `tile_<room>_wallcorner.png` | 벽 16×48(마름모 한 변), 모서리 기둥 8×48 | 〃 | 임시 | - | NE는 NW 좌우 반전 + 어둡게 |
| 출구 문 | `Art/Tiles/door_exit_closed.png`, `door_exit_open.png` | 32×48, 닫힘 1 / 열림 4프레임 스트립. 피벗 (0.5, 0.1667) = NE 벽 밑선 위 문 가운데 | 〃 | 임시 | - | 스프라이트로 NE 벽 칸 위에 겹쳐 놓는다 (벽 타일과 같은 위치·피벗) |

벽은 Tilemap 타일(한 칸 32×48), 문은 스프라이트 (개발 팀장 답, 12-02). 피벗은 SpriteStripSlicer가 맞춘다.

공통(캐릭터): 피벗 발밑 중앙(Bottom Center), PPU 32, Point. SW·NW는 코드에서 좌우 반전.
슬라이스는 `Assets/_Project/Editor/SpriteStripSlicer.cs`(메뉴 Nightmare Teddy > Art > Slice All Character Strips)로 한다. 실제 아트도 같은 규칙(파일명 접두어로 프레임 폭 결정)으로 자르고, 같은 이름의 스프라이트 ID는 유지되므로 애니메이션 클립 참조가 그대로 이어진다.
