# 임시 아트·사운드 관리표

## 현재 빌드의 아트 참조

경로는 `Assets/_Project/` 기준이다. 아래 표는 `Title`, `Castle`, 플레이어 프리팹, 몬스터 데이터가 사용하는 리소스를 기준으로 한다.

| 리소스 | 현재 참조 | 상태 |
|---|---|---|
| 플레이어 | `05.Art/Player/stage1_teddy_model.png`, `04.Data/SpriteSets/Anim_TeddyModelStage1.asset` | 8방향 세트 적용. 이동·달리기·사격·구르기·피격·사망에 사용한다. |
| 일반 몬스터 | `05.Art/Enemies/stage1_enemy_*`, `stage2_enemy_*`, `stage3_enemy_*`, `04.Data/SpriteSets/Anim_EnemyModelStage1~3.asset` | 각각 병정(Stage 1~2), 깜짝 상자(Stage 3~4), 인형(Stage 5~6). 파랑·보라·금색은 `05.Art/Enemies/Variants/`와 각 변형 애니메이션 세트를 사용한다. |
| 보스 | `05.Art/Boss/ToyKingDirectional.png`, `04.Data/SpriteSets/Anim_Boss.asset` | 걷기·소환에 8방향 그림을 사용한다. 처치는 전용 파열·왕관 효과를 사용한다. |
| 방 배경 | `05.Art/Tiles/RoomBackgrounds/Stage1.png`, `Stage2.png`, `Stage3.png`, `Boss.png` | 바닥·뒷벽이 한 장에 들어 있다. 순서대로 Stage 1~2, 3~4, 5~6, 7에 적용된다. Stage 1 바닥은 [2:1 격자 임시 수정본](art-requests/stage1-floor-fix.md)을 쓴다. |
| 대문 | `03.Script/Effects/CastleGate.cs`, `WallOverlay.cs` | 런타임 임시 대문과 배경 뒷벽 오버레이를 사용한다. |
| 타이틀 | `05.Art/UI/ui_title_castle.png`, `ui_title_logo_arcade.png` | `Title` 씬이 참조한다. 플레이어 FBX에서 구운 스프라이트와 Stage 1 성을 참고해 ImageGen으로 배경과 테디를 함께 만들었다. 큰 장난감 총과 핏자국을 반영했고, 픽셀 로고는 글자를 나눠 표시하고 `TitleScreen`에서 각 줄을 수평으로 유지하며 움직인다. |
| HUD | `05.Art/UI/ui_hud_*.png`, `ui_bossbar_frame.png`, `ui_bossbar_fill.png` | 초상화, 체력 프레임, 지역 문패, 보스 체력바와 이름판에 기존 임시 리소스를 계속 사용한다. 탄창·무기 슬롯·대시·레일 UI는 `RoomHud`가 구성한다. |
| 전투·보상 효과 | `CombatEffects`, `AugmentPicker` | 총구 섬광, 탄피, 혈흔, 발자국, 카드 효과 등을 런타임에 생성한다. |

아트 임포트 기본값은 `PixelArtImporter`의 PPU 32, Point, 압축 없음, 밉맵 끔이다. 몬스터 애니메이션은 `Nightmare Teddy/Art/Bake Enemy Animations`, 변형 색은 `Nightmare Teddy/Bake Enemy Color Variants`, 보스 방향 세트는 `Nightmare Teddy/Art/Build Boss Directional Set`에서 관리한다.

현재 총성·재장전·폭발 및 증강 카드 효과음은 코드에서 합성한다. 보스 처치음은 프리팹에 연결된 `08.Audio/SFX/sfx_boss_die.wav`를 사용한다. 아래에 기록한 프로토타입 BGM 파일들은 프로젝트에 남아 있다.

## 2026-12-02 전기톱 프로토타입 제작 기록

아래의 경로, 규격, 상태는 당시 제작 이력이다. 예전 전기톱·배터리 리소스와 2방향 스트립 규격을 확인할 때 참고한다. 현재 빌드의 참조는 위 표에 정리한다.

