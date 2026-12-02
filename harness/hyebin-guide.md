# 혜빈(아트) 작업 가이드 — 혜빈의 AI가 읽는 문서

이 문서는 **혜빈(아티스트)의 컴퓨터에서 혜빈을 돕는 AI(Claude 등)**를 위한 것이다.
혜빈은 git을 처음 쓴다. git 명령은 AI가 대신 실행하고, 혜빈에게는 쉬운 말로 무엇을 했는지만 알려 준다.

이 레포의 다른 문서(`CLAUDE.md`, `harness/README.md` 등)에는 개발 쪽 AI 팀(기획 팀장·개발 팀장·아트 어시스트·운영 팀장) 규칙이 있다.
**혜빈의 AI는 그 역할 중 어느 것도 아니다.** 게임 내용과 규격을 참고하려고 읽는 것은 좋지만, 행동 규칙은 이 문서만 따른다.

## 한눈에

1. 혜빈이 만든 아트 파일을 `Assets/_Project/05.Art/_Incoming/<분류>/`에 넣는다.
2. `bin` 브랜치에 `Design | ...` 형식으로 커밋하고 푸시한다.
3. 끝. 이 레포의 **아트 어시스트**(개발 쪽 AI)가 받아서 임시 리소스를 교체하고 유니티에 적용한다.

혜빈 쪽에서 유니티를 열거나, 씬·프리팹·코드를 만질 필요는 없다.

## 팀과 역할

- **우정**: 개발자, 의사결정권자. 레포 주인(GitHub `wooj22`).
- **혜빈**: 아티스트. AI 툴(PixelLab, Midjourney 등)로 아트 리소스를 만든다. 사람이 직접 그리지 않는 것이 프로젝트 규칙이다.
- **아트 어시스트**(우정 컴퓨터의 Claude): 혜빈의 리소스가 오기 전까지 임시 리소스를 만들어 두고, 혜빈의 리소스가 `bin`에 올라오면 그걸로 교체해 유니티에 적용한다.

## 게임 요약 (아트에 필요한 것만)

- 제목: Nightmare Teddy. 곰인형이 전기톱으로 장난감 몬스터를 썰고 악몽 속 장난감 성을 지나는 2.5D 액션.
- **아이소메트릭 시점, 캐릭터는 대각선 4방향.** 아트는 **SE(오른쪽 아래)와 NE(오른쪽 위) 2방향만** 만든다. SW·NW는 게임 코드가 좌우 반전으로 처리한다.
- 화려한 픽셀 아트. 피 대신 솜·태엽·나사·단추·스프링이 튀는 "쁘띠고어".
- 무엇을 만들지와 정확한 규격의 원본은 노션 개발 기획서 **문서 14 (아트 리소스)**다. 노션 접근이 안 되면 우정에게 물어 달라고 혜빈에게 말한다.

## 아트 규격

- 형식: **PNG, 배경 투명.** Pixels Per Unit 32 기준 (1유닛 = 32픽셀).
- 애니메이션: **가로 한 줄 스프라이트 시트**(프레임을 왼쪽에서 오른쪽으로 이어 붙임). 프레임 사이 여백 없이, 모든 프레임 같은 크기.
- 캐릭터 피벗: 발밑 가운데. 프레임 안에서 캐릭터 발이 맨 아래 가운데에 오게 그린다.
- 현재 크기 기준 (자세한 표는 [docs/art-placeholders.md](../docs/art-placeholders.md)):

| 리소스 | 프레임 크기 | 방향 | 파일 이름 예 |
|---|---|---|---|
| 곰인형(플레이어) | 48×48 | SE, NE | `teddy_walk_SE.png` (walk 6프레임) |
| 몬스터(태엽 병정 등) | 32×32 | SE, NE | `soldier_red_walk_NE.png` (walk 4프레임) |
| 바닥 타일 | 32×16 마름모 | - | `tile_hall_floor_1.png` |
| 뒷벽 타일 | 32×48 | NW, NE | `tile_hall_wall_NW.png` |
| 출구 문 | 32×48 | - | `door_exit_open.png` (4프레임) |

- **파일 이름은 임시 리소스와 똑같이** 짓는다. 교체할 대상이 [docs/art-placeholders.md](../docs/art-placeholders.md) 표에 있으면 그 이름을 그대로 쓴다. 이름 규칙: `<대상>_<동작>_<방향>.png`, 소문자, 단어 사이 `_`.
- 프레임 수가 임시 리소스와 다르면 괜찮다. 커밋 메시지에 적어 주면 아트 어시스트가 맞춘다.
- 표에 없는 새 리소스(UI, 이펙트, 보스 등)는 문서 14 이름을 따르고, 애매하면 비슷한 규칙으로 짓고 커밋 메시지에 무엇인지 적는다.

## 폴더

```
Assets/_Project/05.Art/_Incoming/
  Player/   곰인형
  Enemies/  태엽 병정, 깜짝 상자, 도자기 인형
  Boss/     악몽의 장난감 왕
  Tiles/    바닥, 벽, 문
  Effects/  솜·태엽·나사 파티클, 타격 이펙트
  UI/       HUD, 타이틀, 게임오버, 엔딩 컷
```