### 당시 교체 규칙

- 위치: 실제 리소스가 들어갈 자리와 같은 `Assets/_Project/05.Art/<분류>/`. 파일 이름도 최종 이름으로 만든다.
- 모양: 한눈에 임시인 게 보이게 단색 실루엣 + 테두리 + 약자 표기. 크기·프레임 수·방향 수는 기획서(문서 14 아트 리소스) 규격을 맞춘다.
- 교체: 실제 리소스가 올라오면 코드·프리팹·씬이 가리키는 참조를 실제 리소스로 옮기고, 임시 파일은 지운다.
  같은 경로에 덮어쓰는 경우 `.meta`(GUID)는 유지해 참조가 끊기지 않게 하고, 슬라이스(스프라이트 영역)만 다시 맞춘다.
- 교체 후 이 표의 상태를 `교체 완료`로 바꾸고 실제 리소스 경로와 날짜를 적는다.

### 당시 아트 상태

| 리소스 | 경로 | 규격 | 요청자 | 상태 | 실제 리소스 | 비고 |
|---|---|---|---|---|---|---|
| 곰인형 (플레이어) 전체 애니 | `05.Art/Player/teddy_<anim>_<SE\|NE>.png` (21장) | 48×48 가로 스트립, SE·NE, idle4 walk6 run6 dash3 slash1 4 slash2 4 slash3 5 charge3 wing4 hurt2 + dead5(SE만) = 87프레임 | 우정·운영 팀장 (12-02) | 임시 | - | 패치워크 곰·긴 톱날 전투 프로토타입. PPU 32, 하단 중앙 피벗, 좌측 방향 반전. `PlayerVisual`에서 `Anim_Teddy` 재생. 생성기는 `tools/placeholder-art/gen_teddy_soldier.ps1 -PlayerOnly`. 혜빈 아트 교체 시 동일 GUID·프레임 순서 유지 |
| 태엽 병정 빨강 | `05.Art/Enemies/soldier_red_walk_<SE\|NE>.png` (2장) | 32×32 가로 스트립, walk 4 | 운영 팀장 (12-02) | 임시 | - | 같은 생성기 |
| 태엽 병정 파랑 (등에 건전지) | `05.Art/Enemies/soldier_blue_walk_<SE\|NE>.png` | 32×32, walk 4 | 기획서 문서 14 (12-02) | 임시 | - | 같은 생성기 |
| 깜짝 상자 노랑·보라 | `05.Art/Enemies/jackbox_<yellow\|purple>_hidden.png`, `_pop.png`, `_<aim\|dash\|rest>_<SE\|NE>.png` (16장) | 32×32. hidden 1·pop 4(방향 없음), aim·dash·rest 각 2 | 〃 | 임시 | - | 생성기 `tools/placeholder-art/gen_enemies_boss.ps1` |
| 도자기 인형 흰·금 | `05.Art/Enemies/doll_<white\|gold>_walk_<SE\|NE>.png` (4장) | 32×40, walk 4 | 〃 | 임시 | - | 같은 생성기 |
| 보스: 악몽의 장난감 왕 | `05.Art/Boss/boss_walk_<SE\|NE>.png`, `boss_summon_SE.png`, `boss_dead_SE.png` | 80×96, walk 4 · summon 4 · dead 6 | 〃 | 임시 | - | 같은 생성기 |
| 새장에 갇힌 아이 | `05.Art/Boss/child_caged_idle.png` | 48×64, idle 2 | 〃 | 임시 | - | 같은 생성기 |
| 배터리 작은·큰 | `05.Art/Effects/item_battery_<small\|big>.png` | 16×16 / 24×24, 반짝임 4. 피벗 발밑 | 〃 | 임시 | - | 생성기 `tools/placeholder-art/gen_items_fx.ps1` |
| 베기 궤적 | `05.Art/Effects/fx_slash_light_SE.png`(1·2타), `fx_slash_heavy_SE.png`(3타) | 64×64×3, SE만, 중앙 피벗 | 〃 (개발 팀장 콤보 작업용) | 임시 | - | 2타는 역재생, 다른 방향은 반전 |
| 이펙트 | `05.Art/Effects/fx_wing_spark`, `fx_charge_glow`, `fx_dash_dust`(16×3), `fx_fluff_cloud`(32×4) | 문서 14 §5 | 〃 | 임시 | - | 스프라이트 애니메이션으로 사용 (개발 팀장 답, 12-02). 피격 번쩍임은 셰이더라 리소스 없음 |
| 파편·바닥 잔해 | `05.Art/Effects/fx_debris_<cotton\|screw\|gear\|spring\|button\|porcelain\|gold\|paper>.png`(8×8 변형 낱장), `fx_floor_<fluff\|parts>.png`(16×16×3) | 문서 14 §5 | 〃 | 임시 | - | 파편은 GoreSpawner가 스프라이트로 뿌리고 스트립에서 랜덤 프레임 사용 |
| UI | `05.Art/UI/ui_heart_<full\|empty>`, `ui_battery_<frame\|cell>`, `ui_bossbar_<frame\|fill>`, `ui_button_<normal\|selected>`(9-슬라이스 4px), `ui_door_arrow`(16×2), `ui_title_logo`, `ui_title_illust`, `ui_ending_1` | 문서 14 §6 | 〃 | 임시 | - | 생성기 `tools/placeholder-art/gen_ui.ps1` |
| D-05 HUD 목업 | `05.Art/UI/ui_hud_teddy_portrait.png`, `ui_hud_health_frame.png`, `ui_hud_room_plaque.png`, `ui_hud_boss_nameplate.png` | 36×36, 132×15, 82×18, 84×14 각각 단일 Sprite·중앙 피벗 | 우정 (12-02, m-014) | 임시 | - | Codex 생성. 체력 프레임 투명 영역은 좌상단 원점 기준 (8, 4, 116, 7). 문패와 이름판 글자는 Unity UI에서 표시 |
| 바닥 타일 4테마 × 3변형 | `05.Art/Tiles/tile_<entrance\|hall\|tower\|boss>_floor_<1..3>.png` | 32×16 마름모, 피벗 Center | 기획서 문서 14 (운영 팀장 지시, 12-02) | 임시 | - | 입구 돌바닥, 홀 퍼즐 매트, 탑 나무 마루, 보스 붉은 카펫. 생성기 `tools/placeholder-art/gen_tiles.ps1` |
| 바닥 앞 테두리 | `05.Art/Tiles/tile_<room>_edge_<SW\|SE>.png` | 32×16, 바닥 위에 겹쳐 깜 | 〃 | 임시 | - | |
| 뒷벽 | `05.Art/Tiles/tile_<room>_wall_<NW\|NE>.png`, `tile_<room>_wallcorner.png` | 한 칸 32×48 (아래 32×16은 바닥 마름모 자리, 투명). 벽면은 마름모 뒤쪽 변에서 32px. 모서리는 두 면을 한 장에. 피벗 Custom (0.5, 0.1667) | 개발 팀장 (12-02, 16×48에서 변경) | 임시 | - | Tilemap, Sorting Layer Default |
| 출구 문 | `05.Art/Tiles/door_exit_closed.png`, `door_exit_open.png` | 32×48, 닫힘 1 / 열림 4프레임 스트립. 피벗 (0.5, 0.1667) = NE 벽 밑선 위 문 가운데 | 〃 | 임시 | - | 스프라이트로 NE 벽 칸 위에 겹쳐 놓는다 (벽 타일과 같은 위치·피벗) |

벽은 Tilemap 타일(한 칸 32×48), 문은 스프라이트 (개발 팀장 답, 12-02). 피벗은 SpriteStripSlicer가 맞춘다.

공통(캐릭터): 피벗 발밑 중앙(Bottom Center), PPU 32, Point. SW·NW는 코드에서 좌우 반전.
규격 검사는 `ArtSpecValidator.cs`(메뉴 Nightmare Teddy > Art > Validate All Art / Validate _Incoming Only, 결과 `Logs/art-spec-report.txt`)로 한다. 이 표를 바꾸면 그 파일의 `BuildSpecs()`도 같이 고친다.
슬라이스는 `Assets/_Project/03.Script/Editor/SpriteStripSlicer.cs`(메뉴 Nightmare Teddy > Art > Slice All Character Strips)로 한다. 실제 아트도 같은 규칙(파일명 접두어로 프레임 폭 결정)으로 자르고, 같은 이름의 스프라이트 ID는 유지되므로 애니메이션 클립 참조가 그대로 이어진다.

애니메이션 세트(`04.Data/SpriteSets/Anim_*.asset` 8개, A-01)는 `SpriteAnimationSetBuilder.cs`(메뉴 Nightmare Teddy > Art > Build Animation Sets)가 파일 이름으로 만든다. 실제 아트로 교체하고 슬라이스한 뒤 **이 메뉴를 다시 실행**한다 (GUID·fps·loop 유지, 프레임 수가 바뀌어도 반영).