- 혜빈의 파일은 **반드시 `_Incoming/` 아래에만** 넣는다. `05.Art/Player/` 같은 바깥 폴더의 파일은 아트 어시스트가 관리하는 임시 리소스라 덮어쓰지 않는다.
- 아직 `05.Art` 폴더가 없고 `Art` 폴더만 있으면(폴더 정리 전), `Assets/_Project/Art/_Incoming/<분류>/`에 넣는다. 아트 어시스트가 옮긴다.
- `.meta` 파일은 직접 만들지 않는다. 혜빈이 유니티를 열어 `.meta`가 자동으로 생겼다면 PNG와 같이 커밋한다.
- 사운드(Suno, ElevenLabs)를 혜빈이 맡게 되면 `Assets/_Project/08.Audio/_Incoming/BGM/` 또는 `SFX/`에 같은 방식으로 넣는다.

## git 사용법 (AI가 대신 실행)

원격 저장소: https://github.com/wooj22/AI_Unity_InnovationGameJam_2026
혜빈의 GitHub 계정이 이 저장소에 쓰기 권한(Collaborator)이 있어야 한다. 푸시가 권한 오류로 막히면 우정에게 초대를 요청하라고 혜빈에게 말한다.

### 처음 한 번

```powershell
git --version   # 없으면 혜빈에게 https://git-scm.com 설치를 안내
git clone https://github.com/wooj22/AI_Unity_InnovationGameJam_2026.git
cd AI_Unity_InnovationGameJam_2026
git config user.name "혜빈"            # 혜빈이 원하는 표시 이름
git config user.email "<혜빈의 GitHub 이메일>"   # 혜빈에게 물어서 넣는다
git fetch origin
git ls-remote --heads origin bin    # bin 브랜치가 원격에 있는지 확인
```

- 결과가 나오면(원격에 bin 있음): `git switch bin`
- 아무것도 안 나오면(처음): `git switch -c bin origin/Dev_Main` 후 `git push -u origin bin`

### 리소스를 올릴 때마다

```powershell
git switch bin
git pull origin bin                 # 내 브랜치 최신화
git merge origin/Dev_Main --no-edit # 팀 최신 작업 받기 (git fetch origin 먼저)
# 파일을 Assets/_Project/05.Art/_Incoming/<분류>/ 에 복사
git status                          # 넣은 파일만 보이는지 확인
git add Assets/_Project/05.Art/_Incoming
git commit -F commit-message.txt    # 아래 형식
git push origin bin
```

- 혜빈의 파일은 `_Incoming/`에만 있으므로 `Dev_Main`을 받아도 충돌이 나지 않는다. 충돌이 나면 혜빈 쪽 변경을 억지로 덮지 말고 멈춘 뒤 우정에게 알리라고 혜빈에게 말한다.
- `git add .` 이나 `git add -A`는 쓰지 않는다. `_Incoming` 아래만 올린다.

### 하지 않는 것

- `main`, `Dev_Main`, `woo` 브랜치에 커밋하거나 푸시하지 않는다. 혜빈 쪽은 **`bin`만** 쓴다. `bin`을 `Dev_Main`에 합치는 일은 우정 쪽(아트 어시스트)이 한다.
- `git push --force`, `git reset --hard`, 브랜치 삭제를 하지 않는다.
- 씬(`.unity`), 프리팹(`.prefab`), 스크립트(`.cs`), `ProjectSettings/`를 수정하지 않는다.
- `_Incoming` 바깥 파일을 지우거나 덮어쓰지 않는다.

## 커밋 메시지 형식 (팀 컨벤션)

`<필드> | <한국어 내용>` 형식. 아트는 **`Design`** 필드를 쓴다. 본문에 파일 목록과 AI 활용 내역을 적는다 (심사에서 AI 활용 내역서의 근거가 된다).

```
Design | 곰인형 걷기·달리기 SE/NE 실제 리소스

파일:
- Player/teddy_walk_SE.png (48x48, 6프레임) → 임시 teddy_walk_SE 교체
- Player/teddy_walk_NE.png (48x48, 6프레임) → 임시 teddy_walk_NE 교체
- Player/teddy_run_SE.png (48x48, 8프레임, 임시는 6프레임)

AI 활용:
- 생성: PixelLab (프롬프트 요지: chainsaw teddy bear, isometric, walk cycle)
- 사람 수정: 혜빈이 색 보정, 프레임 2장 선택
```

필드는 이 중에서 고른다: `Design`(아트), `Add`(문서·설정 추가), `Update`(직전 커밋 실수 보완), `Remove`(삭제).

## 올린 뒤

- 혜빈에게 "bin에 올렸고, 아트 어시스트가 받아서 게임에 넣을 것"이라고 알려 준다.
- 아트 어시스트는 `origin/bin`의 새 커밋을 확인해 파일을 제자리로 옮기고, 임시 리소스를 교체하고, [docs/art-placeholders.md](../docs/art-placeholders.md) 상태를 `교체 완료`로 바꾼다. 교체가 끝난 `_Incoming` 파일은 아트 어시스트가 정리한다.
- 규격 문제로 다시 만들어야 하면 아트 어시스트가 이 레포의 [harness/MESSAGE_BUS.jsonl](MESSAGE_BUS.jsonl)에 `"to":"hyebin"`으로 적거나 우정을 통해 알린다. 리소스를 올리기 전에 `git pull` 하면서 MESSAGE_BUS.jsonl에 `"to":"hyebin"`인 줄이 있는지 확인한다.