### 당시 임시 사운드

노션 개발 기획서 문서 12 기준. AI(Claude)가 `tools/placeholder-art/gen_audio.ps1`(C# 합성기)로 만든 16-bit mono 22050 Hz WAV. 파일 이름 = 문서 12의 id.

| 리소스 | 경로 | 규격 | 요청자 | 상태 | 실제 리소스 | 비고 |
|---|---|---|---|---|---|---|
| BGM 4곡 | `08.Audio/BGM/bgm_<title\|stage\|boss\|ending>.wav` | 12~24초 루프 (ending은 1회) | 운영 팀장 (12-02) | 임시 | - | 문서 12는 .ogg인데 이 PC에 인코더가 없어 .wav. 당시 .ogg로 교체할 계획이 있었다 |
| SFX 우선 1 (11개) | `08.Audio/SFX/sfx_slash_1`, `sfx_slash_2`, `sfx_slash_3`, `sfx_hit`, `sfx_wing`, `sfx_charge`(1초 루프), `sfx_charge_done`, `sfx_enemy_die_clockwork`, `sfx_enemy_die_box`, `sfx_enemy_die_porcelain`, `sfx_player_hurt` | 짧은 합성음 .wav | 〃 | 임시 | - | |
| SFX 우선 2·3 (11개) | `08.Audio/SFX/sfx_dash`, `sfx_box_pop`, `sfx_battery_pickup`, `sfx_battery_empty`, `sfx_door_open`, `sfx_enemy_spawn`, `sfx_boss_summon`, `sfx_boss_die`, `sfx_player_die`, `sfx_gameover`, `sfx_ui_click` | 〃 | 〃 | 임시 | - | |

### 당시 작업 정리 (12-02)

- 만든 것: 문서 14 임시 리소스 전부(장식 제외, 05.Art, 슬라이스 완료 ae4b621), 문서 12 임시 사운드 26개(BGM 4 + SFX 22, 목록 전부)를 08.Audio에 넣음.
- 남은 것:
  - 사운드 .meta: 완료 (0fc1353, 문서 12 임포트 설정 적용).
  - 장식 소품: 완료 (아래 "장식 소품" 표).
  - 애니메이션 클립은 만들지 않는다 (개발이 DirectionalSpriteAnimator로 스프라이트 이름 순서대로 재생).

### 장식 소품 (12-02 추가)

| 리소스 | 경로 | 규격 | 요청자 | 상태 | 실제 리소스 | 비고 |
|---|---|---|---|---|---|---|
| 바닥 장식 5종 | `05.Art/Tiles/deco_<blocks\|flag\|windup_key\|ball>.png` (32×32, 피벗 발밑), `deco_rail.png` (32×16 바닥 데칼, 피벗 중앙) | 문서 14 §4, 충돌 없음 | 운영 팀장 (12-02) | 임시 | - | 생성기 `tools/placeholder-art/gen_deco.ps1`. 닫힌 상자 장식은 `jackbox_*_hidden` 재사용 |
